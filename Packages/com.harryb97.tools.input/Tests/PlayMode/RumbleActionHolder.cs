#if HARRYTOOLS_INPUT_LOGIC
using UnityEngine;

namespace HarryTools.InputTool.Tests {
    /// <summary> Asset that stores a rumble action, to check how old serialized data loads </summary>
    public class RumbleActionHolder : ScriptableObject {
        [SerializeField] private RumbleAction action = new RumbleAction();

        internal RumbleAction Action => action;
    }
}
#endif
