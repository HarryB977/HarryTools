using UnityEngine;

namespace HarryTools.InputTool {
    /// <summary> Shows a string field as a dropdown of the action maps of the GameInputSettings asset when one is available </summary>
    public sealed class MapNameAttribute : PropertyAttribute {
        /// <summary> Text of an extra entry that leaves the field empty. Null when the field always needs a map </summary>
        public string EmptyLabel { get; }

        public MapNameAttribute() { }

        public MapNameAttribute(string _emptyLabel) {
            EmptyLabel = _emptyLabel;
        }
    }
}
