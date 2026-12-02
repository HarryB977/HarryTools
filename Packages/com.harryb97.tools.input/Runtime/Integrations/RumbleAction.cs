#if HARRYTOOLS_INPUT_LOGIC
using System;
using UnityEngine;

using HarryTools.Actions;
using HarryTools.Conditions;
using HarryTools.SerializeReferences;

namespace HarryTools.InputTool {
    /// <summary> Vibrates the gamepad in use, scaled by the vibration setting of the player </summary>
    [Serializable, TypeMenu("Input/Rumble")]
    public sealed class RumbleAction : InstantAction {
        // ==================== VARIABLES ===================
        #region Private Variables
        [Tooltip("Strength of the vibration"), SerializeField, Range(0f, 1f)] private float intensity = 0.5f;
        [Tooltip("Seconds the vibration lasts, ignoring the time scale"), SerializeField, Min(0f)] private float duration = 0.2f;
        #endregion

        // ==================== CONSTRUCTORS ===================
        public RumbleAction() { }

        public RumbleAction(float _intensity, float _duration) {
            intensity = _intensity;
            duration = _duration;
        }

        // ==================== METHODS ====================
        protected override void Execute(LogicContext _context) => GameInput.Controls.Rumble(intensity, duration);
    }
}
#endif
