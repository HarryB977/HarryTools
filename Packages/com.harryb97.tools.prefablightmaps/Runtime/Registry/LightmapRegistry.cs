using System;
using System.Collections.Generic;
using HarryTools.DomainReload;
using Logger = HarryTools.LoggerTool.Logger;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HarryTools.PrefabLightmaps {
    /// <summary>
    /// Shares the scene lightmap array between every baked prefab instance. Textures are deduplicated by color map
    /// and reference counted. Entries already present in the array (scene bakes) are reused and never modified.
    /// </summary>
    internal static class LightmapRegistry {
        // ==================== TYPES ====================
        private sealed class Entry {
            public BakedLightmap map;
            public int index;
            public int refCount;
        }

        // ==================== VARIABLES ===================
        #region Private Variables
        private const string Category = "PrefabLightmaps";

        [ClearOnReload] private static ILightmapStore store;
        [ClearOnReload(AssignNewInstance = true)] private static Dictionary<Texture2D, Entry> owned = new Dictionary<Texture2D, Entry>();
        // Holes left by released entries that are still inside the array (ascending is not guaranteed, the lowest is picked)
        [ClearOnReload(AssignNewInstance = true)] private static List<int> freeSlots = new List<int>();
        [ClearOnReload(AssignNewInstance = true)] private static HashSet<long> warnedModes = new HashSet<long>();
        [ClearOnReload] private static Action invalidated;
        #endregion

        // ==================== PROPERTIES ===================
        internal static ILightmapStore Store {
            get => store ??= new LightmapSettingsStore();
            set => store = value;
        }

        internal static event Action Invalidated {
            add => invalidated += value;
            remove => invalidated -= value;
        }

        // ==================== METHODS ====================
        #region Acquire
        /// <summary>
        /// Resolves the global index of each map, adding the ones missing from the array. Does nothing and returns false
        /// when any color texture is null. At most one write.
        /// </summary>
        internal static bool TryAcquire(BakedLightmap[] _maps, int[] _globalIndices) => TryAcquire(_maps, _globalIndices, out _);

        /// <summary> As <see cref="TryAcquire(BakedLightmap[], int[])"/>, and tells whether the array held no lightmap before the write </summary>
        internal static bool TryAcquire(BakedLightmap[] _maps, int[] _globalIndices, out bool _wasEmpty) {
            _wasEmpty = false;
            for (int i = 0; i < _maps.Length; i++) {
                if (_maps[i].color == null) return false;
            }

            LightmapData[] _data = Store.Read();
            _wasEmpty = IsEmpty(_data);
            bool _changed = false;
            bool _moved = false;

            for (int i = 0; i < _maps.Length; i++) {
                BakedLightmap _map = _maps[i];

                if (owned.TryGetValue(_map.color, out Entry _entry)) {
                    if (_entry.index < _data.Length && _data[_entry.index].lightmapColor == _map.color) {
                        _entry.refCount++;
                        _globalIndices[i] = _entry.index;
                        continue;
                    }

                    // The array changed under us: put the entry back and let listeners re-resolve their indices
                    _entry.index = AddEntry(ref _data, _map);
                    _entry.refCount++;
                    _globalIndices[i] = _entry.index;
                    _changed = true;
                    _moved = true;
                    continue;
                }

                int _found = IndexOfColor(_data, _map.color);
                if (_found >= 0) {
                    _globalIndices[i] = _found;
                    continue;
                }

                int _index = AddEntry(ref _data, _map);
                owned.Add(_map.color, new Entry { map = _map, index = _index, refCount = 1 });
                _globalIndices[i] = _index;
                _changed = true;
            }

            if (_changed) Store.Write(_data);
            if (_moved) invalidated?.Invoke();
            return true;
        }
        #endregion

        #region Release
        /// <summary> Drops one reference per map, clearing entries that reach zero and trimming owned holes at the end </summary>
        internal static void Release(BakedLightmap[] _maps) {
            if (owned.Count == 0) return;

            LightmapData[] _data = null;
            bool _changed = false;

            for (int i = 0; i < _maps.Length; i++) {
                // A texture destroyed before its instance still keys its entry, which must be freed
                Texture2D _color = _maps[i].color;
                if (ReferenceEquals(_color, null) || !owned.TryGetValue(_color, out Entry _entry)) continue;

                if (--_entry.refCount > 0) continue;

                owned.Remove(_color);
                _data ??= Store.Read();
                if (_entry.index < _data.Length && _data[_entry.index].lightmapColor == _color) {
                    _data[_entry.index] = new LightmapData();
                    freeSlots.Add(_entry.index);
                    _changed = true;
                }
            }

            if (!_changed) return;

            _data = TrimTail(_data);
            Store.Write(_data);
        }
        #endregion

        #region Queries
        internal static int RefCount(Texture2D _color) {
            if (ReferenceEquals(_color, null)) return 0;
            return owned.TryGetValue(_color, out Entry _entry) ? _entry.refCount : 0;
        }

        internal static bool IsOwned(Texture2D _color) {
            return !ReferenceEquals(_color, null) && owned.ContainsKey(_color);
        }

        /// <summary>
        /// Fills the current global index of maps already acquired. Never changes counts or the array. Returns false
        /// when any map is no longer present.
        /// </summary>
        internal static bool TryResolve(BakedLightmap[] _maps, int[] _globalIndices) {
            LightmapData[] _data = Store.Read();

            for (int i = 0; i < _maps.Length; i++) {
                if (ResolveIndex(_data, _maps[i].color) < 0) return false;
            }

            for (int i = 0; i < _maps.Length; i++) {
                _globalIndices[i] = ResolveIndex(_data, _maps[i].color);
            }
            return true;
        }
        #endregion

        #region Revalidate
        /// <summary>
        /// Checks that every owned entry is still at its index. When any moved (scene loads replace the array), the owned
        /// textures are added again with one write and <see cref="Invalidated"/> is raised.
        /// </summary>
        internal static void Revalidate() {
            if (owned.Count == 0) return;

            LightmapData[] _data = Store.Read();
            bool _stale = false;
            foreach (KeyValuePair<Texture2D, Entry> _pair in owned) {
                Entry _entry = _pair.Value;
                if (_entry.index >= _data.Length || _data[_entry.index].lightmapColor != _pair.Key) {
                    _stale = true;
                    break;
                }
            }
            if (!_stale) return;

            // Keep only the holes that are still empty slots inside the new array
            for (int i = freeSlots.Count - 1; i >= 0; i--) {
                int _slot = freeSlots[i];
                if (_slot >= _data.Length || _data[_slot].lightmapColor != null) freeSlots.RemoveAt(i);
            }

            foreach (KeyValuePair<Texture2D, Entry> _pair in owned) {
                Entry _entry = _pair.Value;
                int _found = IndexOfColor(_data, _pair.Key);
                _entry.index = _found >= 0 ? _found : AddEntry(ref _data, _entry.map);
            }

            _data = TrimTail(_data);
            Store.Write(_data);
            invalidated?.Invoke();
        }
        #endregion

        #region Mode
        /// <summary>
        /// Sets the lightmaps mode when the array held no lightmaps before the bake was acquired. Otherwise warns once per
        /// active scene and bake when the mode differs. <paramref name="_bakeKey"/> identifies the bake, and is the same
        /// for every instance of it.
        /// </summary>
        internal static void ApplyMode(LightmapsMode _bakeMode, bool _arrayWasEmpty, int _bakeKey) {
            ILightmapStore _store = Store;
            if (_store.Mode == _bakeMode) return;

            if (_arrayWasEmpty) {
                _store.Mode = _bakeMode;
                return;
            }

            int _scene = SceneManager.GetActiveScene().handle;
            long _key = ((long)_scene << 32) ^ (uint)_bakeKey;
            if (!warnedModes.Add(_key)) return;

            Logger.LogWarning(Category, $"Lightmaps mode mismatch: the bake uses {ModeName(_bakeMode)} but the loaded lightmaps use {ModeName(_store.Mode)}. Directional data may be ignored.");
        }
        #endregion

        #region Reset
        /// <summary> Forgets every owned entry without touching the store. For tests and domain reloads </summary>
        internal static void Reset() {
            store = null;
            owned.Clear();
            freeSlots.Clear();
            warnedModes.Clear();
            invalidated = null;
        }
        #endregion

        #region Helpers
        private static bool IsEmpty(LightmapData[] _data) {
            for (int i = 0; i < _data.Length; i++) {
                if (_data[i].lightmapColor != null) return false;
            }
            return true;
        }

        // The enum's obsolete aliases share these values, so ToString can return the old names
        private static string ModeName(LightmapsMode _mode) {
            return _mode == LightmapsMode.NonDirectional ? "NonDirectional" : "CombinedDirectional";
        }

        private static int IndexOfColor(LightmapData[] _data, Texture2D _color) {
            for (int i = 0; i < _data.Length; i++) {
                if (_data[i].lightmapColor == _color) return i;
            }
            return -1;
        }

        private static int ResolveIndex(LightmapData[] _data, Texture2D _color) {
            if (_color == null) return -1;
            if (owned.TryGetValue(_color, out Entry _entry)
                && _entry.index < _data.Length && _data[_entry.index].lightmapColor == _color) {
                return _entry.index;
            }
            return IndexOfColor(_data, _color);
        }

        // Fills the lowest free hole or appends, and returns the index used
        private static int AddEntry(ref LightmapData[] _data, BakedLightmap _map) {
            int _index;
            int _lowest = -1;
            for (int i = freeSlots.Count - 1; i >= 0; i--) {
                // The array may have been replaced externally: a slot is only ours while it is in range and still empty
                int _candidate = freeSlots[i];
                if (_candidate >= _data.Length || _data[_candidate].lightmapColor != null) {
                    freeSlots.RemoveAt(i);
                    continue;
                }
                if (_lowest < 0 || _candidate < _lowest) _lowest = _candidate;
            }

            if (_lowest >= 0) {
                _index = _lowest;
                freeSlots.Remove(_lowest);
            } else {
                _index = _data.Length;
                Array.Resize(ref _data, _index + 1);
            }

            _data[_index] = new LightmapData {
                lightmapColor = _map.color,
                lightmapDir = _map.direction,
                shadowMask = _map.shadowMask
            };
            return _index;
        }

        // Owned holes at the end shift no indices, so they are cut off
        private static LightmapData[] TrimTail(LightmapData[] _data) {
            int _length = _data.Length;
            bool _trimmed = true;
            while (_trimmed && _length > 0) {
                _trimmed = false;
                int _slot = freeSlots.IndexOf(_length - 1);
                if (_slot < 0) break;
                freeSlots.RemoveAt(_slot);
                if (_data[_length - 1].lightmapColor != null) break;
                _length--;
                _trimmed = true;
            }

            if (_length != _data.Length) Array.Resize(ref _data, _length);
            return _data;
        }
        #endregion
    }
}
