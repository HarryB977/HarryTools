using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using Logger = HarryTools.LoggerTool.Logger;

namespace HarryTools.InputTool {
    /// <summary> Switches the active action map. Maps listed as always active stay enabled, and the UI input module follows its own map </summary>
    public sealed class MapSwitcher {
        // ==================== VARIABLES ===================
        #region Public Variables
        /// <summary> The map that was requested last, or null when there is no action asset </summary>
        public InputActionMap Current => current;

        /// <summary> Number of maps waiting on the stack </summary>
        public int Depth => stack.Count;

        /// <summary> Switchers created and not disposed yet. For tests </summary>
        internal static int LiveCount { get; private set; }

        /// <summary> Raised after the current map changes, with the previous and the new map </summary>
        public event Action<InputActionMap, InputActionMap> Changed;
        #endregion

        #region Private Variables
        private const string LogCategory = "Input";

        private readonly string initialMap;
        private readonly List<string> alwaysActive = new List<string>();
        private readonly List<Guid> stack = new List<Guid>();
        private bool disposed;
        private InputActionAsset asset;
        private InputActionMap current;
        #endregion

        // ==================== INTERNAL ====================
        #region Internal
        internal MapSwitcher(GameInputSettings _settings, InputActionAsset _asset) {
            asset = _asset;
            if (_settings != null) {
                initialMap = _settings.InitialMap;
                for (int i = 0; i < _settings.AlwaysActiveMaps.Count; i++) alwaysActive.Add(_settings.AlwaysActiveMaps[i]);
            }
            SceneManager.sceneLoaded += OnSceneLoaded;
            LiveCount++;
        }

        /// <summary> Enables the initial map, or the first map of the asset </summary>
        internal void ApplyInitial() {
            if (asset == null || asset.actionMaps.Count == 0) return;

            InputActionMap _map = string.IsNullOrEmpty(initialMap) ? null : asset.FindActionMap(initialMap);
            if (_map == null) {
                if (!string.IsNullOrEmpty(initialMap)) Logger.LogWarning(LogCategory, $"The initial map '{initialMap}' does not exist in the action asset. Using the first map.");
                _map = asset.actionMaps[0];
            }
            Apply(_map);
        }

        /// <summary> Moves to another action asset. The current map and the stack are mapped to their equivalents (same id, else same name) and Changed is raised </summary>
        internal void Rebase(InputActionAsset _asset) {
            InputActionAsset _old = asset;
            InputActionMap _previous = current;
            asset = _asset;

            for (int i = stack.Count - 1; i >= 0; i--) {
                InputActionMap _oldMap = FindById(_old, stack[i]);
                InputActionMap _equivalent = Equivalent(stack[i], _oldMap != null ? _oldMap.name : null);
                if (_equivalent == null) stack.RemoveAt(i);
                else stack[i] = _equivalent.id;
            }

            InputActionMap _target = _previous != null ? Equivalent(_previous.id, _previous.name) : null;
            if (_target != null) Apply(_target);
            else ApplyInitial();
        }

        internal void Dispose() {
            if (disposed) return;
            disposed = true;
            LiveCount--;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            if (asset != null) asset.Disable();
        }
        #endregion

        // ==================== METHODS ====================
        #region Public Methods
        /// <summary> Enables the map and the always active maps, disables the rest and empties the stack </summary>
        public void SwitchTo(string _map) {
            if (asset == null) return;
            InputActionMap _target = Find(_map);
            if (_target == null) return;
            stack.Clear();
            Apply(_target);
        }

        public void SwitchTo(InputActionMap _map) {
            SwitchTo(_map != null ? _map.name : null);
        }

        /// <summary> Remembers the current map on the stack and switches to the given one </summary>
        public void Push(string _map) {
            if (asset == null) return;
            InputActionMap _target = Find(_map);
            if (_target == null) return;
            if (current != null) stack.Add(current.id);
            Apply(_target);
        }

        public void Push(InputActionMap _map) {
            Push(_map != null ? _map.name : null);
        }

        /// <summary> Goes back to the map below on the stack. With an empty stack, warns and does nothing </summary>
        public void Pop() {
            if (asset == null) return;
            if (stack.Count == 0) {
                Logger.LogWarning(LogCategory, "Pop was called with an empty map stack. The current map is unchanged.");
                return;
            }

            Guid _id = stack[stack.Count - 1];
            stack.RemoveAt(stack.Count - 1);
            InputActionMap _target = FindById(asset, _id);
            if (_target == null) {
                Logger.LogWarning(LogCategory, "A map on the stack no longer exists. The current map is unchanged.");
                return;
            }
            Apply(_target);
        }
        #endregion

        // ==================== PRIVATE ====================
        #region Private Methods
        private static InputActionMap FindById(InputActionAsset _asset, Guid _id) {
            if (_asset == null) return null;
            IReadOnlyList<InputActionMap> _maps = _asset.actionMaps;
            for (int i = 0; i < _maps.Count; i++) {
                if (_maps[i].id == _id) return _maps[i];
            }
            return null;
        }

        private InputActionMap Equivalent(Guid _id, string _name) {
            InputActionMap _map = FindById(asset, _id);
            if (_map == null && !string.IsNullOrEmpty(_name)) _map = asset.FindActionMap(_name);
            return _map;
        }

        private InputActionMap Find(string _name) {
            InputActionMap _map = string.IsNullOrEmpty(_name) ? null : asset.FindActionMap(_name);
            if (_map == null) Logger.LogWarning(LogCategory, $"The action map '{_name}' does not exist in the action asset.");
            return _map;
        }

        private void Apply(InputActionMap _target) {
            InputActionMap _previous = current;
            EnableOnly(_target);
            current = _target;
            UpdateUiModule();
            if (_previous != _target) Changed?.Invoke(_previous, _target);
        }

        private void EnableOnly(InputActionMap _target) {
            IReadOnlyList<InputActionMap> _maps = asset.actionMaps;
            for (int i = 0; i < _maps.Count; i++) {
                InputActionMap _map = _maps[i];
                if (_map == _target || alwaysActive.Contains(_map.name)) _map.Enable();
                else _map.Disable();
            }
        }

        private void OnSceneLoaded(Scene _scene, LoadSceneMode _mode) {
            UpdateUiModule();
        }

        /// <summary> When the active asset has the map of the module's pointer action, points the module at the asset and enables it only while that map is enabled. Otherwise leaves the module alone </summary>
        private void UpdateUiModule() {
            if (asset == null) return;
            EventSystem _eventSystem = EventSystem.current;
            if (_eventSystem == null) return;
            InputSystemUIInputModule _module = _eventSystem.GetComponent<InputSystemUIInputModule>();
            if (_module == null || _module.point == null || _module.point.action == null) return;

            InputAction _point = _module.point.action;
            if (_point.actionMap == null) return;
            // A module whose actions come from a map the asset does not have keeps its own actions and stays enabled. Taking it over would resolve every action by name and lose them
            InputActionMap _map = asset.FindActionMap(_point.actionMap.name);
            if (_map == null) return;

            if (_module.actionsAsset != asset) _module.actionsAsset = asset;
            bool _on = _map.enabled;
            if (_module.enabled != _on) _module.enabled = _on;
        }
        #endregion
    }
}
