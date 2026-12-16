using System.Collections.Generic;
using HarryTools.DomainReload;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HarryTools.InputTool {
    /// <summary> Project-wide input configuration: the action asset, the maps that stay active, cursor modes and detection thresholds </summary>
    public sealed class GameInputSettings : ScriptableObject {
        // ==================== VARIABLES ===================
        #region Public Variables
        public const string ResourcesName = "GameInputSettings";
        public const float DefaultMouseSwitchThreshold = 10f;
        public const float DefaultStickDeadzone = 0.3f;
        public const string DefaultKeyboardMouseGroup = "Keyboard&Mouse";
        public const string DefaultGamepadGroup = "Gamepad";

        /// <summary> The settings in use: the one set with <see cref="Use"/>, otherwise the asset in Resources. Null when there is none </summary>
        public static GameInputSettings Current {
            get {
                if (current != null) return current;
                // Without an asset the lookup is repeated at most once per frame in play mode
                if (missingChecked && Application.isPlaying && missingFrame == Time.frameCount) return null;
                current = Resources.Load<GameInputSettings>(ResourcesName);
                missingChecked = current == null;
                missingFrame = Time.frameCount;
                return current;
            }
        }

        public InputActionAsset Actions => actions;
        public string InitialMap => initialMap;
        public IReadOnlyList<string> AlwaysActiveMaps => alwaysActiveMaps;
        public IReadOnlyList<MapCursorMode> CursorModes => cursorModes;
        public IReadOnlyList<InputActionReference> LookActions => lookActions;
        public string CancelRebindPath => cancelRebindPath;
        public float MouseSwitchThreshold => mouseSwitchThreshold;
        public float StickDeadzone => stickDeadzone;
        public string KeyboardMouseGroup => keyboardMouseGroup;
        public string GamepadGroup => gamepadGroup;
        public bool ManageSelection => manageSelection;
        public ControlSettingsData DefaultControls => defaultControls;
        public IReadOnlyList<IconSet> IconSets => iconSets;
        #endregion

        #region Private Variables
        [ClearOnReload] private static GameInputSettings current;
        [ClearOnReload] private static bool missingChecked;
        [ClearOnReload] private static int missingFrame;

        [Tooltip("Action asset the package operates on"), SerializeField]
        private InputActionAsset actions;

        [Tooltip("Map enabled at startup. Empty uses the first map of the asset"), MapName("First map of the asset"), SerializeField]
        private string initialMap;

        [Tooltip("Maps that stay enabled whatever the current map is"), MapName, SerializeField]
        private List<string> alwaysActiveMaps = new List<string>();

        [Tooltip("Cursor behaviour while each map is current"), SerializeField]
        private List<MapCursorMode> cursorModes = new List<MapCursorMode>();

        [Tooltip("Look actions that receive the sensitivity and inversion settings"), SerializeField]
        private List<InputActionReference> lookActions = new List<InputActionReference>();

        [Tooltip("Control path that cancels a rebinding"), SerializeField]
        private string cancelRebindPath = "<Keyboard>/escape";

        [Tooltip("Accumulated mouse movement in pixels needed to switch the active device to keyboard and mouse"), SerializeField, Min(0f)]
        private float mouseSwitchThreshold = DefaultMouseSwitchThreshold;

        [Tooltip("Stick magnitude needed to count as gamepad input"), SerializeField, Range(0f, 1f)]
        private float stickDeadzone = DefaultStickDeadzone;

        [Header("Control Scheme Groups")]
        [Tooltip("Control scheme group that marks a binding as keyboard and mouse. Matching ignores case. Empty classifies keyboard and mouse bindings by their path only"), SerializeField]
        private string keyboardMouseGroup = DefaultKeyboardMouseGroup;

        [Tooltip("Control scheme group that marks a binding as gamepad. Matching ignores case. Empty classifies gamepad bindings by their path only"), SerializeField]
        private string gamepadGroup = DefaultGamepadGroup;

        [Tooltip("Keeps a UI element selected while a gamepad or keyboard drives the UI, remembering the last element used in each SelectionPanel, and clears the selection when the mouse takes over"), SerializeField]
        private bool manageSelection = true;

        [Tooltip("Control settings used until the player changes them"), SerializeField]
        private ControlSettingsData defaultControls = ControlSettingsData.Default;

        [Tooltip("Icon sets, one per device family"), SerializeField]
        private List<IconSet> iconSets = new List<IconSet>();
        #endregion

        // ==================== METHODS ====================
        #region Public Methods
        /// <summary> Sets the settings in use, for settings that are not in a Resources folder. Null goes back to the asset in Resources. It restarts the package, so call it before anything subscribes: existing subscribers to the package events stop receiving them </summary>
        public static void Use(GameInputSettings _settings) {
            current = _settings;
            missingChecked = false;
            GameInput.ResetState();
        }
        #endregion

        // ==================== INTERNAL ====================
        #region Internal
        /// <summary> Fills the asset and the maps that stay active. For in-memory instances </summary>
        internal GameInputSettings Configure(InputActionAsset _actions, string _initialMap, params string[] _alwaysActive) {
            actions = _actions;
            initialMap = _initialMap;
            alwaysActiveMaps = new List<string>(_alwaysActive);
            return this;
        }

        /// <summary> Sets the look actions that receive the sensitivity and inversion settings. For in-memory instances </summary>
        internal GameInputSettings ConfigureLook(params InputActionReference[] _look) {
            lookActions = new List<InputActionReference>(_look);
            return this;
        }

        /// <summary> Sets the icon sets. For in-memory instances </summary>
        internal GameInputSettings ConfigureIcons(params IconSet[] _sets) {
            iconSets = new List<IconSet>(_sets);
            return this;
        }

        /// <summary> Sets the cursor mode of each map. For in-memory instances </summary>
        internal GameInputSettings ConfigureCursor(params MapCursorMode[] _modes) {
            cursorModes = new List<MapCursorMode>(_modes);
            return this;
        }

        /// <summary> Sets the control scheme group names. For in-memory instances </summary>
        internal GameInputSettings ConfigureGroups(string _keyboardMouse, string _gamepad) {
            keyboardMouseGroup = _keyboardMouse;
            gamepadGroup = _gamepad;
            return this;
        }

        /// <summary> Turns the UI selection management on or off. For in-memory instances </summary>
        internal GameInputSettings ConfigureSelection(bool _manage) {
            manageSelection = _manage;
            return this;
        }

        /// <summary> Sets the control settings used before the player changes them. For in-memory instances </summary>
        internal GameInputSettings ConfigureControls(ControlSettingsData _controls) {
            defaultControls = _controls;
            return this;
        }
        #endregion
    }
}
