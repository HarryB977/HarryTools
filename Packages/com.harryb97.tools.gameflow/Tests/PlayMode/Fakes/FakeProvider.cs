using System;
using System.Collections.Generic;
using UnityEngine;

namespace HarryTools.GameFlow.Tests {
    /// <summary>Component that provides the tasks it is given, or throws when asked.</summary>
    public sealed class FakeProvider : MonoBehaviour, ILoadTaskProvider {
        // ==================== VARIABLES ===================
        public List<ILoadTask> Tasks = new List<ILoadTask>();
        public Exception Throw;
        public bool ReturnNull;
        public int CallCount { get; private set; }

        // ==================== METHODS ====================
        public IEnumerable<ILoadTask> GetLoadTasks() {
            CallCount++;
            if (Throw != null) {
                throw Throw;
            }
            return ReturnNull ? null : Tasks;
        }
    }
}
