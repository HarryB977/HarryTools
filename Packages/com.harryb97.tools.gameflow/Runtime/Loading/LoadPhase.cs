using System;
using System.Collections.Generic;
using System.Linq;

namespace HarryTools.GameFlow {
    /// <summary>
    /// A group of tasks that run in parallel. A <see cref="LoadOperation"/> runs its phases one after another.
    /// A deferred phase decides its tasks when the operation reaches it.
    /// </summary>
    public sealed class LoadPhase {
        // ==================== VARIABLES ===================
        /// <summary>Optional label, shown in events and failures.</summary>
        public string Name { get; }

        /// <summary>Tasks of a fixed phase. Always empty for a deferred phase: the operation owns the tasks it resolves.</summary>
        public IReadOnlyList<ILoadTask> Tasks { get; }

        /// <summary>True when the tasks are produced by a resolver at the moment the phase starts.</summary>
        public bool IsDeferred => Resolver != null;

        /// <summary>Progress weight a deferred phase takes up before and after it resolves. Zero for a fixed phase.</summary>
        public float ReservedWeight { get; }

        internal Func<IEnumerable<ILoadTask>> Resolver { get; }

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

        private LoadPhase(string _name, Func<IEnumerable<ILoadTask>> _resolve, float _reservedWeight) {
            Name = _name;
            Tasks = Array.Empty<ILoadTask>();
            Resolver = _resolve;
            ReservedWeight = _reservedWeight;
        }

        internal LoadPhase WithName(string _name) {
            return IsDeferred ? new LoadPhase(_name, Resolver, ReservedWeight) : new LoadPhase(_name, Tasks);
        }

        /// <summary>
        /// Creates a phase whose tasks are produced by <paramref name="_resolve"/> when the operation starts that phase.
        /// Until then the phase weighs <paramref name="_reservedWeight"/> in the overall progress, and the tasks it
        /// resolves share that slice according to their own weights.
        /// </summary>
        public static LoadPhase Deferred(string _name, Func<IEnumerable<ILoadTask>> _resolve, float _reservedWeight = 1f) {
            if (_resolve == null) {
                throw new ArgumentNullException(nameof(_resolve));
            }
            if (_reservedWeight < 0f || float.IsNaN(_reservedWeight) || float.IsInfinity(_reservedWeight)) {
                throw new ArgumentOutOfRangeException(nameof(_reservedWeight), "Reserved weight must be a finite, non-negative number.");
            }
            return new LoadPhase(_name, _resolve, _reservedWeight);
        }
    }
}
