namespace HarryTools.GameFlow {
    /// <summary>
    /// Channel a load task uses to publish its progress and text key. Both members can be called from any thread.
    /// </summary>
    public interface ILoadContext {
        // ==================== METHODS ====================
        /// <summary>Reports the progress of the task. Values are clamped to [0,1], NaN is ignored and the value never decreases.</summary>
        void Report(float _progress);

        /// <summary>Sets the text key describing what the task is doing.</summary>
        void SetTextKey(string _key);
    }
}
