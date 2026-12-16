using System;

namespace HarryTools.GameFlow {
    /// <summary>
    /// Describes why a <see cref="LoadOperation"/> ended in <see cref="LoadStatus.Failed"/>.
    /// </summary>
    public sealed class LoadFailure {
        // ==================== VARIABLES ===================
        /// <summary>
        /// Id of the task that threw, or the method or scene it runs when it has no id. Null when no task was running.
        /// </summary>
        public string TaskName { get; }
        public int PhaseIndex { get; }
        public string PhaseName { get; }
        public Exception Exception { get; }

        // ==================== METHODS ====================
        public LoadFailure(string _taskName, int _phaseIndex, string _phaseName, Exception _exception) {
            TaskName = _taskName;
            PhaseIndex = _phaseIndex;
            PhaseName = _phaseName;
            Exception = _exception;
        }
    }
}
