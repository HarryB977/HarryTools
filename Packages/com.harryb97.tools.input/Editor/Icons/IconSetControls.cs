using System.Collections.Generic;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Layouts;

namespace HarryTools.InputTool.Editor {
    /// <summary> The control paths that get a row in an icon set, per device family </summary>
    internal static class IconSetControls {
        // ==================== VARIABLES ===================
        #region Private Variables
        private const string KeyLayout = "Key";
        private static readonly string[] mouseControls = {
            "leftButton", "rightButton", "middleButton", "forwardButton", "backButton", "scroll", "delta"
        };

        private static List<string> keyboardMouse;
        private static List<string> gamepad;
        #endregion

        // ==================== METHODS ====================
        #region Public Methods
        public static IReadOnlyList<string> For(DeviceKind _kind) {
            return _kind == DeviceKind.KeyboardMouse ? KeyboardMouse() : Gamepad();
        }
        #endregion

        // ==================== PRIVATE ====================
        #region Private Methods
        private static List<string> KeyboardMouse() {
            if (keyboardMouse != null) return keyboardMouse;

            List<string> _paths = new List<string>();
            InputControlLayout _layout = InputSystem.LoadLayout("Keyboard");
            if (_layout != null) {
                foreach (InputControlLayout.ControlItem _item in _layout.controls) {
                    if (_item.layout == KeyLayout) _paths.Add("<Keyboard>/" + _item.name);
                }
            }
            foreach (string _control in mouseControls) _paths.Add("<Mouse>/" + _control);
            keyboardMouse = _paths;
            return keyboardMouse;
        }

        private static List<string> Gamepad() {
            if (gamepad != null) return gamepad;

            List<string> _paths = new List<string>(GamepadControls.Generic.Count);
            foreach (string _control in GamepadControls.Generic) _paths.Add("<Gamepad>/" + _control);
            gamepad = _paths;
            return gamepad;
        }
        #endregion
    }
}
