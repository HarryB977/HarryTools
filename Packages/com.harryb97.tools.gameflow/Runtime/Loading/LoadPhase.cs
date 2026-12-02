using System;
using System.Collections.Generic;
using System.Linq;

namespace HarryTools.GameFlow {
    /// <summary>
    /// A group of tasks that run in parallel. A <see cref="LoadOperation"/> runs its phases one after another.
    /// </summary>
    public sealed class LoadPhase {
        // ==================== VARIABLES ===================
        public string Name { get; }
        public IReadOnlyList<ILoadTask> Tasks { get; }

        // ==================== METHODS ====================
        public LoadPhase(string _name, params ILoadTask[] _tasks) : this(_name, (IEnumerable<ILoadTask>)_tasks) { }

        public LoadPhase(string _name, IEnumerable<ILoadTask> _tasks) {
            if (_tasks == null) {
                throw new ArgumentNullException(nameof(_tasks));
            }

            Name = _name;
            Tasks = _tasks.ToArray();
            for (int _i = 0; _i < Tasks.Count; _i++) {
                if (Tasks[_i] == null) {
                    throw new ArgumentException("A phase cannot contain null tasks.", nameof(_tasks));
                }
            }
        }
    }
}
