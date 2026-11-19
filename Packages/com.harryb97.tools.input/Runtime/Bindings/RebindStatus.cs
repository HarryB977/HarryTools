namespace HarryTools.InputTool {
    /// <summary> Stage of an interactive rebinding </summary>
    public enum RebindStatus {
        /// <summary> Waiting for the player to actuate a control </summary>
        Listening,
        /// <summary> The chosen control is already used in the same map and waits for <see cref="RebindOperation.Resolve"/> </summary>
        Conflict,
        Completed,
        Canceled
    }
}
