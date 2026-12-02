namespace HarryTools.GameFlow {
    /// <summary>A transition of a <see cref="GameFlow"/>, with the operation that runs its loads.</summary>
    public sealed class Transition {
        // ==================== VARIABLES ===================
        public TransitionRequest Request { get; }

        /// <summary>Screen key of the plan. Null when the transition has no screen.</summary>
        public string ScreenKey { get; }

        /// <summary>Operation that runs the loads. Never started when the plan could not be built.</summary>
        public LoadOperation Operation { get; }

        // ==================== METHODS ====================
        internal Transition(TransitionRequest _request, string _screenKey, LoadOperation _operation) {
            Request = _request;
            ScreenKey = _screenKey;
            Operation = _operation;
        }
    }
}
