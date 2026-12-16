using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using Logger = HarryTools.LoggerTool.Logger;

namespace HarryTools.InputTool {
    /// <summary> Finds the icon of an action for the device in use. Prompts use the primary slot of the device in use, or the secondary one while the primary is empty </summary>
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
        private readonly GameInputSettings settings;
        private readonly Action raiseChanged;
        private readonly Action<DeviceKind, DeviceKind> onDeviceChanged;
        private readonly bool[] warned = new bool[5];
        private bool disposed;
        #endregion

        // ==================== METHODS ====================
        #region Public Methods
        public InputIcons(DeviceTracker _device, BindingsApi _bindings, GameInputSettings _settings) {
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
            return SpriteIn(ActiveSet, _action, PromptSlotFor(_action, PromptDevice, _part), _part);
        }

        /// <summary> The sprite for the binding in the given slot. Keyboard slots use the keyboard and mouse set. Gamepad slots use the set of the gamepad in use, or the Xbox one while a keyboard is in use. Falls back like the prompt overload </summary>
        public Sprite GetSprite(InputAction _action, BindingSlot _slot, string _part = null) {
            return SpriteIn(SetForSlot(_slot), _action, _slot, _part);
        }

        /// <summary> TMP sprite tag for the binding in the prompt slot. Uses the fallback glyph when the binding is cleared or has no icon, so it always takes one character </summary>
        public string GetTmpTag(InputAction _action, string _part = null) {
            return TagIn(ActiveSet, _action, PromptSlotFor(_action, PromptDevice, _part), _part);
        }

        /// <summary> TMP sprite tag for the binding in the given slot, using the same set as the slot overload of <see cref="GetSprite(InputAction, BindingSlot, string)"/> </summary>
        public string GetTmpTag(InputAction _action, BindingSlot _slot, string _part = null) {
            return TagIn(SetForSlot(_slot), _action, _slot, _part);
        }

        /// <summary> The name set on the icon set row of the binding, otherwise the input system's display string </summary>
        public string GetDisplayName(InputAction _action, BindingSlot _slot, string _part = null) {
            if (_action != null) {
                IconSet _set = SetForSlot(_slot);
                if (_set != null && TryGetPath(_action, _slot, _part, out string _path)) {
                    string _name = _set.GetDisplayName(_path);
                    if (_name != null) return _name;
                }
            }
            return _action == null ? "" : BindingSlots.DisplayName(_action, _slot, _part);
        }

        /// <inheritdoc cref="GetSprite(InputAction, string)"/>
        public Sprite GetSprite(InputActionReference _reference, string _part = null) => GetSprite(GameInput.Resolve(_reference), _part);

        /// <inheritdoc cref="GetSprite(InputAction, BindingSlot, string)"/>
        public Sprite GetSprite(InputActionReference _reference, BindingSlot _slot, string _part = null) => GetSprite(GameInput.Resolve(_reference), _slot, _part);

        /// <inheritdoc cref="GetTmpTag(InputAction, string)"/>
        public string GetTmpTag(InputActionReference _reference, string _part = null) => GetTmpTag(GameInput.Resolve(_reference), _part);

        /// <inheritdoc cref="GetTmpTag(InputAction, BindingSlot, string)"/>
        public string GetTmpTag(InputActionReference _reference, BindingSlot _slot, string _part = null) => GetTmpTag(GameInput.Resolve(_reference), _slot, _part);

        /// <inheritdoc cref="GetDisplayName(InputAction, BindingSlot, string)"/>
        public string GetDisplayName(InputActionReference _reference, BindingSlot _slot, string _part = null) => GetDisplayName(GameInput.Resolve(_reference), _slot, _part);
        #endregion

        // ==================== PRIVATE ====================
        #region Private Methods
        private SlotDevice PromptDevice => device.IsGamepad ? SlotDevice.Gamepad : SlotDevice.KeyboardMouse;

        /// <summary> The slot a prompt reads for the device: the primary, unless its binding is empty and the secondary has a control </summary>
        internal static BindingSlot PromptSlotFor(InputAction _action, SlotDevice _device, string _part) {
            BindingSlot _primary = BindingSlots.Of(_device, false);
            if (TryGetPath(_action, _primary, _part, out _)) return _primary;
            BindingSlot _secondary = BindingSlots.Of(_device, true);
            return TryGetPath(_action, _secondary, _part, out _) ? _secondary : _primary;
        }

        private IconSet SetForSlot(BindingSlot _slot) {
            return BindingSlots.DeviceOf(_slot) == SlotDevice.Gamepad
                ? SetFor(device.IsGamepad ? device.Current : DeviceKind.Xbox)
                : SetFor(DeviceKind.KeyboardMouse);
        }

        private static Sprite SpriteIn(IconSet _set, InputAction _action, BindingSlot _slot, string _part) {
            if (_set == null) return null;
            if (TryGetPath(_action, _slot, _part, out string _path) && _set.TryGetSprite(_path, out Sprite _sprite)) return _sprite;
            return _set.Fallback;
        }

        private static string TagIn(IconSet _set, InputAction _action, BindingSlot _slot, string _part) {
            if (_set == null) return "<sprite name=\"" + GlyphNames.Fallback + "\">";

            string _glyph = GlyphNames.Fallback;
            if (TryGetPath(_action, _slot, _part, out string _path) && _set.HasGlyph(_path)) _glyph = GlyphNames.For(_path);
            string _assetName = _set.SpriteAsset != null ? _set.SpriteAsset.name : "HarryInput_" + _set.name;
            return "<sprite=\"" + _assetName + "\" name=\"" + _glyph + "\">";
        }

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
            else WarnOnce(null, "GameInputSettings has no Icon Sets, so prompts show no icons.");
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

        /// <summary> Effective control path of the slot. A composite without a part gives its first part. Gamepad layouts are normalized to the generic form the icon sets use. False when the binding is missing or cleared </summary>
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
            _path = GamepadControls.Normalize(_binding.effectivePath);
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
