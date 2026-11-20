using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HarryTools.InputTool {
    /// <summary> Finds the icon of an action for the device in use. Prompts use the Primary slot with keyboard and mouse and the Gamepad slot with a gamepad </summary>
    public sealed class InputIcons : IDisposable {
        // ==================== VARIABLES ===================
        #region Public Variables
        /// <summary> Icon set of the device in use. A generic gamepad without a set of its own uses the Xbox one. Null when no set matches </summary>
        public IconSet ActiveSet => SetFor(device.Current);

        /// <summary> Raised after the device or the bindings change, so icons shown on screen can refresh </summary>
        public event Action Changed;
        #endregion

        #region Private Variables
        private readonly DeviceTracker device;
        private readonly BindingsApi bindings;
        private readonly InputSettings settings;
        private readonly Action raiseChanged;
        private readonly Action<DeviceKind, DeviceKind> onDeviceChanged;
        private bool disposed;
        #endregion

        // ==================== METHODS ====================
        #region Public Methods
        public InputIcons(DeviceTracker _device, BindingsApi _bindings, InputSettings _settings) {
            device = _device;
            bindings = _bindings;
            settings = _settings;
            raiseChanged = RaiseChanged;
            onDeviceChanged = (_, __) => RaiseChanged();
            device.Changed += onDeviceChanged;
            bindings.Changed += raiseChanged;
            RegisterSpriteAssets();
        }

        public void Dispose() {
            if (disposed) return;
            disposed = true;
            device.Changed -= onDeviceChanged;
            bindings.Changed -= raiseChanged;
            Changed = null;
        }

        /// <summary> The sprite for the binding in the prompt slot, or the set's fallback when it is cleared or has no icon. Null without a set </summary>
        public Sprite GetSprite(InputAction _action, string _part = null) {
            IconSet _set = ActiveSet;
            if (_set == null) return null;
            if (TryGetPath(_action, _part, out string _path) && _set.TryGetSprite(_path, out Sprite _sprite)) return _sprite;
            return _set.Fallback;
        }

        /// <summary> TMP sprite tag for the binding in the prompt slot. Uses the fallback glyph when the binding is cleared or has no icon, so it always takes one character </summary>
        public string GetTmpTag(InputAction _action, string _part = null) {
            IconSet _set = ActiveSet;
            if (_set == null) return "<sprite name=\"" + GlyphNames.Fallback + "\">";

            string _glyph = GlyphNames.Fallback;
            if (TryGetPath(_action, _part, out string _path) && _set.HasGlyph(_path)) _glyph = GlyphNames.For(_path);
            string _assetName = _set.SpriteAsset != null ? _set.SpriteAsset.name : "HarryInput_" + _set.name;
            return "<sprite=\"" + _assetName + "\" name=\"" + _glyph + "\">";
        }

        /// <summary> The name set on the icon set row of the binding, otherwise the input system's display string </summary>
        public string GetDisplayName(InputAction _action, BindingSlot _slot, string _part = null) {
            if (_action != null) {
                IconSet _set = _slot == BindingSlot.Gamepad
                    ? SetFor(device.IsGamepad ? device.Current : DeviceKind.Xbox)
                    : SetFor(DeviceKind.KeyboardMouse);
                int _index = BindingSlots.Find(_action, _slot, _part);
                if (_set != null && _index >= 0) {
                    string _name = _set.GetDisplayName(_action.bindings[_index].effectivePath);
                    if (_name != null) return _name;
                }
            }
            return _action == null ? "" : BindingSlots.DisplayName(_action, _slot, _part);
        }
        #endregion

        // ==================== PRIVATE ====================
        #region Private Methods
        private IconSet SetFor(DeviceKind _kind) {
            if (settings == null) return null;
            var _sets = settings.IconSets;
            for (int i = 0; i < _sets.Count; i++) {
                if (_sets[i] != null && _sets[i].Kind == _kind) return _sets[i];
            }
            if (_kind != DeviceKind.Generic) return null;
            for (int i = 0; i < _sets.Count; i++) {
                if (_sets[i] != null && _sets[i].Kind == DeviceKind.Xbox) return _sets[i];
            }
            return null;
        }

        /// <summary> Effective control path of the prompt slot. A composite without a part gives its first part. False when the binding is missing or cleared </summary>
        private bool TryGetPath(InputAction _action, string _part, out string _path) {
            _path = null;
            if (_action == null) return false;

            BindingSlot _slot = device.IsGamepad ? BindingSlot.Gamepad : BindingSlot.Primary;
            int _index = BindingSlots.Find(_action, _slot, _part);
            if (_index < 0) return false;
            InputBinding _binding = _action.bindings[_index];
            if (_binding.isComposite) {
                if (_index + 1 >= _action.bindings.Count || !_action.bindings[_index + 1].isPartOfComposite) return false;
                _binding = _action.bindings[_index + 1];
            }
            _path = _binding.effectivePath;
            return !string.IsNullOrEmpty(_path);
        }

        private void RegisterSpriteAssets() {
            if (settings == null) return;
            var _sets = settings.IconSets;
            for (int i = 0; i < _sets.Count; i++) {
                if (_sets[i] == null || _sets[i].SpriteAsset == null) continue;
                if (_sets[i].SpriteAsset.hashCode == 0) _sets[i].SpriteAsset.hashCode = TMP_TextUtilities.GetSimpleHashCode(_sets[i].SpriteAsset.name);
                _sets[i].SpriteAsset.UpdateLookupTables();
                MaterialReferenceManager.AddSpriteAsset(_sets[i].SpriteAsset);
            }
        }

        private void RaiseChanged() {
            Changed?.Invoke();
        }
        #endregion
    }
}
