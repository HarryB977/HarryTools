using UnityEngine.InputSystem;

namespace HarryTools.InputTool {
    /// <summary> <see cref="IInputService"/> that forwards every member to <see cref="GameInput"/> </summary>
    public sealed class InputService : IInputService {
        // ==================== PROPERTIES ====================
        public MapSwitcher Maps => GameInput.Maps;
        public DeviceTracker Device => GameInput.Device;
        public BindingsApi Bindings => GameInput.Bindings;
        public ControlSettings Controls => GameInput.Controls;
        public InputIcons Icons => GameInput.Icons;
        public CursorController Cursor => GameInput.Cursor;

        // ==================== METHODS ====================
        public InputAction Find(string _mapSlashAction) => GameInput.Find(_mapSlashAction);
    }
}
