using System;
using UnityEngine;

namespace HarryTools.InputTool {
    /// <summary> Player-facing control options: camera sensitivity, axis inversion and vibration </summary>
    [Serializable]
    public struct ControlSettingsData {
        // ==================== VARIABLES ===================
        #region Fields
        [Tooltip("Multiplier applied to mouse look")]
        public float mouseSensitivity;

        [Tooltip("Multiplier applied to gamepad look")]
        public float stickSensitivity;

        [Tooltip("Negates the vertical axis of mouse look")]
        public bool invertMouseY;

        [Tooltip("Negates the vertical axis of gamepad look")]
        public bool invertGamepadY;

        [Tooltip("Allows the gamepad to vibrate")]
        public bool vibrationEnabled;

        [Tooltip("Multiplier applied to the strength of every vibration")]
        public float vibrationIntensity;
        #endregion

        #region Defaults
        /// <summary> The values used when nothing is configured or saved. A zeroed struct is not the default </summary>
        public static ControlSettingsData Default => new ControlSettingsData {
            mouseSensitivity = 1f,
            stickSensitivity = 1f,
            invertMouseY = false,
            invertGamepadY = false,
            vibrationEnabled = true,
            vibrationIntensity = 1f
        };
        #endregion
    }
}
