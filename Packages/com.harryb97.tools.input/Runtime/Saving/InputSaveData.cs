using System;
using System.Collections.Generic;
using UnityEngine.InputSystem;

namespace HarryTools.InputTool {
    /// <summary> One path override, identified by the ids of its action and binding so it survives edits to the action asset </summary>
    [Serializable]
    public struct SavedBinding {
        public string actionId;
        public string bindingId;
        public string path;
    }

    /// <summary> What the package persists: the path overrides of the action asset and the control settings. Processor overrides are not saved, they are applied again on every start </summary>
    [Serializable]
    public sealed class InputSaveData {
        // ==================== VARIABLES ===================
        #region Fields
        public List<SavedBinding> bindings = new List<SavedBinding>();
        public ControlSettingsData controls = ControlSettingsData.Default;
        public bool hasControls;
        #endregion

        // ==================== METHODS ====================
        #region Public Methods
        /// <summary> Collects the path overrides of every action in the asset, plus the control settings </summary>
        public static InputSaveData Capture(InputActionAsset _asset, ControlSettingsData _controls) {
            InputSaveData _data = new InputSaveData { controls = _controls, hasControls = true };
            if (_asset == null) return _data;

            foreach (InputAction _action in _asset) {
                string _actionId = _action.id.ToString();
                var _bindings = _action.bindings;
                for (int i = 0; i < _bindings.Count; i++) {
                    InputBinding _binding = _bindings[i];
                    if (_binding.overridePath == null || _binding.id == Guid.Empty) continue;
                    _data.bindings.Add(new SavedBinding { actionId = _actionId, bindingId = _binding.id.ToString(), path = _binding.overridePath });
                }
            }
            return _data;
        }

        /// <summary> Writes the saved path overrides into the asset. Returns how many entries were skipped because their action or binding no longer exists </summary>
        public int ApplyTo(InputActionAsset _asset) {
            if (_asset == null) return bindings.Count;

            int _ignored = 0;
            for (int i = 0; i < bindings.Count; i++) {
                SavedBinding _saved = bindings[i];
                InputAction _action = string.IsNullOrEmpty(_saved.actionId) ? null : _asset.FindAction(_saved.actionId);
                int _index = _action != null ? IndexOf(_action, _saved.bindingId) : -1;
                if (_index < 0) {
                    _ignored++;
                    continue;
                }
                BindingOverrides.SetPath(_action, _index, _saved.path);
            }
            return _ignored;
        }
        #endregion

        // ==================== PRIVATE ====================
        #region Private Methods
        private static int IndexOf(InputAction _action, string _bindingId) {
            if (!Guid.TryParse(_bindingId, out Guid _id)) return -1;
            var _bindings = _action.bindings;
            for (int i = 0; i < _bindings.Count; i++) {
                if (_bindings[i].id == _id) return i;
            }
            return -1;
        }
        #endregion
    }
}
