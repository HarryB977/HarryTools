#if HARRYTOOLS_INPUT_LOGIC
using System;

using HarryTools.Actions;
using HarryTools.Conditions;
using HarryTools.SerializeReferences;

namespace HarryTools.InputTool {
    /// <summary> Returns to the map that was current before the last push </summary>
    [Serializable, TypeMenu("Input/Pop Map")]
    public sealed class PopMapAction : InstantAction {
        // ==================== METHODS ====================
        protected override void Execute(LogicContext _context) => GameInput.Maps.Pop();
    }
}
#endif
