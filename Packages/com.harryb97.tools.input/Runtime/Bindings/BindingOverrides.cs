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

        public static void SetProcessors(InputAction _action, int _index, string _processors) {
            InputBinding _binding = _action.bindings[_index];
            _binding.overrideProcessors = _processors;
            _action.ApplyBindingOverride(_index, _binding);
        }
        #endregion
    }
}
