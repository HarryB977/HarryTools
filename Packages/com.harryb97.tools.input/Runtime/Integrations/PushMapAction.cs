#if HARRYTOOLS_INPUT_LOGIC
using System;
using UnityEngine;

using HarryTools.Actions;
using HarryTools.Conditions;
using HarryTools.SerializeReferences;

namespace HarryTools.InputTool {
    /// <summary> Pushes a map over the current one, so Pop Map returns to it </summary>
    [Serializable, TypeMenu("Input/Push Map")]
    public sealed class PushMapAction : InstantAction {
        // ==================== VARIABLES ===================
        #region Private Variables
        [Tooltip("Name of the action map"), MapName, SerializeField] private string map;
        #endregion

        // ==================== CONSTRUCTORS ===================
        public PushMapAction() { }

        public PushMapAction(string _map) {
            map = _map;
        }

        // ==================== METHODS ====================
        protected override void Execute(LogicContext _context) => GameInput.Maps.Push(map);
    }
}
#endif
