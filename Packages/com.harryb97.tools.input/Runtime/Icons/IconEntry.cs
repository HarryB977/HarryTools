using System;
using UnityEngine;

namespace HarryTools.InputTool {
    /// <summary> One row of an <see cref="IconSet"/>: a control path with its sprite and an optional display name </summary>
    [Serializable]
    public struct IconEntry {
        [Tooltip("Control path, such as <Keyboard>/space")]
        public string controlPath;

        [Tooltip("Icon shown for the control")]
        public Sprite sprite;

        [Tooltip("Name shown for the control instead of the one the Input System provides. Empty keeps the default")]
        public string displayName;
    }
}
