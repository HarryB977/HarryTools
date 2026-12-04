using HarryTools.DomainReload;
using UnityEngine;
using UnityEngine.InputSystem;
using Logger = HarryTools.LoggerTool.Logger;

namespace HarryTools.InputTool {
    /// <summary> Entry point of the package. Initializes itself before the first scene loads and on first use </summary>
    public static class GameInput {
        // ==================== VARIABLES ===================
        #region Public Variables
        /// <summary> True while the package is running. False before the first access and after Play mode ends </summary>
        public static bool IsReady => ready && !shutDown;

        /// <summary> The action asset in use: the one in <see cref="GameInputSettings"/>, or the copy of the <see cref="PlayerInput"/> passed to <see cref="UsePlayerInput"/> </summary>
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

        /// <summary> Icons of the actions for the device in use </summary>
        public static InputIcons Icons {
            get {
                Initialize();
                return icons;
            }
        }

        /// <summary> Camera sensitivity, inversion and vibration chosen by the player </summary>
        public static ControlSettings Controls {
            get {
                Initialize();
                return controls;
            }
        }

        /// <summary> Cursor mode per map and temporary cursor requests </summary>
        public static CursorController Cursor {
            get {
                Initialize();
                return cursor;
            }
        }

        /// <summary> True once every area exists. Unlike <see cref="IsReady"/> it is false in the middle of <see cref="Initialize"/> </summary>
        internal static bool CanResolve => IsReady && icons != null && controls != null && selection != null;

        /// <summary> The UI selection keeper, or null outside Play mode. For tests </summary>
        internal static SelectionKeeper Selection => selection;
        #endregion

        #region Private Variables
        private const string LogCategory = "Input";

        // Reset by ResetState, which runs on reload so the old switcher is disposed instead of just dropped
        private static bool ready;
        // Set when Play mode ends: the areas are disposed but kept, so teardown code can still unsubscribe without starting the package again
        private static bool shutDown;
        private static InputActionAsset actions;
        private static MapSwitcher maps;
        private static DeviceTracker device;
        private static BindingsApi bindings;
        private static ControlSettings controls;
        private static InputIcons icons;
        private static CursorController cursor;
        private static SelectionKeeper selection;
        private static bool loading;
        private static bool loadPending;
        private static bool changedWhileLoading;
        private static int loadGeneration;

        // Chosen by the game, so it survives ResetState. Null means the default store
        [ClearOnReload] private static IInputSaveStore customStore;
        [ClearOnReload] private static IInputSaveStore defaultStore;
        #endregion

        // ==================== METHODS ====================
        #region Public Methods
        /// <summary> Applies the settings and the initial map. Safe to call more than once </summary>
        public static void Initialize() {
            if (ready) return;
            ready = true;

            GameInputSettings _settings = GameInputSettings.Current;
            if (_settings == null) {
                Logger.LogWarning(LogCategory, "No GameInputSettings asset found in a Resources folder, so the input API does nothing. Create it from Project Settings > HarryTools > Input.");
            } else if (_settings.Actions == null) {
                Logger.LogWarning(LogCategory, "The GameInputSettings asset has no Actions asset assigned, so the input API does nothing.");
            }

            actions = _settings != null ? _settings.Actions : null;
            BindingSlots.SetGroups(_settings != null ? _settings.KeyboardMouseGroup : GameInputSettings.DefaultKeyboardMouseGroup, _settings != null ? _settings.GamepadGroup : GameInputSettings.DefaultGamepadGroup);
            maps = new MapSwitcher(_settings, actions);
            device = new DeviceTracker(_settings != null ? _settings.MouseSwitchThreshold : GameInputSettings.DefaultMouseSwitchThreshold, _settings != null ? _settings.StickDeadzone : GameInputSettings.DefaultStickDeadzone);
            bindings = new BindingsApi(() => actions, () => GameInputSettings.Current != null ? GameInputSettings.Current.CancelRebindPath : null);
            // Registering again keeps the processor available after the input system drops its registrations
            LookSettingsProcessor.Register();
            icons = new InputIcons(device, bindings, _settings);
#if HARRYTOOLS_INPUT_TEXTEFFECTS
            icons.Changed += InputTextSubstitution.NotifyChanged;
#endif
            controls = new ControlSettings(device, _settings != null ? _settings.DefaultControls : ControlSettingsData.Default);
            bindings.Changed += SaveNow;
            controls.Changed += SaveNow;
            Application.quitting -= HandleQuitting;
            Application.quitting += HandleQuitting;
            InputRunner.Ensure();
            // Created before the initial map is applied, so its Changed event sets the cursor
            cursor = new CursorController(_settings, maps, device);
            selection = new SelectionKeeper(_settings, device);
            InstallLookProcessors(_settings, actions);
            maps.ApplyInitial();
            LoadFromStore();
#if HARRYTOOLS_INPUT_TEXTEFFECTS
            // Texts parsed before the package was ready show the preview icon; they resolve again now
            InputTextSubstitution.NotifyChanged();
#endif
        }

        /// <summary> Replaces where rebinds and control settings are kept. Null goes back to the default store: localdata when installed, otherwise PlayerPrefs. Loads from the new store when the package is already running </summary>
        public static void SetSaveStore(IInputSaveStore _store) {
            customStore = _store;
            if (IsReady) LoadFromStore();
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
            if (_previous != null) {
                // The copy starts from the rebinds made on the asset it replaces
                InputSaveData.Capture(_previous, controls.Current).ApplyTo(actions);
                _previous.Disable();
            }
            InstallLookProcessors(GameInputSettings.Current, actions);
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
            if (!shutDown) DisposeAreas();
            controls = null;
            icons = null;
            cursor = null;
            selection = null;
            bindings = null;
            maps = null;
            device = null;
            actions = null;
            BindingSlots.ResetGroups();
            ready = false;
            shutDown = false;
        }

        /// <summary> Leaving Play mode disposes every area so nothing stays subscribed in Edit mode when domain reload is disabled. The areas are kept until the next Play mode, so OnDisable and OnDestroy code can still reach them without starting the package again </summary>
        internal static void HandleQuitting() {
            if (shutDown) return;
            if (bindings != null) bindings.CancelActive();
            // Rebinds live in the save, not on the project asset between Play sessions
            BindingOverrides.ClearPaths(actions);
            DisposeAreas();
            shutDown = true;
            SelectionKeeper.ClearPanels();
        }
        #endregion

        // ==================== PRIVATE ====================
        #region Private Methods
        private static void DisposeAreas() {
            loadGeneration++;
            loading = false;
            loadPending = false;
            changedWhileLoading = false;
            if (controls != null) controls.Dispose();
            if (icons != null) icons.Dispose();
            LookSettingsProcessor.Settings = ControlSettingsData.Default;
            if (cursor != null) cursor.Dispose();
            if (selection != null) selection.Dispose();
            if (bindings != null) bindings.Dispose();
            if (maps != null) maps.Dispose();
            if (device != null) device.Dispose();
            SpecialPress.ClearRunning();
        }

        private static IInputSaveStore ActiveStore {
            get {
                if (customStore != null) return customStore;
                if (defaultStore == null) {
#if HARRYTOOLS_INPUT_LOCALDATA
                    defaultStore = new LocalDataSaveStore();
#else
                    defaultStore = new PlayerPrefsSaveStore();
#endif
                }
                return defaultStore;
            }
        }

        private static void SaveNow() {
            if (loading || actions == null || controls == null) return;
            if (loadPending) changedWhileLoading = true;
            ActiveStore.Save(InputSaveData.Capture(actions, controls.Current));
        }

        private static void LoadFromStore() {
            if (actions == null) return;
            int _generation = ++loadGeneration;
            loadPending = true;
            changedWhileLoading = false;
            ActiveStore.Load(_data => OnLoaded(_generation, _data));
        }

        private static void OnLoaded(int _generation, InputSaveData _data) {
            // A reset or a newer load happened while the store was reading
            if (_generation != loadGeneration || !IsReady) return;
            loadPending = false;
            // A change made before the load arrived is newer than what the store held, and it was already saved over it, so the loaded data is dropped
            if (changedWhileLoading || actions == null) return;

            // What was loaded replaces the path overrides on the asset, so a store without them (or a different store) does not inherit what an earlier session or store left there. Processor overrides stay
            loading = true;
            try {
                int _cleared = BindingOverrides.ClearPaths(actions);
                int _ignored = _data != null ? _data.ApplyTo(actions) : 0;
                if (_ignored > 0) Logger.LogWarning(LogCategory, $"{_ignored} saved binding(s) were ignored because their action or binding no longer exists in the action asset.");
                if (_data != null && _data.hasControls) controls.ApplyLoaded(_data.controls);
                else controls.ApplyDefaultsLoaded();
                if (_cleared > 0 || (_data != null && _data.bindings.Count > 0)) bindings.NotifyChanged();
            } finally {
                loading = false;
            }
        }

        /// <summary> Adds the look settings processor to every binding of the look actions. Keeps the processors already there and does nothing for bindings that have it </summary>
        private static void InstallLookProcessors(GameInputSettings _settings, InputActionAsset _asset) {
            if (_settings == null || _asset == null) return;
            var _look = _settings.LookActions;
            for (int i = 0; i < _look.Count; i++) {
                if (_look[i] == null || _look[i].action == null) continue;
                InputAction _action = _asset.FindAction(_look[i].action.id.ToString());
                if (_action == null) continue;

                var _bindings = _action.bindings;
                for (int b = 0; b < _bindings.Count; b++) {
                    InputBinding _binding = _bindings[b];
                    if (_binding.isPartOfComposite) continue;
                    string _effective = _binding.effectiveProcessors;
                    if (!string.IsNullOrEmpty(_effective) && _effective.Contains(LookSettingsProcessor.ProcessorName)) continue;
                    string _processors = string.IsNullOrEmpty(_effective) ? LookSettingsProcessor.ProcessorName : _effective + "," + LookSettingsProcessor.ProcessorName;
                    BindingOverrides.SetProcessors(_action, b, _processors);
                }
            }
        }

        /// <summary> Starts the package when a settings asset is in Resources. Without one it waits for the first API access, so settings given with GameInputSettings.Use take effect without a warning </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        internal static void AutoInitialize() {
            if (GameInputSettings.Current == null) return;
            Initialize();
        }
        #endregion
    }
}
