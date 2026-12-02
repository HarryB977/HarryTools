using System;

namespace HarryTools.GameFlow {
    /// <summary>
    /// Describes why a <see cref="LoadOperation"/> ended in <see cref="LoadStatus.Failed"/>.
    /// </summary>
    public sealed class LoadFailure {
        // ==================== VARIABLES ===================
        /// <summary>Id of the task that threw. Null when the resolution of a deferred phase failed.</summary>
        public string TaskId { get; }
        public int PhaseIndex { get; }
        public string PhaseName { get; }
        public Exception Exception { get; }

        // ==================== METHODS ====================
        public LoadFailure(string _taskId, int _phaseIndex, string _phaseName, Exception _exception) {
            TaskId = _taskId;
            PhaseIndex = _phaseIndex;
            PhaseName = _phaseName;
            Exception = _exception;
        }
    }
}
