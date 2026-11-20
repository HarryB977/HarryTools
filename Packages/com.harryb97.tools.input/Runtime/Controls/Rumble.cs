using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HarryTools.InputTool {
    /// <summary> Drives the motors of the current gamepad for a limited time. A new rumble replaces the running one </summary>
    internal sealed class RumbleDriver : IDisposable {
        // ==================== VARIABLES ===================
        #region Variables
        private readonly DeviceTracker tracker;
        private readonly Action tickHandler;
        private readonly Action<Gamepad> disconnectedHandler;
        /// <summary> Unscaled time source. Tests replace it, since a frame loop test cannot deliver input events </summary>
        internal static Func<float> Clock = () => Time.unscaledTime;

        private InputRunner runner;
        private Gamepad gamepad;
        private float endTime;
        private bool active;

        internal bool IsActive => active;
        #endregion

        // ==================== CONSTRUCTOR ====================
        internal RumbleDriver(DeviceTracker _tracker) {
            tracker = _tracker;
            tickHandler = Tick;
            disconnectedHandler = HandleDisconnected;
            tracker.GamepadDisconnected += disconnectedHandler;
        }

        // ==================== METHODS ====================
        #region Internal Methods
        /// <summary> Starts the motors at <paramref name="_strength"/> (already scaled) for <paramref name="_duration"/> unscaled seconds. Does nothing without a current gamepad </summary>
        internal void Start(float _strength, float _duration) {
            Gamepad _pad = tracker.CurrentGamepad;
            if (_pad == null || !_pad.added) return;

            if (active && gamepad != _pad) Stop();
            gamepad = _pad;
            float _speed = Mathf.Clamp01(_strength);
            _pad.SetMotorSpeeds(_speed, _speed);
            endTime = Clock() + Mathf.Max(0f, _duration);
            if (!active) Subscribe();
            active = true;
        }

        /// <summary> Silences the motors and ends the timer. Safe when nothing is rumbling </summary>
        internal void Stop() {
            if (!active) return;
            active = false;
            Unsubscribe();
            if (gamepad != null && gamepad.added) gamepad.SetMotorSpeeds(0f, 0f);
            gamepad = null;
        }

        internal void HandleFocusChanged(bool _focused) {
            if (!_focused) Stop();
        }

        public void Dispose() {
            Stop();
            tracker.GamepadDisconnected -= disconnectedHandler;
        }
        #endregion

        // ==================== PRIVATE ====================
        #region Private Methods
        private void Subscribe() {
            runner = InputRunner.Ensure();
            if (runner != null) runner.Ticked += tickHandler;
        }

        private void Unsubscribe() {
            if (runner != null) runner.Ticked -= tickHandler;
            runner = null;
        }

        internal void Tick() {
            if (Clock() >= endTime) Stop();
        }

        private void HandleDisconnected(Gamepad _gone) {
            if (active && _gone == gamepad) Stop();
        }
        #endregion
    }
}
