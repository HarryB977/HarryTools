#if HARRYTOOLS_INPUT_LOGIC
using System;
using UnityEngine;

using HarryTools.Conditions;
using HarryTools.SerializeReferences;

namespace HarryTools.InputTool {
    /// <summary> Passes while the device in use is of the chosen kind, or any gamepad kind </summary>
    [Serializable, TypeMenu("Input/Device Kind")]
    public sealed class DeviceKindCondition : Condition {
        // ==================== VARIABLES ===================
        #region Private Variables
        [SerializeField] private DeviceKind kind = DeviceKind.KeyboardMouse;
        [Tooltip("Accepts Xbox, PlayStation and Generic gamepads, ignoring the kind"), SerializeField] private bool anyGamepad;
        #endregion

        // ==================== CONSTRUCTORS ===================
        public DeviceKindCondition() { }

        public DeviceKindCondition(DeviceKind _kind, bool _anyGamepad) {
            kind = _kind;
            anyGamepad = _anyGamepad;
        }

        // ==================== METHODS ====================
        protected override bool Evaluate(LogicContext _context) {
            DeviceKind _current = GameInput.Device.Current;
            if (anyGamepad) return _current != DeviceKind.KeyboardMouse;
            return _current == kind;
        }
    }
}
#endif
