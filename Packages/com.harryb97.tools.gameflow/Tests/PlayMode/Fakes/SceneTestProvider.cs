using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace HarryTools.GameFlow.Tests {
    /// <summary>Component saved in the temporary test scene. Provides one task that finishes immediately.</summary>
    public sealed class SceneTestProvider : MonoBehaviour, ILoadTaskProvider {
        // ==================== VARIABLES ===================
        public const string TaskId = "scene-provided";

        // ==================== METHODS ====================
        public IEnumerable<ILoadTask> GetLoadTasks() {
            return new ILoadTask[] { LoadTask.Create(TaskId, "Scene", (_context, _token) => UniTask.CompletedTask) };
        }
    }
}
