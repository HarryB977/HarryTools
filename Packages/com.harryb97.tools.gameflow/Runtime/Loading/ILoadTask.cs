using System.Threading;
using Cysharp.Threading.Tasks;

namespace HarryTools.GameFlow {
    /// <summary>
    /// A unit of work executed by a <see cref="LoadOperation"/>.
    /// </summary>
    public interface ILoadTask {
        // ==================== VARIABLES ===================
        /// <summary>Optional identifier, used to ask for the progress of this task. Unique inside one operation when set.</summary>
        string Id { get; }

        /// <summary>Optional name of the system this task belongs to, used for per-system progress. Named SystemId so implementers can still use the System namespace.</summary>
        string SystemId { get; }

        /// <summary>Relative weight in the progress calculation. Never negative.</summary>
        float Weight { get; }

        // ==================== METHODS ====================
        /// <summary>
        /// Executes the task. Progress and text keys are published through <paramref name="_context"/>, which can be used
        /// from any thread. The task should stop and throw <see cref="System.OperationCanceledException"/> when
        /// <paramref name="_token"/> is cancelled.
        /// </summary>
        UniTask Run(ILoadContext _context, CancellationToken _token);
    }
}
