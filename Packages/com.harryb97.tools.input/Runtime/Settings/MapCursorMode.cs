using System;

namespace HarryTools.InputTool {
    /// <summary> How the mouse cursor behaves while a map is active </summary>
    public enum CursorMode {
        Free,
        Confined,
        LockedHidden
    }

    /// <summary> Cursor mode applied while the named action map is current </summary>
    [Serializable]
    public struct MapCursorMode {
        public string map;
        public CursorMode mode;
    }
}
