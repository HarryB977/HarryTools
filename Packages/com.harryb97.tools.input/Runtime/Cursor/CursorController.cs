using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HarryTools.InputTool {
    /// <summary> Owns the mouse cursor: applies the mode of the current map, or of the newest live request, and hides the cursor while a gamepad is in use. Reached through <see cref="GameInput.Cursor"/> </summary>
    public sealed class CursorController {
        // ==================== VARIABLES ===================
        #region Public Variables
        /// <summary> The mode in force: the newest live request, else the mode of the current map, else <see cref="MapCursorStyle.Free"/> </summary>
        public MapCursorStyle Effective {
            get {
                if (requests.Count > 0) return requests[requests.Count - 1].Mode;
                return MapMode();
            }
        }
        #endregion

        #region Internal Variables
        /// <summary> Lock state set on the last apply. For tests, since the Editor may not keep Cursor.lockState without Game view focus </summary>
        internal CursorLockMode LastLockState { get; private set; }

        /// <summary> Visibility set on the last apply </summary>
        internal bool LastVisible { get; private set; } = true;
        #endregion

        #region Private Variables
        private readonly GameInputSettings settings;
        private readonly MapSwitcher maps;
        private readonly DeviceTracker device;
        private readonly Action<InputActionMap, InputActionMap> mapChangedHandler;
        private readonly Action<DeviceKind, DeviceKind> deviceChangedHandler;
        private readonly List<CursorRequest> requests = new List<CursorRequest>();
        private bool disposed;
        #endregion

        // ==================== CONSTRUCTOR ====================
        internal CursorController(GameInputSettings _settings, MapSwitcher _maps, DeviceTracker _device) {
            settings = _settings;
            maps = _maps;
            device = _device;
            mapChangedHandler = OnMapChanged;
            deviceChangedHandler = OnDeviceChanged;
            maps.Changed += mapChangedHandler;
            device.Changed += deviceChangedHandler;
        }

        // ==================== METHODS ====================
        #region Public Methods
        /// <summary> Puts <paramref name="_mode"/> above the map mode until the returned request is released. With several live requests the newest one wins </summary>
        public CursorRequest Request(MapCursorStyle _mode) {
            CursorRequest _request = new CursorRequest(this, _mode);
            if (disposed) {
                _request.Detach();
                return _request;
            }
            requests.Add(_request);
            Apply();
            return _request;
        }

        /// <summary> Sets the cursor lock state and visibility from <see cref="Effective"/> and the device in use. Runs on its own after every map, device or request change </summary>
        public void Apply() {
            if (disposed) return;
            CursorLockMode _lock;
            bool _visible;
            switch (Effective) {
                case MapCursorStyle.Confined:
                    _lock = CursorLockMode.Confined;
                    _visible = true;
                    break;
                case MapCursorStyle.LockedHidden:
                    _lock = CursorLockMode.Locked;
                    _visible = false;
                    break;
                default:
                    _lock = CursorLockMode.None;
                    _visible = true;
                    break;
            }
            // With a gamepad the cursor is hidden whatever the mode, and the lock state stays the one of the mode
            if (device.IsGamepad) _visible = false;

            LastLockState = _lock;
            LastVisible = _visible;
            // The package can be initialized by editor code, which must not take the Editor's cursor
            if (!Application.isPlaying) return;
            UnityEngine.Cursor.lockState = _lock;
            UnityEngine.Cursor.visible = _visible;
        }
        #endregion

        // ==================== INTERNAL ====================
        #region Internal
        /// <summary> Drops a released request and applies the mode that is left </summary>
        internal void Remove(CursorRequest _request) {
            if (!requests.Remove(_request)) return;
            Apply();
        }

        /// <summary> Stops following map and device changes. Live requests are forgotten </summary>
        internal void Dispose() {
            if (disposed) return;
            disposed = true;
            maps.Changed -= mapChangedHandler;
            device.Changed -= deviceChangedHandler;
            for (int i = 0; i < requests.Count; i++) requests[i].Detach();
            requests.Clear();
        }
        #endregion

        // ==================== PRIVATE ====================
        #region Private Methods
        private MapCursorStyle MapMode() {
            InputActionMap _current = maps.Current;
            if (settings == null || _current == null) return MapCursorStyle.Free;
            IReadOnlyList<MapCursorMode> _modes = settings.CursorModes;
            for (int i = 0; i < _modes.Count; i++) {
                if (string.Equals(_modes[i].map, _current.name, StringComparison.Ordinal)) return _modes[i].mode;
            }
            return MapCursorStyle.Free;
        }

        private void OnMapChanged(InputActionMap _previous, InputActionMap _current) {
            Apply();
        }

        private void OnDeviceChanged(DeviceKind _previous, DeviceKind _current) {
            Apply();
        }
        #endregion
    }
}
