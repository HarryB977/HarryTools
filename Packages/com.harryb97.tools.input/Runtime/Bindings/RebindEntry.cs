using UnityEngine.InputSystem;

namespace HarryTools.InputTool {
    /// <summary> One rebindable row: an action, or a single part of a composite binding </summary>
    public readonly struct RebindEntry {
        // ==================== VARIABLES ====================
        #region Variables
        public readonly InputAction Action;
        /// <summary> Composite part name, or null when the action is not a composite </summary>
        public readonly string Part;
        /// <summary> True when the action has a secondary keyboard/mouse slot </summary>
        public readonly bool HasSecondary;
        #endregion

        // ==================== CONSTRUCTOR ====================
        public RebindEntry(InputAction _action, string _part, bool _hasSecondary) {
            Action = _action;
            Part = _part;
            HasSecondary = _hasSecondary;
        }
    }
}
