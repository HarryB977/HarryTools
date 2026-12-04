using System;
using UnityEngine;

namespace HarryTools.InputTool {
    /// <summary> Player-facing control options: camera sensitivity, axis inversion and vibration </summary>
    [Serializable]
    public struct ControlSettingsData : IEquatable<ControlSettingsData> {
        // ==================== VARIABLES ===================
        #region Fields
        [Tooltip("Multiplier applied to mouse look")]
        public float mouseSensitivity;

        [Tooltip("Multiplier applied to gamepad look")]
        public float stickSensitivity;

        [Tooltip("Negates the horizontal axis of mouse look")]
        public bool invertMouseX;

        [Tooltip("Negates the vertical axis of mouse look")]
        public bool invertMouseY;

        [Tooltip("Negates the horizontal axis of gamepad look")]
        public bool invertGamepadX;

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
            invertMouseX = false,
            invertGamepadX = false,
            invertMouseY = false,
            invertGamepadY = false,
            vibrationEnabled = true,
            vibrationIntensity = 1f
        };
        #endregion

        #region Equality
        public bool Equals(ControlSettingsData _other) {
            return mouseSensitivity == _other.mouseSensitivity && stickSensitivity == _other.stickSensitivity
                && invertMouseX == _other.invertMouseX && invertGamepadX == _other.invertGamepadX
                && invertMouseY == _other.invertMouseY && invertGamepadY == _other.invertGamepadY
                && vibrationEnabled == _other.vibrationEnabled && vibrationIntensity == _other.vibrationIntensity;
        }

        public override bool Equals(object _obj) {
            return _obj is ControlSettingsData _other && Equals(_other);
        }

        public override int GetHashCode() {
            HashCode _hash = new HashCode();
            _hash.Add(mouseSensitivity);
            _hash.Add(stickSensitivity);
            _hash.Add(invertMouseX);
            _hash.Add(invertGamepadX);
            _hash.Add(invertMouseY);
            _hash.Add(invertGamepadY);
            _hash.Add(vibrationEnabled);
            _hash.Add(vibrationIntensity);
            return _hash.ToHashCode();
        }
        #endregion
    }
}
