using System;
using System.Collections.Generic;
using HarryTools.DomainReload;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HarryTools.InputTool {
    /// <summary> Base of the presses that are advanced over time. A running press is ticked by the hidden <see cref="InputRunner"/>, reading its action each frame. The action must be enabled by the game </summary>
    public abstract class SpecialPress {
        // ==================== VARIABLES ===================
        #region Variables
        private static readonly List<SpecialPress> running = new List<SpecialPress>();
        [ClearOnReload] private static InputRunner runner;
        [ClearOnReload] private static bool ticking;
        private static readonly Action tickHandler = TickAll;

        private bool registered;
        private bool finished;

        /// <summary> The action this press reads </summary>
        public InputAction Action { get; }
        /// <summary> True between <see cref="Start"/> and <see cref="Stop"/> or the end of the press </summary>
        public bool IsRunning { get; private set; }
        /// <summary> While true the press keeps its state and ignores the action </summary>
        public bool Paused { get; set; }
        /// <summary> Advances with unscaled time instead of scaled time </summary>
        public bool UseUnscaledTime { get; set; }

        internal static int RunningCount {
            get {
                int _count = 0;
                for (int i = 0; i < running.Count; i++) if (running[i] != null) _count++;
                return _count;
            }
        }
        #endregion

        // ==================== CONSTRUCTOR ====================
        protected SpecialPress(InputAction _action) {
            Action = _action;
        }

        // ==================== METHODS ====================
        #region Public Methods
        /// <summary> Resets the press and registers it to be ticked every frame </summary>
        public void Start() {
            ResetState();
            finished = false;
            IsRunning = true;
            Register();
        }

        /// <summary> Stops ticking. The state is kept until the next <see cref="Start"/> </summary>
        public void Stop() {
            IsRunning = false;
            Unregister();
        }

        /// <summary> Reads the action and advances the press by <paramref name="_dt"/> seconds. Does nothing when no time passed, so a press does not react while time is stopped </summary>
        public void Tick(float _dt) {
            if (!IsRunning || Paused || finished || Action == null || _dt <= 0f) return;
            Step(_dt, Action.WasPressedThisFrame(), Action.IsPressed());
        }
        #endregion

        #region Protected Methods
        /// <summary> Advances the press logic. Separate from <see cref="Tick"/> so it does not depend on an action </summary>
        protected internal abstract void Step(float _dt, bool _pressedThisFrame, bool _isHeld);

        /// <summary> Returns the press to its initial state </summary>
        protected abstract void ResetState();

        /// <summary> Marks the press as done, stops it and returns false when it already finished </summary>
        protected bool Finish() {
            if (finished) return false;
            finished = true;
            Stop();
            return true;
        }

        protected bool IsFinished => finished;
        #endregion

        // ==================== REGISTRY ====================
        #region Registry
        private void Register() {
            if (registered) return;
            registered = true;
            running.Add(this);
            if (runner == null) {
                runner = InputRunner.Ensure();
                if (runner != null) runner.Ticked += tickHandler;
            }
        }

        private void Unregister() {
            if (!registered) return;
            registered = false;
            int _index = running.IndexOf(this);
            if (_index < 0) return;
            // While ticking the slot is only emptied, so the walk keeps its indices
            if (ticking) running[_index] = null;
            else running.RemoveAt(_index);
            if (!ticking && running.Count == 0) Detach();
        }

        private static void Detach() {
            if (runner != null) runner.Ticked -= tickHandler;
            runner = null;
        }

        /// <summary> Ticks every running press once. Presses started during the walk begin next frame </summary>
        internal static void TickAll() {
            if (ticking) return;
            ticking = true;
            try {
                int _count = running.Count;
                // The bound is checked every step, since a callback can clear the registry
                for (int i = 0; i < _count && i < running.Count; i++) {
                    SpecialPress _press = running[i];
                    if (_press == null) continue;
                    try {
                        _press.Tick(_press.UseUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime);
                    } catch (Exception _exception) {
                        // A throwing callback must not stop the other presses
                        Debug.LogException(_exception);
                    }
                }
            } finally {
                ticking = false;
                int _write = 0;
                for (int i = 0; i < running.Count; i++) {
                    if (running[i] == null) continue;
                    running[_write++] = running[i];
                }
                if (_write < running.Count) running.RemoveRange(_write, running.Count - _write);
                if (running.Count == 0) Detach();
            }
        }

        /// <summary> Forgets every running press. Runs on reload and when the game quits </summary>
        [ExecuteOnReload]
        internal static void ClearRunning() {
            for (int i = 0; i < running.Count; i++) {
                if (running[i] == null) continue;
                running[i].registered = false;
                running[i].IsRunning = false;
            }
            running.Clear();
            Detach();
        }
        #endregion
    }
}
