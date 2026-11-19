namespace HarryTools.InputTool {
    /// <summary> Position of a binding within an action: the first and second keyboard/mouse bindings, or the shared gamepad binding </summary>
    public enum BindingSlot {
        Primary,
        Secondary,
        Gamepad
    }

    /// <summary> Device family a rebind list is built for </summary>
    public enum SlotDevice {
        KeyboardMouse,
        Gamepad
    }
}
