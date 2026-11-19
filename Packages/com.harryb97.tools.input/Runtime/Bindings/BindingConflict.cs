using UnityEngine.InputSystem;

namespace HarryTools.InputTool {
    /// <summary> A binding of the same map whose effective path matches the control chosen in a rebinding </summary>
    public readonly struct BindingConflict {
        // ==================== VARIABLES ====================
        #region Variables
        public readonly InputAction Action;
        public readonly BindingSlot Slot;
        /// <summary> Composite part name, or null when the binding is not part of a composite </summary>
        public readonly string Part;
        /// <summary> Index of the binding inside the action's bindings </summary>
        public readonly int BindingIndex;
        #endregion

        // ==================== CONSTRUCTOR ====================
        public BindingConflict(InputAction _action, BindingSlot _slot, string _part, int _bindingIndex) {
            Action = _action;
            Slot = _slot;
            Part = _part;
            BindingIndex = _bindingIndex;
        }
    }
}
