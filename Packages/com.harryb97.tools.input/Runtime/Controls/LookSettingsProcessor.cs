using UnityEngine;
using UnityEngine.InputSystem;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace HarryTools.InputTool {
    /// <summary> Scales and inverts look input with the current <see cref="ControlSettingsData"/>. Mouse bindings use the mouse values, any other device the stick values </summary>
    internal sealed class LookSettingsProcessor : InputProcessor<Vector2> {
        // ==================== VARIABLES ===================
        #region Variables
        /// <summary> Name the processor is registered under </summary>
        internal const string ProcessorName = "harryLookSettings";

        /// <summary> Values read on every evaluation, so changing them needs no re-resolve of the bindings </summary>
        internal static ControlSettingsData Settings = ControlSettingsData.Default;
        #endregion

        // ==================== METHODS ====================
        #region Public Methods
        public override Vector2 Process(Vector2 _value, InputControl _control) {
            ControlSettingsData _settings = Settings;
            if (_control != null && _control.device is Mouse) {
                _value *= _settings.mouseSensitivity;
                if (_settings.invertMouseX) _value.x = -_value.x;
                if (_settings.invertMouseY) _value.y = -_value.y;
            } else {
                _value *= _settings.stickSensitivity;
                if (_settings.invertGamepadX) _value.x = -_value.x;
                if (_settings.invertGamepadY) _value.y = -_value.y;
            }
            return _value;
        }
        #endregion

        // ==================== INTERNAL ====================
        #region Internal
#if UNITY_EDITOR
        [InitializeOnLoadMethod]
#endif
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        internal static void Register() {
            InputSystem.RegisterProcessor<LookSettingsProcessor>(ProcessorName);
        }
        #endregion
    }
}
