using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace HarryTools.InputTool {
    /// <summary> Icons for the controls of one device family, with the TMP sprite asset generated from them </summary>
    [CreateAssetMenu(menuName = "HarryTools/Input/Icon Set")]
    public sealed class IconSet : ScriptableObject {
        // ==================== VARIABLES ===================
        #region Public Variables
        public DeviceKind Kind => kind;
        public Sprite Fallback => fallback;
        public IReadOnlyList<IconEntry> Entries => entries;

        /// <summary> Sprite asset generated from the entries. Null until the first build </summary>
        public TMP_SpriteAsset SpriteAsset => spriteAsset;
        #endregion

        #region Private Variables
        [Tooltip("Device family these icons belong to"), SerializeField]
        private DeviceKind kind;

        [Tooltip("Icon used for controls without a sprite"), SerializeField]
        private Sprite fallback;

        [SerializeField]
        private List<IconEntry> entries = new List<IconEntry>();

        [Tooltip("Generated TMP sprite asset. Kept up to date by the package"), SerializeField]
        private TMP_SpriteAsset spriteAsset;

        private Dictionary<string, int> lookup;
        #endregion

        // ==================== UNITY ====================
        #region Unity
        private void OnValidate() {
            lookup = null;
        }
        #endregion

        // ==================== METHODS ====================
        #region Public Methods
        /// <summary> The sprite of the control. False when the row is missing or has no sprite </summary>
        public bool TryGetSprite(string _controlPath, out Sprite _sprite) {
            _sprite = null;
            if (!TryFind(_controlPath, out int _index)) return false;
            _sprite = entries[_index].sprite;
            return _sprite != null;
        }

        /// <summary> The display name set on the row. Null when the row has no name of its own </summary>
        public string GetDisplayName(string _controlPath) {
            if (!TryFind(_controlPath, out int _index)) return null;
            string _name = entries[_index].displayName;
            return string.IsNullOrEmpty(_name) ? null : _name;
        }

        /// <summary> True when the control has an icon, so its glyph exists in the sprite asset </summary>
        public bool HasGlyph(string _controlPath) {
            return TryGetSprite(_controlPath, out _);
        }
        #endregion

        // ==================== INTERNAL ====================
        #region Internal
        /// <summary> Sets the device family and the fallback sprite. For in-memory instances </summary>
        internal IconSet Configure(DeviceKind _kind, Sprite _fallback = null) {
            kind = _kind;
            fallback = _fallback;
            return this;
        }

        /// <summary> Adds or replaces the row of the control. For in-memory instances </summary>
        internal void SetEntry(string _controlPath, Sprite _sprite, string _displayName) {
            IconEntry _entry = new IconEntry { controlPath = _controlPath, sprite = _sprite, displayName = _displayName };
            if (TryFind(_controlPath, out int _index)) {
                entries[_index] = _entry;
            } else {
                entries.Add(_entry);
                lookup = null;
            }
        }

        /// <summary> Adds an empty row for each path the set does not have yet. Returns how many were added </summary>
        internal int EnsureRows(IReadOnlyList<string> _controlPaths) {
            int _added = 0;
            for (int i = 0; i < _controlPaths.Count; i++) {
                if (TryFind(_controlPaths[i], out _)) continue;
                entries.Add(new IconEntry { controlPath = _controlPaths[i] });
                lookup = null;
                _added++;
            }
            return _added;
        }

        internal bool TryFind(string _controlPath, out int _index) {
            _index = -1;
            if (string.IsNullOrEmpty(_controlPath)) return false;

            if (lookup == null) {
                lookup = new Dictionary<string, int>(entries.Count);
                for (int i = 0; i < entries.Count; i++) {
                    string _path = entries[i].controlPath;
                    if (!string.IsNullOrEmpty(_path)) lookup[_path] = i;
                }
            }
            return lookup.TryGetValue(_controlPath, out _index);
        }

        /// <summary> Records the generated sprite asset </summary>
        internal void SetSpriteAsset(TMP_SpriteAsset _asset) {
            spriteAsset = _asset;
        }
        #endregion
    }
}
