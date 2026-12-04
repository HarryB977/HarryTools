using System.Collections.Generic;
using UnityEngine;

namespace HarryTools.PrefabLightmaps.Editor {
    /// <summary> Reads the result of a bake from a scene instance and splits it by owning <see cref="PrefabLightmaps"/> </summary>
    internal static class BakeCollector {
        // ==================== METHODS ====================
        #region Public API
        /// <summary> The nearest <see cref="PrefabLightmaps"/> above the component, including the one on its own GameObject </summary>
        public static PrefabLightmaps FindOwner(Component _c) {
            return _c.GetComponentInParent<PrefabLightmaps>(true);
        }

        /// <summary> One <see cref="CollectedBake"/> per <see cref="PrefabLightmaps"/> in the root's hierarchy, the root's own included </summary>
        public static List<CollectedBake> Collect(PrefabLightmaps _rootComponent, LightmapData[] _sceneLightmaps) {
            Transform _root = _rootComponent.transform;
            LightmapsMode _mode = LightmapSettings.lightmapsMode;

            PrefabLightmaps[] _owners = _rootComponent.GetComponentsInChildren<PrefabLightmaps>(true);
            List<CollectedBake> _result = new List<CollectedBake>(_owners.Length);
            Dictionary<PrefabLightmaps, CollectedBake> _bakes = new Dictionary<PrefabLightmaps, CollectedBake>(_owners.Length);
            Dictionary<PrefabLightmaps, Dictionary<int, int>> _localIndices = new Dictionary<PrefabLightmaps, Dictionary<int, int>>(_owners.Length);
            for (int i = 0; i < _owners.Length; i++) {
                CollectedBake _bake = new CollectedBake {
                    OwnerPath = HierarchyPath.Of(_root, _owners[i]),
                    Mode = _mode
                };
                _bakes.Add(_owners[i], _bake);
                _localIndices.Add(_owners[i], new Dictionary<int, int>());
                _result.Add(_bake);
            }

            Renderer[] _renderers = _rootComponent.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < _renderers.Length; i++) {
                Renderer _renderer = _renderers[i];
                int _sceneIndex = _renderer.lightmapIndex;
                if (_sceneIndex < 0 || _sceneIndex >= 0xFFFE) continue;
                if (_renderer.lightmapScaleOffset == Vector4.zero) continue;
                if (_sceneLightmaps == null || _sceneIndex >= _sceneLightmaps.Length) continue;

                PrefabLightmaps _owner = FindOwner(_renderer);
                if (_owner == null || !_bakes.TryGetValue(_owner, out CollectedBake _bake)) continue;

                int _local = LocalIndex(_bake, _localIndices[_owner], _sceneLightmaps, _sceneIndex);
                _bake.Renderers.Add((HierarchyPath.Of(_owner.transform, _renderer), _local, _renderer.lightmapScaleOffset));
            }

            Light[] _lights = _rootComponent.GetComponentsInChildren<Light>(true);
            for (int i = 0; i < _lights.Length; i++) {
                Light _light = _lights[i];
                if (!_light.bakingOutput.isBaked) continue;

                PrefabLightmaps _owner = FindOwner(_light);
                if (_owner == null || !_bakes.TryGetValue(_owner, out CollectedBake _bake)) continue;

                _bake.Lights.Add((HierarchyPath.Of(_owner.transform, _light), _light.bakingOutput));
            }

            return _result;
        }
        #endregion

        #region Internal
        /// <summary> Maps a scene lightmap index to the owner's local list, deduplicating by color texture </summary>
        private static int LocalIndex(CollectedBake _bake, Dictionary<int, int> _bySceneIndex, LightmapData[] _sceneLightmaps, int _sceneIndex) {
            if (_bySceneIndex.TryGetValue(_sceneIndex, out int _known)) return _known;

            LightmapData _data = _sceneLightmaps[_sceneIndex];
            int _local = -1;
            if (_data.lightmapColor != null) {
                for (int i = 0; i < _bake.SourceMaps.Count; i++) {
                    if (_bake.SourceMaps[i].lightmapColor == _data.lightmapColor) {
                        _local = i;
                        break;
                    }
                }
            }

            if (_local < 0) {
                _local = _bake.SourceMaps.Count;
                _bake.SourceMaps.Add(_data);
            }

            _bySceneIndex.Add(_sceneIndex, _local);
            return _local;
        }
        #endregion
    }
}
