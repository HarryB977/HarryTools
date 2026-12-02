namespace HarryTools.GameFlow {
    public enum TransitionOutcome {
        Completed,
        Failed,
        /// <summary>The request was rejected and nothing changed. A warning explains why.</summary>
        Ignored,
        Cancelled
    }
}
