using System.Collections.Generic;

namespace HarryTools.GameFlow {
    /// <summary>The loads and screen a transition runs, built from its <see cref="TransitionRequest"/>.</summary>
    public sealed class TransitionPlan {
        // ==================== VARIABLES ===================
        /// <summary>Key of the screen shown during the transition. Null for no screen.</summary>
        public string ScreenKey;

        /// <summary>Declared phases, run in order.</summary>
        public List<LoadPhase> Phases = new List<LoadPhase>();

        /// <summary>Hold after the last phase until <see cref="GameFlow.Continue"/> is called.</summary>
        public bool WaitForContinue;

        /// <summary>Add a detection phase for tasks provided by the scenes loaded during the transition.</summary>
        public bool DetectSceneTasks;
    }
}
