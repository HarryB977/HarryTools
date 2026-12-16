using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HarryTools.InputTool {
    /// <summary> Fills <see cref="Progress"/> while the action is held and raises <see cref="Completed"/> once when it reaches 1 </summary>
    public sealed class HoldPress : SpecialPress {
        // ==================== VARIABLES ===================
        #region Variables
        private readonly float duration;
        private readonly float releaseDecayPerSecond;

        /// <summary> Fill from 0 to 1 </summary>
        public float Progress { get; private set; }
        /// <summary> Raised once when the hold is complete. The press stops right after </summary>
        public event Action Completed;
        #endregion

        // ==================== CONSTRUCTOR ====================
        /// <param name="_duration">Seconds of holding needed</param>
        /// <param name="_releaseDecayPerSecond">Progress lost per second after releasing. Zero or less resets it at once</param>
        public HoldPress(InputAction _action, float _duration, float _releaseDecayPerSecond = 0f) : base(_action) {
            duration = _duration;
            releaseDecayPerSecond = _releaseDecayPerSecond;
        }

        /// <inheritdoc cref="HoldPress(InputAction, float, float)"/>
        public HoldPress(InputActionReference _action, float _duration, float _releaseDecayPerSecond = 0f) : this(GameInput.Resolve(_action), _duration, _releaseDecayPerSecond) { }

        // ==================== METHODS ====================
        #region Methods
        protected internal override void Step(float _dt, bool _pressedThisFrame, bool _isHeld) {
            if (IsFinished) return;
            if (_isHeld) {
                Progress = duration <= 0f ? 1f : Mathf.Min(1f, Progress + _dt / duration);
            } else if (releaseDecayPerSecond <= 0f) {
                Progress = 0f;
            } else {
                Progress = Mathf.Max(0f, Progress - releaseDecayPerSecond * _dt);
            }

            if (Progress >= 1f && Finish()) Completed?.Invoke();
        }

        protected override void ResetState() {
            Progress = 0f;
        }
        #endregion
    }
}
