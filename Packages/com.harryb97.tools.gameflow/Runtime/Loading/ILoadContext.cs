using System;
using System.Threading;

namespace HarryTools.GameFlow {
    /// <summary>
    /// What a load task receives: it publishes its progress (<see cref="IProgress{T}.Report"/>, from 0 to 1) and its text
    /// key, and gives the cancellation token. Values are clamped to [0,1], NaN is ignored and the progress never
    /// decreases. Every member can be used from any thread.
    /// </summary>
    public interface ILoadContext : IProgress<float> {
        // ==================== VARIABLES ===================
        /// <summary>Cancelled when the loading stops. The task should stop with it.</summary>
        CancellationToken Token { get; }

        // ==================== METHODS ====================
        /// <summary>Sets the text key describing what the task is doing.</summary>
        void SetTextKey(string _key);
    }
}
