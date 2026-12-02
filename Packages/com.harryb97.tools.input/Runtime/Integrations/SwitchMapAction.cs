#if HARRYTOOLS_INPUT_LOGIC
using System;
using UnityEngine;

using HarryTools.Actions;
using HarryTools.Conditions;
using HarryTools.SerializeReferences;

namespace HarryTools.InputTool {
    /// <summary> Switches to a map, clearing the pushed maps </summary>
    [Serializable, TypeMenu("Input/Switch Map")]
    public sealed class SwitchMapAction : InstantAction {
        // ==================== VARIABLES ===================
        #region Private Variables
        [Tooltip("Name of the action map"), MapName, SerializeField] private string map;
        #endregion

        // ==================== CONSTRUCTORS ===================
        public SwitchMapAction() { }

        public SwitchMapAction(string _map) {
            map = _map;
        }

        // ==================== METHODS ====================
        protected override void Execute(LogicContext _context) => GameInput.Maps.SwitchTo(map);
    }
}
#endif
