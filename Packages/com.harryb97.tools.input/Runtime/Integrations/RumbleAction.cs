#if HARRYTOOLS_INPUT_LOGIC
using System;
using UnityEngine;
using UnityEngine.Serialization;

using HarryTools.Actions;
using HarryTools.Conditions;
using HarryTools.SerializeReferences;

namespace HarryTools.InputTool {
    /// <summary> Vibrates the gamepad in use, scaled by the vibration setting of the player </summary>
    [Serializable, TypeMenu("Input/Rumble")]
    public sealed class RumbleAction : InstantAction {
        // ==================== VARIABLES ===================
        #region Private Variables
        [Tooltip("Strength of the low-frequency (heavy) motor"), SerializeField, Range(0f, 1f), FormerlySerializedAs("intensity")] private float lowFrequency = 0.5f;
        [Tooltip("Strength of the high-frequency (light) motor"), SerializeField, Range(0f, 1f), FormerlySerializedAs("intensity")] private float highFrequency = 0.5f;
        [Tooltip("Seconds the vibration lasts, ignoring the time scale"), SerializeField, Min(0f)] private float duration = 0.2f;
        #endregion

        // ==================== CONSTRUCTORS ===================
        public RumbleAction() { }

        public RumbleAction(float _low, float _high, float _duration) {
            lowFrequency = _low;
            highFrequency = _high;
            duration = _duration;
        }

        // ==================== METHODS ====================
        protected override void Execute(LogicContext _context) => GameInput.Controls.Rumble(lowFrequency, highFrequency, duration);

        internal float LowFrequency => lowFrequency;
        internal float HighFrequency => highFrequency;
    }
}
#endif
