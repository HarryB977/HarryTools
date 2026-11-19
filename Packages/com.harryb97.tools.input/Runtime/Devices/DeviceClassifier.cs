using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;
using UnityEngine.InputSystem.XInput;

namespace HarryTools.InputTool {
    /// <summary> Maps an input device to the <see cref="DeviceKind"/> it belongs to </summary>
    public static class DeviceClassifier {
        // ==================== METHODS ====================
        #region Public Methods
        /// <summary> False for devices that never change the active kind, such as joysticks, pens or touchscreens </summary>
        public static bool TryClassify(InputDevice _device, out DeviceKind _kind) {
            switch (_device) {
                case XInputController _:
                    _kind = DeviceKind.Xbox;
                    return true;
                case DualShockGamepad _:
                    _kind = DeviceKind.PlayStation;
                    return true;
                case Gamepad _:
                    _kind = DeviceKind.Generic;
                    return true;
                case Keyboard _:
                case Mouse _:
                    _kind = DeviceKind.KeyboardMouse;
                    return true;
                default:
                    _kind = DeviceKind.KeyboardMouse;
                    return false;
            }
        }
        #endregion
    }
}
