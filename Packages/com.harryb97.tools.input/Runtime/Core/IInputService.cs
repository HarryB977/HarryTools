using UnityEngine.InputSystem;

namespace HarryTools.InputTool {
    /// <summary> The main input API as an interface, so it can be registered in a service scope and replaced in tests </summary>
    public interface IInputService {
        MapSwitcher Maps { get; }
        DeviceTracker Device { get; }
        BindingsApi Bindings { get; }
        ControlSettings Controls { get; }
        InputIcons Icons { get; }
        CursorController Cursor { get; }

        /// <summary> The action named "Map/Action" in the active asset, or null </summary>
        InputAction Find(string _mapSlashAction);
    }
}
