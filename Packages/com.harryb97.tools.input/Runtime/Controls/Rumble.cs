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
        private float lowSpeed;
        private float highSpeed;
        private float endTime;
        private float remaining;
        private bool pending;
        private bool userPaused;
        private bool focusPaused;

        /// <summary> Whether a rumble is running or waiting for a pause to end </summary>
        internal bool IsActive => pending;
        internal bool IsUserPaused => userPaused;
        private bool IsPaused => userPaused || focusPaused;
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
        /// <summary> Starts the low and high frequency motors at the given speeds (already scaled) for <paramref name="_duration"/> unscaled seconds. While paused the rumble waits and starts on resume. Does nothing without a current gamepad </summary>
        internal void Start(float _low, float _high, float _duration) {
            Gamepad _pad = tracker.CurrentGamepad;
            if (_pad == null || !_pad.added) return;

            if (pending && gamepad != _pad) Stop();
            gamepad = _pad;
            lowSpeed = Mathf.Clamp01(_low);
            highSpeed = Mathf.Clamp01(_high);
            remaining = Mathf.Max(0f, _duration);
            if (!pending) Subscribe();
            pending = true;
            if (IsPaused) return;
            endTime = Clock() + remaining;
            _pad.SetMotorSpeeds(lowSpeed, highSpeed);
        }

        /// <summary> Silences the motors and drops the running or waiting rumble. The pause causes stay as they are. Safe when nothing is rumbling </summary>
        internal void Stop() {
            if (!pending) return;
            pending = false;
            Unsubscribe();
            if (!IsPaused) Silence();
            gamepad = null;
        }

        internal void Pause() => SetCauses(true, focusPaused);

        internal void Resume() => SetCauses(false, focusPaused);

        internal void HandleFocusChanged(bool _focused) => SetCauses(userPaused, !_focused);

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
            if (!pending || IsPaused) return;
            if (Clock() >= endTime) Stop();
        }

        private void SetCauses(bool _user, bool _focus) {
            bool _wasPaused = IsPaused;
            userPaused = _user;
            focusPaused = _focus;
            bool _paused = IsPaused;
            if (_wasPaused == _paused || !pending) return;

            if (_paused) {
                remaining = Mathf.Max(0f, endTime - Clock());
                Silence();
                return;
            }

            Gamepad _pad = tracker.CurrentGamepad;
            if (_pad == null || !_pad.added) {
                Stop();
                return;
            }
            gamepad = _pad;
            endTime = Clock() + remaining;
            _pad.SetMotorSpeeds(lowSpeed, highSpeed);
        }

        private void Silence() {
            if (gamepad != null && gamepad.added) gamepad.SetMotorSpeeds(0f, 0f);
        }

        private void HandleDisconnected(Gamepad _gone) {
            if (pending && _gone == gamepad) Stop();
        }
        #endregion
    }
}
