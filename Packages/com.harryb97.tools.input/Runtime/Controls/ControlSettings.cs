using System;
using UnityEngine;

namespace HarryTools.InputTool {
    /// <summary> Camera sensitivity, axis inversion and vibration chosen by the player. Reached through <see cref="GameInput.Controls"/> </summary>
    public sealed class ControlSettings : IDisposable {
        // ==================== VARIABLES ===================
        #region Public Variables
        public ControlSettingsData Current => current;

        /// <summary> Raised after <see cref="Set"/>, <see cref="ResetToDefaults"/> and after saved settings are loaded </summary>
        public event Action Changed;
        #endregion

        #region Private Variables
        private readonly RumbleDriver rumble;
        private ControlSettingsData current;
        private ControlSettingsData defaults;
        private bool disposed;
        #endregion

        // ==================== CONSTRUCTOR ====================
        internal ControlSettings(DeviceTracker _tracker, ControlSettingsData _defaults) {
            defaults = Sanitize(_defaults);
            rumble = new RumbleDriver(_tracker);
            Application.focusChanged += rumble.HandleFocusChanged;
            Apply(defaults);
        }

        // ==================== METHODS ====================
        #region Public Methods
        /// <summary> Applies the settings, saves them and raises <see cref="Changed"/> </summary>
        public void Set(ControlSettingsData _data) {
            Apply(_data);
            Changed?.Invoke();
        }

        /// <summary> Goes back to the defaults of the GameInputSettings asset </summary>
        public void ResetToDefaults() {
            Set(defaults);
        }

        /// <summary> Vibrates the current gamepad. The strength is multiplied by the vibration intensity setting. Does nothing when vibration is disabled or no gamepad is in use </summary>
        /// <param name="_intensity"> Strength from 0 to 1 </param>
        /// <param name="_duration"> Unscaled seconds </param>
        public void Rumble(float _intensity, float _duration) {
            if (disposed) return;
            if (!current.vibrationEnabled) return;
            rumble.Start(Mathf.Clamp01(_intensity * current.vibrationIntensity), _duration);
        }

        public void StopRumble() {
            rumble.Stop();
        }

        public void Dispose() {
            if (disposed) return;
            disposed = true;
            Application.focusChanged -= rumble.HandleFocusChanged;
            rumble.Dispose();
            Changed = null;
        }
        #endregion

        // ==================== INTERNAL ====================
        #region Internal
        /// <summary> Applies loaded settings and raises <see cref="Changed"/> </summary>
        internal void ApplyLoaded(ControlSettingsData _data) {
            Apply(_data);
            Changed?.Invoke();
        }

        /// <summary> Goes back to the defaults after a load that found no saved settings. Raises <see cref="Changed"/> only when something differs </summary>
        internal void ApplyDefaultsLoaded() {
            ControlSettingsData _before = current;
            Apply(defaults);
            bool _same = _before.mouseSensitivity == current.mouseSensitivity && _before.stickSensitivity == current.stickSensitivity
                && _before.invertMouseY == current.invertMouseY && _before.invertGamepadY == current.invertGamepadY
                && _before.vibrationEnabled == current.vibrationEnabled && _before.vibrationIntensity == current.vibrationIntensity;
            if (!_same) Changed?.Invoke();
        }

        /// <summary> For tests: whether a rumble is running and the timer is subscribed </summary>
        internal bool IsRumbling => rumble.IsActive;

        /// <summary> For tests: runs the timer check the input runner does every frame </summary>
        internal void TickRumble() {
            rumble.Tick();
        }

        /// <summary> For tests: the focus callback the application raises </summary>
        internal void HandleFocusChanged(bool _focused) {
            rumble.HandleFocusChanged(_focused);
        }
        #endregion

        // ==================== PRIVATE ====================
        #region Private Methods
        private void Apply(ControlSettingsData _data) {
            current = Sanitize(_data);
            LookSettingsProcessor.Settings = current;
            if (!current.vibrationEnabled) rumble.Stop();
        }

        private static ControlSettingsData Sanitize(ControlSettingsData _data) {
            _data.mouseSensitivity = Mathf.Max(0f, _data.mouseSensitivity);
            _data.stickSensitivity = Mathf.Max(0f, _data.stickSensitivity);
            _data.vibrationIntensity = Mathf.Clamp01(_data.vibrationIntensity);
            return _data;
        }
        #endregion
    }
}
