namespace HarryTools.GameFlow {
    /// <summary>What a transition loads before its state is entered, and how it behaves while loading.</summary>
    public sealed class LoadPlan : LoadSteps {
        // ==================== VARIABLES ===================
        /// <summary>The request this plan is built for: where it comes from, where it goes and its payload.</summary>
        public TransitionRequest Request { get; }

        /// <summary>Data passed with the request. The entered state receives the same value.</summary>
        public object Payload => Request.Payload;

        /// <summary>Hold when everything has loaded until <see cref="GameFlow.Continue"/> is called.</summary>
        public bool WaitForContinue { get; set; }

        /// <summary>Also run the tasks of the <see cref="ILoadTaskProvider"/> components found in the scenes loaded by the transition.</summary>
        public bool DetectSceneTasks { get; set; }

        /// <summary>
        /// Whether the flow raises its loading events for this transition. Null decides by itself: true when the plan
        /// has something to load.
        /// </summary>
        public bool? ShowLoading { get; set; }

        internal bool ResolvedShowLoading => ShowLoading ?? (DetectSceneTasks || Phases.Exists(_phase => _phase.IsDeferred || _phase.Tasks.Count > 0));

        // ==================== METHODS ====================
        internal LoadPlan(TransitionRequest _request) {
            Request = _request;
        }
    }
}
