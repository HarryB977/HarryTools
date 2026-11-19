using System.Collections.Generic;
using UnityEngine.InputSystem;

namespace HarryTools.InputTool {
    /// <summary> Gamepad controls shared by every gamepad layout, used to store rebinds as generic paths </summary>
    internal static class GamepadControls {
        // ==================== VARIABLES ====================
        #region Variables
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
        #endregion
    }
}
