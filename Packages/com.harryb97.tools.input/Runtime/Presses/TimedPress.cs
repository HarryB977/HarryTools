using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HarryTools.InputTool {
    /// <summary> A single press judged by when it happens. The windows are centered on half of the duration. The first press ends it, and so does the duration running out </summary>
    public sealed class TimedPress : SpecialPress {
        // ==================== VARIABLES ===================
        #region Variables
        private readonly float duration;
        private readonly float perfectWindow;
        private readonly float goodWindow;

        /// <summary> Seconds since the press started </summary>
        public float Elapsed { get; private set; }
        /// <summary> Seconds left before it ends as a miss </summary>
        public float Remaining => Mathf.Max(0f, duration - Elapsed);
        /// <summary> <see cref="TimedResult.None"/> until the press finishes </summary>
        public TimedResult Result { get; private set; }
        /// <summary> Raised once with the result. The press stops right after </summary>
        public event Action<TimedResult> Finished;
        #endregion

        // ==================== CONSTRUCTOR ====================
        /// <param name="_duration">Seconds before it ends as a miss</param>
        /// <param name="_perfectWindow">Total width of the perfect window</param>
        /// <param name="_goodWindow">Total width of the good window</param>
        public TimedPress(InputAction _action, float _duration, float _perfectWindow, float _goodWindow) : base(_action) {
            duration = _duration;
            perfectWindow = _perfectWindow;
            goodWindow = _goodWindow;
        }

        /// <inheritdoc cref="TimedPress(InputAction, float, float, float)"/>
        public TimedPress(InputActionReference _action, float _duration, float _perfectWindow, float _goodWindow) : this(GameInput.Resolve(_action), _duration, _perfectWindow, _goodWindow) { }

        // ==================== METHODS ====================
        #region Methods
        protected internal override void Step(float _dt, bool _pressedThisFrame, bool _isHeld) {
            if (IsFinished) return;
            Elapsed += _dt;

            if (_pressedThisFrame) {
                float _distance = Mathf.Abs(Elapsed - duration * 0.5f);
                if (_distance <= perfectWindow * 0.5f) End(TimedResult.Perfect);
                else if (_distance <= goodWindow * 0.5f) End(TimedResult.Good);
                else End(TimedResult.Miss);
            } else if (Elapsed >= duration) {
                End(TimedResult.Miss);
            }
        }

        protected override void ResetState() {
            Elapsed = 0f;
            Result = TimedResult.None;
        }

        private void End(TimedResult _result) {
            if (!Finish()) return;
            Result = _result;
            Finished?.Invoke(_result);
        }
        #endregion
    }
}
