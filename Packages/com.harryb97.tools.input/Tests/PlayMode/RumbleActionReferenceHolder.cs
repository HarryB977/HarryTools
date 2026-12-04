#if HARRYTOOLS_INPUT_LOGIC
using UnityEngine;

using HarryTools.Actions;

namespace HarryTools.InputTool.Tests {
    /// <summary> Asset that stores a rumble action through a managed reference, as action lists do </summary>
    public class RumbleActionReferenceHolder : ScriptableObject {
        [SerializeReference] private IAction action = new RumbleAction();

        internal IAction Action => action;
    }
}
#endif
