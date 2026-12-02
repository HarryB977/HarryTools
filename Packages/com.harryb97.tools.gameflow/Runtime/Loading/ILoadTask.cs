using System.Threading;
using Cysharp.Threading.Tasks;

namespace HarryTools.GameFlow {
    /// <summary>
    /// A unit of work executed by a <see cref="LoadOperation"/>.
    /// </summary>
    public interface ILoadTask {
        // ==================== VARIABLES ===================
        /// <summary>Identifier, unique inside one operation.</summary>
        string Id { get; }

        /// <summary>Name of the system this task belongs to, used for per-system progress.</summary>
        string System { get; }

        /// <summary>Relative weight in the progress calculation. Never negative.</summary>
        float Weight { get; }

        // ==================== METHODS ====================
        UniTask Run(ILoadContext _context, CancellationToken _token);
    }
}
