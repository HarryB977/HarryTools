#if HARRYTOOLS_INPUT_LOGIC
using System;

using HarryTools.Actions;
using HarryTools.Conditions;
using HarryTools.SerializeReferences;

namespace HarryTools.InputTool {
    /// <summary> Pauses the gamepad vibration, keeping the time it had left </summary>
    [Serializable, TypeMenu("Input/Pause Rumble")]
    public sealed class PauseRumbleAction : InstantAction {
        // ==================== METHODS ====================
        protected override void Execute(LogicContext _context) => GameInput.Controls.PauseRumble();
    }
}
#endif
