namespace HarryTools.InputTool {
    /// <summary> Position of a binding within an action: the first and second keyboard/mouse bindings, and the first and second gamepad bindings </summary>
    public enum BindingSlot {
        KeyboardPrimary = 0,
        KeyboardSecondary = 1,
        GamepadPrimary = 2,
        GamepadSecondary = 3
    }

    /// <summary> Device family a rebind list is built for </summary>
    public enum SlotDevice {
        KeyboardMouse,
        Gamepad
    }
}
