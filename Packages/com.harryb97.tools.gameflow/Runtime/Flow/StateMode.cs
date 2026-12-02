namespace HarryTools.GameFlow {
    /// <summary>How a <see cref="GameState"/> enters the stack.</summary>
    public enum StateMode {
        /// <summary>Replaces the whole stack.</summary>
        Replace,
        /// <summary>Enters on top of the current state, which is covered but stays in the stack.</summary>
        Stack
    }
}
