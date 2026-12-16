using System;
using System.Collections.Generic;
using HarryTools.DomainReload;
using HarryTools.LoggerTool;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;

namespace HarryTools.InputTool {
    /// <summary> Resolves binding slots of an action to binding indices, using the original binding paths so a cleared binding keeps its slot </summary>
    public static class BindingSlots {
        // ==================== VARIABLES ====================
        #region Variables
        private const string GamepadLayout = "Gamepad";
        private const string LogCategory = "Input";
        private static readonly HashSet<string> warnedShapes = new HashSet<string>();
        private static readonly List<string> emptyParts = new List<string>();
        [ClearOnReload] private static string keyboardMouseGroup = GameInputSettings.DefaultKeyboardMouseGroup;
        [ClearOnReload] private static string gamepadGroup = GameInputSettings.DefaultGamepadGroup;
        #endregion

        // ==================== METHODS ====================
        #region Public Methods
        /// <summary> Slot of the device: its first binding, or its second when secondary is true </summary>
        public static BindingSlot Of(SlotDevice _device, bool _secondary) {
            if (_device == SlotDevice.Gamepad) {
                return _secondary ? BindingSlot.GamepadSecondary : BindingSlot.GamepadPrimary;
            }
            return _secondary ? BindingSlot.KeyboardSecondary : BindingSlot.KeyboardPrimary;
        }

        /// <summary> Device a slot belongs to </summary>
        public static SlotDevice DeviceOf(BindingSlot _slot) {
            return _slot == BindingSlot.GamepadPrimary || _slot == BindingSlot.GamepadSecondary ? SlotDevice.Gamepad : SlotDevice.KeyboardMouse;
        }

        /// <summary> True for the second slot of a device </summary>
        public static bool IsSecondary(BindingSlot _slot) {
            return _slot == BindingSlot.KeyboardSecondary || _slot == BindingSlot.GamepadSecondary;
        }

        /// <summary> Binding index inside the action's bindings. Returns the composite itself unless a part is given. -1 when missing </summary>
        public static int Find(InputAction _action, BindingSlot _slot, string _part = null) {
            int _index = FindTopLevel(_action, _slot);
            if (_index < 0 || string.IsNullOrEmpty(_part)) {
                return _index;
            }

            ReadOnlyArray<InputBinding> _bindings = _action.bindings;
            if (!_bindings[_index].isComposite) {
                return -1;
            }
            for (int i = _index + 1; i < _bindings.Count && _bindings[i].isPartOfComposite; i++) {
                if (string.Equals(_bindings[i].name, _part, StringComparison.OrdinalIgnoreCase)) {
                    return i;
                }
            }
            return -1;
        }

        public static bool HasSlot(InputAction _action, BindingSlot _slot) {
            return FindTopLevel(_action, _slot) >= 0;
        }

        public static bool IsComposite(InputAction _action, BindingSlot _slot) {
            int _index = FindTopLevel(_action, _slot);
            return _index >= 0 && _action.bindings[_index].isComposite;
        }

        /// <summary> Part names of the composite in asset order. Empty when the slot is missing or not a composite </summary>
        public static IReadOnlyList<string> PartsOf(InputAction _action, BindingSlot _slot) {
            int _index = FindTopLevel(_action, _slot);
            if (_index < 0 || !_action.bindings[_index].isComposite) {
                return emptyParts;
            }

            List<string> _parts = new List<string>();
            ReadOnlyArray<InputBinding> _bindings = _action.bindings;
            for (int i = _index + 1; i < _bindings.Count && _bindings[i].isPartOfComposite; i++) {
                _parts.Add(_bindings[i].name);
            }
            return _parts;
        }

        /// <summary> Display string of the binding, or empty when the binding is cleared or missing </summary>
        public static string DisplayName(InputAction _action, BindingSlot _slot, string _part = null) {
            int _index = Find(_action, _slot, _part);
            if (_index < 0) {
                return "";
            }
            if (string.IsNullOrEmpty(_action.bindings[_index].effectivePath)) {
                return "";
            }
            return _action.GetBindingDisplayString(_index) ?? "";
        }

        /// <summary> Appends one entry per action, or per composite part, that has a binding for the device </summary>
        public static void GetEntries(InputActionMap _map, SlotDevice _device, List<RebindEntry> _into) {
            BindingSlot _slot = Of(_device, false);
            foreach (InputAction _action in _map.actions) {
                if (!HasSlot(_action, _slot)) {
                    continue;
                }

                bool _hasSecondary = HasSlot(_action, Of(_device, true));
                if (IsComposite(_action, _slot)) {
                    IReadOnlyList<string> _parts = PartsOf(_action, _slot);
                    for (int i = 0; i < _parts.Count; i++) {
                        _into.Add(new RebindEntry(_action, _parts[i], _device, _hasSecondary));
                    }
                } else {
                    _into.Add(new RebindEntry(_action, null, _device, _hasSecondary));
                }
            }
        }
        #endregion

        // ==================== INTERNAL ====================
        #region Internal
        /// <summary> Sets the control scheme group names that classify bindings by device. An empty name makes that device classify by path only </summary>
        internal static void SetGroups(string _keyboardMouse, string _gamepad) {
            keyboardMouseGroup = _keyboardMouse?.Trim();
            gamepadGroup = _gamepad?.Trim();
        }

        /// <summary> Forgets the shape warnings already logged </summary>
        [ExecuteOnReload]
        internal static void ClearWarnings() {
            warnedShapes.Clear();
        }

        /// <summary> Goes back to the default group names </summary>
        [ExecuteOnReload]
        internal static void ResetGroups() {
            keyboardMouseGroup = GameInputSettings.DefaultKeyboardMouseGroup;
            gamepadGroup = GameInputSettings.DefaultGamepadGroup;
        }
        #endregion

        // ==================== PRIVATE ====================
        #region Private Methods
        private static int FindTopLevel(InputAction _action, BindingSlot _slot) {
            ReadOnlyArray<InputBinding> _bindings = _action.bindings;
            SlotDevice _wanted = DeviceOf(_slot);
            int _first = -1;
            for (int i = 0; i < _bindings.Count; i++) {
                if (_bindings[i].isPartOfComposite) {
                    continue;
                }
                if (!TryGetDevice(_bindings, i, out SlotDevice _device) || _device != _wanted) {
                    continue;
                }

                if (_first < 0) {
                    if (!IsSecondary(_slot)) {
                        return i;
                    }
                    _first = i;
                    continue;
                }

                if (!SameShape(_bindings, _first, i)) {
                    WarnShape(_action, _slot);
                    return -1;
                }
                return i;
            }
            return -1;
        }

        // Both slots of a device must be single bindings, or composites with the same set of part names
        private static bool SameShape(ReadOnlyArray<InputBinding> _bindings, int _a, int _b) {
            if (_bindings[_a].isComposite != _bindings[_b].isComposite) {
                return false;
            }
            if (!_bindings[_a].isComposite) {
                return true;
            }

            HashSet<string> _partsA = PartNames(_bindings, _a);
            HashSet<string> _partsB = PartNames(_bindings, _b);
            return _partsA.SetEquals(_partsB);
        }

        private static HashSet<string> PartNames(ReadOnlyArray<InputBinding> _bindings, int _composite) {
            HashSet<string> _names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = _composite + 1; i < _bindings.Count && _bindings[i].isPartOfComposite; i++) {
                _names.Add(_bindings[i].name);
            }
            return _names;
        }

        private static void WarnShape(InputAction _action, BindingSlot _slot) {
            string _owner = _action.id != Guid.Empty ? _action.id.ToString() : (_action.actionMap != null ? _action.actionMap.name + "/" : "") + _action.name;
            if (!warnedShapes.Add(_owner + "|" + _slot)) {
                return;
            }
            Logger.LogWarning(LogCategory, $"Action '{_action.name}' has no {_slot} binding: both slots of a device must have the same shape (both single bindings, or composites with the same part names).");
        }

        private static bool TryGetDevice(ReadOnlyArray<InputBinding> _bindings, int _index, out SlotDevice _device) {
            _device = SlotDevice.KeyboardMouse;
            InputBinding _binding = _bindings[_index];
            if (!_binding.isComposite) {
                return TryGetBindingDevice(_binding, out _device);
            }

            // The groups of the parts decide first. The paths only decide when no part has a group. A tie goes to the first counted part
            if (TryMajority(_bindings, _index, true, out _device)) {
                return true;
            }
            return TryMajority(_bindings, _index, false, out _device);
        }

        private static bool TryMajority(ReadOnlyArray<InputBinding> _bindings, int _composite, bool _byGroup, out SlotDevice _device) {
            _device = SlotDevice.KeyboardMouse;
            int _keyboard = 0;
            int _gamepad = 0;
            bool _first = true;
            SlotDevice _firstDevice = SlotDevice.KeyboardMouse;
            for (int i = _composite + 1; i < _bindings.Count && _bindings[i].isPartOfComposite; i++) {
                SlotDevice _partDevice;
                bool _found = _byGroup ? TryGetGroupDevice(_bindings[i], out _partDevice) : TryGetPathDevice(_bindings[i].path, out _partDevice);
                if (!_found) {
                    continue;
                }
                if (_first) {
                    _firstDevice = _partDevice;
                    _first = false;
                }
                if (_partDevice == SlotDevice.Gamepad) {
                    _gamepad++;
                } else {
                    _keyboard++;
                }
            }

            if (_first) {
                return false;
            }
            if (_gamepad == _keyboard) {
                _device = _firstDevice;
            } else {
                _device = _gamepad > _keyboard ? SlotDevice.Gamepad : SlotDevice.KeyboardMouse;
            }
            return true;
        }

        private static bool TryGetGroupDevice(InputBinding _binding, out SlotDevice _device) {
            _device = SlotDevice.KeyboardMouse;
            bool _keyboard = MatchesGroup(_binding.groups, keyboardMouseGroup);
            bool _gamepad = MatchesGroup(_binding.groups, gamepadGroup);
            if (_keyboard == _gamepad) {
                return false;
            }
            _device = _gamepad ? SlotDevice.Gamepad : SlotDevice.KeyboardMouse;
            return true;
        }

        // The control scheme group wins, so an empty binding keeps its slot. Without a single matching group the original path decides
        private static bool TryGetBindingDevice(InputBinding _binding, out SlotDevice _device) {
            if (TryGetGroupDevice(_binding, out _device)) {
                return true;
            }
            return TryGetPathDevice(_binding.path, out _device);
        }

        private static bool MatchesGroup(string _groups, string _group) {
            if (string.IsNullOrEmpty(_groups) || string.IsNullOrEmpty(_group)) {
                return false;
            }
            string[] _tokens = _groups.Split(';');
            for (int i = 0; i < _tokens.Length; i++) {
                if (string.Equals(_tokens[i].Trim(), _group, StringComparison.OrdinalIgnoreCase)) {
                    return true;
                }
            }
            return false;
        }

        private static bool TryGetPathDevice(string _path, out SlotDevice _device) {
            _device = SlotDevice.KeyboardMouse;
            if (string.IsNullOrEmpty(_path) || _path[0] != '<') {
                return false;
            }
            int _end = _path.IndexOf('>');
            if (_end < 0) {
                return false;
            }

            string _layout = _path.Substring(1, _end - 1);
            if (_layout == "Keyboard" || _layout == "Mouse") {
                return true;
            }
            if (_layout == GamepadLayout || _layout == "XInputController" || _layout == "DualShockGamepad"
                || InputSystem.IsFirstLayoutBasedOnSecond(new InternedString(_layout), new InternedString(GamepadLayout))) {
                _device = SlotDevice.Gamepad;
                return true;
            }
            return false;
        }
        #endregion
    }
}
