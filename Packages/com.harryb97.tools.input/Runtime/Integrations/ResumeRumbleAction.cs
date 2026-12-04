#if HARRYTOOLS_INPUT_LOGIC
using System;

using HarryTools.Actions;
using HarryTools.Conditions;
using HarryTools.SerializeReferences;

namespace HarryTools.InputTool {
    /// <summary> Resumes the gamepad vibration paused by Pause Rumble </summary>
    [Serializable, TypeMenu("Input/Resume Rumble")]
    public sealed class ResumeRumbleAction : InstantAction {
        // ==================== METHODS ====================
        protected override void Execute(LogicContext _context) => GameInput.Controls.ResumeRumble();
    }
}
#endif
