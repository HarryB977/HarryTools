using HarryTools.DomainReload;
using UnityEngine;
using UnityEngine.InputSystem;
using Logger = HarryTools.LoggerTool.Logger;

namespace HarryTools.InputTool {
    /// <summary> Entry point of the package. Initializes itself before the first scene loads and on first use </summary>
    public static class GameInput {
        // ==================== VARIABLES ===================
        #region Public Variables
        public static bool IsReady => ready;

        /// <summary> The action asset in use: the one in <see cref="InputSettings"/>, or the copy of the <see cref="PlayerInput"/> passed to <see cref="UsePlayerInput"/> </summary>
        public static InputActionAsset Actions {
            get {
                Initialize();
                return actions;
            }
        }

        public static MapSwitcher Maps {
            get {
                Initialize();
                return maps;
            }
        }

        /// <summary> Follows the kind of device in use </summary>
        public static DeviceTracker Device {
            get {
                Initialize();
                return device;
            }
        }

        /// <summary> Rebinding, clearing and resetting of binding slots </summary>
        public static BindingsApi Bindings {
            get {
                Initialize();
                return bindings;
            }
        }
        #endregion

        #region Private Variables
        private const string LogCategory = "Input";

        // Reset by ResetState, which runs on reload so the old switcher is disposed instead of just dropped
        private static bool ready;
        private static InputActionAsset actions;
        private static MapSwitcher maps;
        private static DeviceTracker device;
        private static BindingsApi bindings;
        #endregion

        // ==================== METHODS ====================
        #region Public Methods
        /// <summary> Applies the settings and the initial map. Safe to call more than once </summary>
        public static void Initialize() {
            if (ready) return;
            ready = true;

            InputSettings _settings = InputSettings.Current;
            if (_settings == null) {
                Logger.LogWarning(LogCategory, "No InputSettings asset found in a Resources folder, so the input API does nothing. Create it from Project Settings > HarryTools > Input.");
            } else if (_settings.Actions == null) {
                Logger.LogWarning(LogCategory, "The InputSettings asset has no Actions asset assigned, so the input API does nothing.");
            }

            actions = _settings != null ? _settings.Actions : null;
            maps = new MapSwitcher(_settings, actions);
            device = new DeviceTracker(_settings != null ? _settings.MouseSwitchThreshold : InputSettings.DefaultMouseSwitchThreshold, _settings != null ? _settings.StickDeadzone : InputSettings.DefaultStickDeadzone);
            bindings = new BindingsApi(() => actions, () => InputSettings.Current != null ? InputSettings.Current.CancelRebindPath : null);
            Application.quitting -= HandleQuitting;
            Application.quitting += HandleQuitting;
            InputRunner.Ensure();
            maps.ApplyInitial();
        }

        /// <summary> Makes the package operate on the action copy owned by this player input </summary>
        public static void UsePlayerInput(PlayerInput _playerInput) {
            Initialize();
            if (_playerInput == null || _playerInput.actions == null) {
                Logger.LogWarning(LogCategory, "UsePlayerInput needs a PlayerInput with an actions asset.");
                return;
            }
            if (_playerInput.actions == actions) return;

            InputActionAsset _previous = actions;
            actions = _playerInput.actions;
            if (_previous != null) _previous.Disable();
            maps.Rebase(actions);
        }

        /// <summary> The action of the active asset with the same id as the reference. Works with the copy a PlayerInput makes </summary>
        public static InputAction Resolve(InputActionReference _reference) {
            if (_reference == null) return null;
            Initialize();
            InputAction _source = _reference.action;
            if (_source == null) return null;
            if (actions == null) return _source;
            return actions.FindAction(_source.id.ToString());
        }

        /// <summary> The action of the active asset named "Map/Action", or null </summary>
        public static InputAction Find(string _mapSlashAction) {
            Initialize();
            if (actions == null || string.IsNullOrEmpty(_mapSlashAction)) return null;
            return actions.FindAction(_mapSlashAction);
        }
        #endregion

        // ==================== INTERNAL ====================
        #region Internal
        /// <summary> Forgets everything so the next access initializes again with the current settings </summary>
        [ExecuteOnReload]
        internal static void ResetState() {
            if (bindings != null) bindings.Dispose();
            bindings = null;
            if (maps != null) maps.Dispose();
            maps = null;
            if (device != null) device.Dispose();
            device = null;
            actions = null;
            ready = false;
        }

        /// <summary> Cancels the rebinding in progress, so leaving Play mode does not keep its hooks or its disabled action </summary>
        internal static void HandleQuitting() {
            if (bindings != null) bindings.CancelActive();
        }
        #endregion

        // ==================== PRIVATE ====================
        #region Private Methods
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void AutoInitialize() {
            Initialize();
        }
        #endregion
    }
}
