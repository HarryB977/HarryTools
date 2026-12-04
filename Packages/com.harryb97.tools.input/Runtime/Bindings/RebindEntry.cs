using UnityEngine.InputSystem;

namespace HarryTools.InputTool {
    /// <summary> One rebindable row: an action, or a single part of a composite binding, for one device family </summary>
    public readonly struct RebindEntry {
        // ==================== VARIABLES ====================
        #region Variables
        public readonly InputAction Action;
        /// <summary> Composite part name, or null when the action is not a composite </summary>
        public readonly string Part;
        /// <summary> Device family the row belongs to </summary>
        public readonly SlotDevice Device;
        /// <summary> True when the action has a second binding for <see cref="Device"/> </summary>
        public readonly bool HasSecondary;

        /// <summary> First slot of the row's device </summary>
        public BindingSlot PrimarySlot => BindingSlots.Of(Device, false);
        /// <summary> Second slot of the row's device </summary>
        public BindingSlot SecondarySlot => BindingSlots.Of(Device, true);
        #endregion

        // ==================== CONSTRUCTOR ====================
        public RebindEntry(InputAction _action, string _part, SlotDevice _device, bool _hasSecondary) {
            Action = _action;
            Part = _part;
            Device = _device;
            HasSecondary = _hasSecondary;
        }
    }
}
