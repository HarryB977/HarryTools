using System;
using System.Collections.Generic;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;

namespace HarryTools.InputTool {
    /// <summary> Gamepad controls shared by every gamepad layout, used to store rebinds as generic paths </summary>
    internal static class GamepadControls {
        // ==================== VARIABLES ====================
        #region Variables
        private const string GamepadLayout = "Gamepad";
        private const string GenericPrefix = "<Gamepad>/";

        private static readonly string[] generic = {
            "buttonSouth", "buttonEast", "buttonWest", "buttonNorth",
            "leftShoulder", "rightShoulder", "leftTrigger", "rightTrigger",
            "leftStick", "rightStick", "leftStickPress", "rightStickPress",
            "dpad", "dpad/up", "dpad/down", "dpad/left", "dpad/right",
            "start", "select",
            "leftStick/up", "leftStick/down", "leftStick/left", "leftStick/right",
            "rightStick/up", "rightStick/down", "rightStick/left", "rightStick/right"
        };
        private static readonly HashSet<string> genericSet = new HashSet<string>(generic);

        public static IReadOnlyList<string> Generic => generic;
        #endregion

        // ==================== METHODS ====================
        #region Public Methods
        /// <summary> False for controls outside the whitelist, such as touchpads or vendor buttons </summary>
        public static bool TryToGeneric(InputControl _control, out string _path) {
            _path = null;
            if (_control == null || !(_control.device is Gamepad)) {
                return false;
            }

            string _devicePath = _control.device.path;
            string _controlPath = _control.path;
            if (_controlPath.Length <= _devicePath.Length + 1 || !_controlPath.StartsWith(_devicePath)) {
                return false;
            }

            string _relative = _controlPath.Substring(_devicePath.Length + 1);
            if (!genericSet.Contains(_relative)) {
                return false;
            }

            _path = GenericPrefix + _relative;
            return true;
        }

        /// <summary> The path with Gamepad or a layout derived from it, such as XInputController or DualShockGamepad, rewritten to the <c>&lt;Gamepad&gt;/control</c> form. Other paths are returned unchanged </summary>
        public static string Normalize(string _path) {
            if (string.IsNullOrEmpty(_path) || _path[0] != '<') return _path;
            int _end = _path.IndexOf('>');
            if (_end < 0) return _path;

            string _layout = _path.Substring(1, _end - 1);
            bool _isGamepad = string.Equals(_layout, GamepadLayout, StringComparison.OrdinalIgnoreCase)
                || InputSystem.IsFirstLayoutBasedOnSecond(new InternedString(_layout), new InternedString(GamepadLayout));
            if (!_isGamepad) return _path;
            return GenericPrefix + _path.Substring(_end + 1).TrimStart('/');
        }
        #endregion
    }
}
