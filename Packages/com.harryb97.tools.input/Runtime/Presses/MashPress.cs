using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HarryTools.InputTool {
    /// <summary> Each press adds to <see cref="Progress"/>, which decays over time. Raises <see cref="Won"/> at 1, or <see cref="Lost"/> when the time limit runs out </summary>
    public sealed class MashPress : SpecialPress {
        // ==================== VARIABLES ===================
        #region Variables
        private readonly float perPress;
        private readonly float decayPerSecond;
        private readonly float timeLimit;

        /// <summary> Fill from 0 to 1 </summary>
        public float Progress { get; private set; }
        /// <summary> Seconds left, or 0 when there is no time limit </summary>
        public float RemainingTime { get; private set; }
        /// <summary> Raised once when the progress reaches 1 </summary>
        public event Action Won;
        /// <summary> Raised once when the time limit runs out before winning </summary>
        public event Action Lost;
        #endregion

        // ==================== CONSTRUCTOR ====================
        /// <param name="_perPress">Progress added by each press</param>
        /// <param name="_decayPerSecond">Progress lost per second</param>
        /// <param name="_timeLimit">Seconds before losing. Zero or less means no limit</param>
        public MashPress(InputAction _action, float _perPress, float _decayPerSecond, float _timeLimit = 0f) : base(_action) {
            perPress = _perPress;
            decayPerSecond = _decayPerSecond;
            timeLimit = _timeLimit;
            RemainingTime = Mathf.Max(0f, _timeLimit);
        }

        /// <inheritdoc cref="MashPress(InputAction, float, float, float)"/>
        public MashPress(InputActionReference _action, float _perPress, float _decayPerSecond, float _timeLimit = 0f) : this(GameInput.Resolve(_action), _perPress, _decayPerSecond, _timeLimit) { }

        // ==================== METHODS ====================
        #region Methods
        protected internal override void Step(float _dt, bool _pressedThisFrame, bool _isHeld) {
            if (IsFinished) return;
            Progress = Mathf.Max(0f, Progress - decayPerSecond * _dt);
            if (_pressedThisFrame) Progress = Mathf.Min(1f, Progress + perPress);

            if (Progress >= 1f) {
                if (Finish()) Won?.Invoke();
                return;
            }

            if (timeLimit > 0f) {
                RemainingTime = Mathf.Max(0f, RemainingTime - _dt);
                if (RemainingTime <= 0f && Finish()) Lost?.Invoke();
            }
        }

        protected override void ResetState() {
            Progress = 0f;
            RemainingTime = Mathf.Max(0f, timeLimit);
        }
        #endregion
    }
}
