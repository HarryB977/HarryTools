namespace HarryTools.InputTool {
    /// <summary> Answer to a rebinding conflict </summary>
    public enum ConflictChoice {
        /// <summary> The conflicting bindings receive the previous path of the rebound binding </summary>
        Swap,
        /// <summary> Applies the new path and leaves the conflicting bindings as they are </summary>
        KeepBoth,
        /// <summary> Leaves every binding as it was before the rebinding started </summary>
        Cancel
    }
}
