using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using Logger = HarryTools.LoggerTool.Logger;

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
        private readonly bool[] warned = new bool[5];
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
                if (_set != null && TryGetPath(_action, _slot, _part, out string _path)) {
                    string _name = _set.GetDisplayName(_path);
                    if (_name != null) return _name;
                }
            }
            return _action == null ? "" : BindingSlots.DisplayName(_action, _slot, _part);
        }
        #endregion

        // ==================== PRIVATE ====================
        #region Private Methods
        /// <summary> Set for the kind: its own, then the other sets of its family order, then one of the other family as a last resort (warned once per kind) </summary>
        private IconSet SetFor(DeviceKind _kind) {
            if (settings == null) return null;
            IconSet _own = Find(_kind);
            if (_own != null) return _own;

            IconSet _found = null;
            if (_kind == DeviceKind.KeyboardMouse) {
                _found = FirstGamepadSet();
            } else {
                _found = Find(DeviceKind.Xbox) ?? Find(DeviceKind.PlayStation) ?? Find(DeviceKind.Generic);
                if (_found == null) _found = Find(DeviceKind.KeyboardMouse);
                else return _found;
            }
            if (_found != null) WarnOnce(_kind, $"No Icon Set for {_kind}. Using '{_found.name}' instead.");
            else WarnOnce(null, "InputSettings has no Icon Sets, so prompts show no icons.");
            return _found;
        }

        private IconSet FirstGamepadSet() {
            return Find(DeviceKind.Xbox) ?? Find(DeviceKind.PlayStation) ?? Find(DeviceKind.Generic);
        }

        private IconSet Find(DeviceKind _kind) {
            var _sets = settings.IconSets;
            for (int i = 0; i < _sets.Count; i++) {
                if (_sets[i] != null && _sets[i].Kind == _kind) return _sets[i];
            }
            return null;
        }

        private void WarnOnce(DeviceKind? _kind, string _message) {
            int _index = _kind.HasValue ? (int)_kind.Value : warned.Length - 1;
            if (warned[_index]) return;
            warned[_index] = true;
            Logger.LogWarning("Input", _message);
        }

        /// <summary> Effective control path of the prompt slot. A composite without a part gives its first part. False when the binding is missing or cleared </summary>
        private bool TryGetPath(InputAction _action, string _part, out string _path) {
            return TryGetPath(_action, device.IsGamepad ? BindingSlot.Gamepad : BindingSlot.Primary, _part, out _path);
        }

        internal static bool TryGetPath(InputAction _action, BindingSlot _slot, string _part, out string _path) {
            _path = null;
            if (_action == null) return false;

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
                // TextMeshPro looks sprite assets up by the case-insensitive hash of the name used in the tag
                _sets[i].SpriteAsset.hashCode = TMP_TextUtilities.GetHashCode(_sets[i].SpriteAsset.name);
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
