using UnityEngine.InputSystem;

namespace HarryTools.InputTool {
    /// <summary> Writes one override field of a binding without touching the others </summary>
    internal static class BindingOverrides {
        // ==================== METHODS ====================
        #region Public Methods
        public static void SetPath(InputAction _action, int _index, string _path) {
            InputBinding _binding = _action.bindings[_index];
            _binding.overridePath = _path;
            _action.ApplyBindingOverride(_index, _binding);
        }

        /// <summary> Removes every path override of the asset, keeping the processor and interaction overrides. Returns how many were removed </summary>
        public static int ClearPaths(InputActionAsset _asset) {
            if (_asset == null) return 0;
            int _cleared = 0;
            foreach (InputAction _action in _asset) {
                var _bindings = _action.bindings;
                for (int i = 0; i < _bindings.Count; i++) {
                    if (_bindings[i].overridePath == null) continue;
                    SetPath(_action, i, null);
                    _cleared++;
                }
            }
            return _cleared;
        }

        public static void SetProcessors(InputAction _action, int _index, string _processors) {
            InputBinding _binding = _action.bindings[_index];
            _binding.overrideProcessors = _processors;
            _action.ApplyBindingOverride(_index, _binding);
        }
        #endregion
    }
}
