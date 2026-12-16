using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using HarryTools.LoggerTool;

namespace HarryTools.GameFlow {
    /// <summary>
    /// Runs a list of phases in order. The tasks of one phase run in parallel. Progress, per-system progress and
    /// text keys can be read at any time; events are always raised on the main thread.
    /// </summary>
    public sealed class LoadOperation {
        // ==================== VARIABLES ===================
        #region Events
        public event Action Started;
        public event Action<int, string> PhaseStarted;
        public event Action<int, string> PhaseCompleted;
        /// <summary>Raised as (taskId, key) whenever a task sets its text key. The id is null for a task without one.</summary>
        public event Action<string, string> TextKeyChanged;
        public event Action WaitingForContinue;
        public event Action Completed;
        /// <summary>Raised each time the operation ends in <see cref="LoadStatus.Failed"/>.</summary>
        public event Action<LoadFailure> Failed;
        #endregion

        #region Public Variables
        public LoadStatus Status => (LoadStatus)Volatile.Read(ref m_status);
        public int PhaseIndex => Volatile.Read(ref m_phaseIndex);
        public string PhaseName => Volatile.Read(ref m_phaseName);

        /// <summary>Why the operation failed. Null unless <see cref="Status"/> is <see cref="LoadStatus.Failed"/>.</summary>
        public LoadFailure Failure => Volatile.Read(ref m_failure);

        /// <summary>Weighted overall progress in [0,1]. Never decreases.</summary>
        public float Progress {
            get {
                lock (m_lock) {
                    if (Status == LoadStatus.Completed || m_phasesDone) {
                        return 1f;
                    }

                    float _value = ComputeProgress();
                    if (_value > m_maxProgress) {
                        m_maxProgress = _value;
                    }
                    return m_maxProgress;
                }
            }
        }

        /// <summary>Text key most recently set by any task, or null.</summary>
        public string CurrentTextKey {
            get { lock (m_lock) { return m_currentTextKey; } }
        }
        #endregion

        #region Private Variables
        private readonly List<LoadPhase> m_phases;
        private readonly List<PhaseState> m_states = new List<PhaseState>();
        private readonly List<TaskRecord> m_records = new List<TaskRecord>();
        private readonly Dictionary<string, TaskRecord> m_recordsById = new Dictionary<string, TaskRecord>();
        private readonly LoadOptions m_options;
        private readonly object m_lock = new object();

        private int m_status;
        private int m_phaseIndex = -1;
        private int m_failedPhase;
        private LoadFailure m_failure;
        private string m_phaseName;
        private int m_started;
        private bool m_phasesDone;
        private float m_maxProgress;
        private string m_currentTextKey;
        private int m_generation;
        private UniTaskCompletionSource m_continue;
        #endregion

        // ==================== METHODS ====================
        #region Construction
        public LoadOperation(IEnumerable<LoadPhase> _phases, LoadOptions _options = default) {
            if (_phases == null) {
                throw new ArgumentNullException(nameof(_phases));
            }

            m_options = _options;
            m_phases = new List<LoadPhase>(_phases);
            foreach (LoadPhase _phase in m_phases) {
                if (_phase == null) {
                    throw new ArgumentException("An operation cannot contain null phases.", nameof(_phases));
                }

                PhaseState _state = new PhaseState(_phase);
                m_states.Add(_state);
                if (!_phase.IsDeferred) {
                    RegisterTasks(_state, _phase.Tasks);
                }
            }
        }

        public LoadOperation(LoadSteps _steps, LoadOptions _options = default) : this(_steps?.Phases, _options) { }

        private static void ValidateTask(ILoadTask _task) {
            if (_task == null) {
                throw new ArgumentException("A phase cannot contain null tasks.");
            }
            if (_task.Weight < 0f || float.IsNaN(_task.Weight) || float.IsInfinity(_task.Weight)) {
                throw new ArgumentException($"Load task '{NameOf(_task)}' has an invalid weight ({_task.Weight}); it must be finite and non-negative.");
            }
        }

        // Validates every task before registering any of them, so a bad set leaves nothing registered.
        private void RegisterTasks(PhaseState _state, IEnumerable<ILoadTask> _tasks) {
            List<ILoadTask> _valid = new List<ILoadTask>();
            HashSet<string> _ids = new HashSet<string>();
            foreach (ILoadTask _task in _tasks) {
                ValidateTask(_task);
                if (!string.IsNullOrEmpty(_task.Id) && !_ids.Add(_task.Id)) {
                    throw new ArgumentException($"Duplicate load task id '{_task.Id}'.");
                }
                _valid.Add(_task);
            }

            lock (m_lock) {
                foreach (ILoadTask _task in _valid) {
                    if (!string.IsNullOrEmpty(_task.Id) && m_recordsById.ContainsKey(_task.Id)) {
                        throw new ArgumentException($"Duplicate load task id '{_task.Id}'.");
                    }
                }

                foreach (ILoadTask _task in _valid) {
                    TaskRecord _record = new TaskRecord(_task);
                    m_records.Add(_record);
                    if (!string.IsNullOrEmpty(_task.Id)) {
                        m_recordsById.Add(_task.Id, _record);
                    }
                    _state.Records.Add(_record);
                }
            }
        }

        private static string NameOf(ILoadTask _task) {
            if (!string.IsNullOrEmpty(_task.Id)) {
                return _task.Id;
            }
            return _task is LoadTask ? _task.ToString() : _task.GetType().Name;
        }
        #endregion

        #region Queries
        /// <summary>Weighted progress of the tasks that belong to a system. Returns 0 when the system has no tasks.</summary>
        public float GetSystemProgress(string _system) {
            float _totalWeight = 0f;
            float _weighted = 0f;
            float _sum = 0f;
            int _count = 0;

            foreach (TaskRecord _record in SnapshotRecords()) {
                if (_record.Task.SystemId != _system) {
                    continue;
                }

                float _progress = _record.Progress;
                _totalWeight += _record.Task.Weight;
                _weighted += _record.Task.Weight * _progress;
                _sum += _progress;
                _count++;
            }

            if (_count == 0) {
                return 0f;
            }
            return _totalWeight > 0f ? _weighted / _totalWeight : _sum / _count;
        }

        public bool TryGetTaskProgress(string _taskId, out float _progress) {
            TaskRecord _record = FindRecord(_taskId);
            if (_record != null) {
                _progress = _record.Progress;
                return true;
            }

            _progress = 0f;
            return false;
        }

        /// <summary>Text key last set by the task, or null when there is none.</summary>
        public string GetTaskTextKey(string _taskId) {
            return FindRecord(_taskId)?.TextKey;
        }

        private TaskRecord[] SnapshotRecords() {
            lock (m_lock) {
                return m_records.ToArray();
            }
        }

        private TaskRecord FindRecord(string _taskId) {
            if (_taskId == null) {
                return null;
            }
            lock (m_lock) {
                return m_recordsById.TryGetValue(_taskId, out TaskRecord _record) ? _record : null;
            }
        }

        // Called with m_lock held.
        private float ComputeProgress() {
            float _totalWeight = 0f;
            float _weighted = 0f;
            foreach (PhaseState _state in m_states) {
                float _weight = _state.GetWeight();
                _totalWeight += _weight;
                _weighted += _weight * _state.GetProgress();
            }

            if (_totalWeight <= 0f) {
                return 0f;
            }
            return Math.Min(_weighted / _totalWeight, 1f);
        }
        #endregion

        #region Running
        /// <summary>
        /// Runs the operation. It can only be run once. Task failures do not throw: the returned status is
        /// <see cref="LoadStatus.Failed"/> and <see cref="Failure"/> describes the cause.
        /// </summary>
        public UniTask<LoadStatus> RunAsync(CancellationToken _token = default) {
            if (Interlocked.Exchange(ref m_started, 1) != 0) {
                throw new InvalidOperationException("A LoadOperation can only be run once.");
            }
            SetStatus(LoadStatus.Running);
            Interlocked.Increment(ref m_generation);
            return RunInternal(_token, 0, false);
        }

        /// <summary>
        /// Resumes a failed operation from the failed phase: tasks that did not finish run again (or the resolution of a
        /// deferred phase), then the remaining phases follow. <see cref="PhaseStarted"/> is raised again for the phase that
        /// is retried. Only valid while <see cref="Status"/> is <see cref="LoadStatus.Failed"/>.
        /// </summary>
        public UniTask<LoadStatus> RetryAsync(CancellationToken _token = default) {
            if (Interlocked.CompareExchange(ref m_status, (int)LoadStatus.Running, (int)LoadStatus.Failed) != (int)LoadStatus.Failed) {
                throw new InvalidOperationException("Only a failed LoadOperation can be retried.");
            }

            Volatile.Write(ref m_failure, null);
            Interlocked.Increment(ref m_generation);
            return RunInternal(_token, Volatile.Read(ref m_failedPhase), true);
        }

        /// <summary>Releases an operation that is waiting for confirmation. Does nothing in any other status.</summary>
        public void Continue() {
            if (Status == LoadStatus.WaitingForContinue) {
                m_continue?.TrySetResult();
            }
        }

        private async UniTask<LoadStatus> RunInternal(CancellationToken _token, int _firstPhase, bool _isRetry) {
            // Events are raised on the main thread whatever thread called RunAsync or RetryAsync.
            await UniTask.SwitchToMainThread();
            if (!_isRetry) {
                Raise(Started, nameof(Started));
            }

            try {
                for (int _i = _firstPhase; _i < m_phases.Count; _i++) {
                    LoadPhase _phase = m_phases[_i];
                    PhaseState _state = m_states[_i];
                    Volatile.Write(ref m_phaseIndex, _i);
                    Volatile.Write(ref m_phaseName, _phase.Name);

                    if (_phase.IsDeferred && !_state.IsResolved(m_lock)) {
                        if (!TryResolve(_state, _token, out Exception _resolveError)) {
                            return Fail(new LoadFailure(null, _i, _phase.Name, _resolveError));
                        }
                    }
                    Raise(PhaseStarted, nameof(PhaseStarted), _i, _phase.Name);

                    LoadFailure _failure = await RunPhase(_i, _state, _token);
                    await UniTask.SwitchToMainThread();
                    _token.ThrowIfCancellationRequested();

                    if (_failure != null) {
                        return Fail(_failure);
                    }
                    Raise(PhaseCompleted, nameof(PhaseCompleted), _i, _phase.Name);
                }

                lock (m_lock) {
                    m_phasesDone = true;
                }

                if (m_options.WaitForContinue) {
                    m_continue = new UniTaskCompletionSource();
                    SetStatus(LoadStatus.WaitingForContinue);
                    Raise(WaitingForContinue, nameof(WaitingForContinue));
                    await m_continue.Task.AttachExternalCancellation(_token);
                    await UniTask.SwitchToMainThread();
                }

                _token.ThrowIfCancellationRequested();
                SetStatus(LoadStatus.Completed);
                Raise(Completed, nameof(Completed));
                return LoadStatus.Completed;
            }
            catch (Exception _exception) when (_exception is OperationCanceledException || _token.IsCancellationRequested) {
                SetStatus(LoadStatus.Cancelled);
                return LoadStatus.Cancelled;
            }
            catch (Exception _exception) {
                return Fail(new LoadFailure(null, PhaseIndex, PhaseName, _exception));
            }
        }

        private LoadStatus Fail(LoadFailure _failure) {
            string _where = _failure.TaskName ?? _failure.PhaseName ?? $"phase {_failure.PhaseIndex}";
            Logger.LogError("GameFlow", $"Loading failed in {_where}: {_failure.Exception}");
            Volatile.Write(ref m_failedPhase, _failure.PhaseIndex);
            Volatile.Write(ref m_failure, _failure);
            SetStatus(LoadStatus.Failed);
            Raise(Failed, nameof(Failed), _failure);
            return LoadStatus.Failed;
        }

        // Resolves and registers the tasks of a deferred phase as one step: nothing stays registered when it fails.
        private bool TryResolve(PhaseState _state, CancellationToken _token, out Exception _error) {
            try {
                IEnumerable<ILoadTask> _resolved = _state.Phase.Resolver();
                if (_resolved == null) {
                    throw new InvalidOperationException($"The resolver of deferred phase '{_state.Phase.Name}' returned null.");
                }

                RegisterTasks(_state, _resolved);
                lock (m_lock) {
                    _state.Resolved = true;
                }
                _error = null;
                return true;
            }
            catch (OperationCanceledException) when (_token.IsCancellationRequested) {
                throw;
            }
            catch (Exception _exception) {
                _error = _exception;
                return false;
            }
        }

        // Returns the first failure of the phase, or null. Task errors never throw out of it.
        private async UniTask<LoadFailure> RunPhase(int _index, PhaseState _state, CancellationToken _token) {
            TaskRecord[] _pending = _state.SnapshotPending(m_lock);
            using (PhaseRun _phaseRun = new PhaseRun(_index, _state.Phase.Name, _token)) {
                UniTask[] _running = new UniTask[_pending.Length];
                for (int _t = 0; _t < _running.Length; _t++) {
                    _running[_t] = RunTask(_pending[_t], _phaseRun);
                }
                await UniTask.WhenAll(_running);
                return _phaseRun.Failure;
            }
        }

        private async UniTask RunTask(TaskRecord _record, PhaseRun _phaseRun) {
            TaskContext _context = new TaskContext(this, _record, _phaseRun.Token);
            try {
                await _record.Task.Run(_context, _phaseRun.Token);
                // A task that returns after the phase was cancelled may have stopped early: it runs again on retry.
                if (!_phaseRun.Token.IsCancellationRequested) {
                    _record.MarkCompleted();
                }
            }
            catch (Exception _exception) {
                _phaseRun.Handle(_record, _exception);
            }
            finally {
                _context.Deactivate();
            }
        }

        private void SetStatus(LoadStatus _status) {
            Volatile.Write(ref m_status, (int)_status);
        }

        private bool IsTerminal {
            get {
                LoadStatus _status = Status;
                return _status == LoadStatus.Completed || _status == LoadStatus.Failed || _status == LoadStatus.Cancelled;
            }
        }
        #endregion

        #region Phase Run
        /// <summary>
        /// One execution of a phase: a token linked to the external one, cancelled when the first task fails, and the
        /// first failure recorded.
        /// </summary>
        private sealed class PhaseRun : IDisposable {
            public CancellationToken Token => m_linked.Token;
            public LoadFailure Failure { get; private set; }

            private readonly int m_index;
            private readonly string m_name;
            private readonly CancellationToken m_external;
            private readonly CancellationTokenSource m_linked;
            private readonly object m_lock = new object();

            public PhaseRun(int _index, string _name, CancellationToken _external) {
                m_index = _index;
                m_name = _name;
                m_external = _external;
                m_linked = CancellationTokenSource.CreateLinkedTokenSource(_external);
            }

            public void Handle(TaskRecord _record, Exception _exception) {
                if (_exception is OperationCanceledException) {
                    // Cancelled from outside, or as a consequence of the first failure of the phase.
                    if (m_external.IsCancellationRequested || m_linked.IsCancellationRequested) {
                        return;
                    }
                }
                else if (m_external.IsCancellationRequested) {
                    Logger.LogWarning("GameFlow", $"Task '{NameOf(_record.Task)}' threw while the operation was being cancelled: {_exception}");
                    return;
                }

                bool _first = false;
                lock (m_lock) {
                    if (Failure == null) {
                        Failure = new LoadFailure(NameOf(_record.Task), m_index, m_name, _exception);
                        _first = true;
                    }
                }

                if (!_first) {
                    Logger.LogWarning("GameFlow", $"Task '{NameOf(_record.Task)}' also failed in phase '{m_name ?? m_index.ToString()}': {_exception}");
                    return;
                }

                try {
                    m_linked.Cancel();
                }
                catch (Exception _cancelException) {
                    Logger.LogWarning("GameFlow", $"A task raised an exception while phase '{m_name ?? m_index.ToString()}' was being cancelled: {_cancelException}");
                }
            }

            public void Dispose() {
                m_linked.Dispose();
            }
        }
        #endregion

        #region Event Raising
        // Subscriber exceptions are logged and never reach the operation.
        private static void Raise(Action _handler, string _name) {
            if (_handler == null) {
                return;
            }
            foreach (Delegate _subscriber in _handler.GetInvocationList()) {
                try {
                    ((Action)_subscriber)();
                }
                catch (Exception _exception) {
                    LogSubscriberError(_name, _exception);
                }
            }
        }

        private static void Raise<T>(Action<T> _handler, string _name, T _arg) {
            if (_handler == null) {
                return;
            }
            foreach (Delegate _subscriber in _handler.GetInvocationList()) {
                try {
                    ((Action<T>)_subscriber)(_arg);
                }
                catch (Exception _exception) {
                    LogSubscriberError(_name, _exception);
                }
            }
        }

        private static void Raise<T1, T2>(Action<T1, T2> _handler, string _name, T1 _arg1, T2 _arg2) {
            if (_handler == null) {
                return;
            }
            foreach (Delegate _subscriber in _handler.GetInvocationList()) {
                try {
                    ((Action<T1, T2>)_subscriber)(_arg1, _arg2);
                }
                catch (Exception _exception) {
                    LogSubscriberError(_name, _exception);
                }
            }
        }

        private static void LogSubscriberError(string _event, Exception _exception) {
            Logger.LogError("GameFlow", $"A subscriber of LoadOperation.{_event} threw an exception: {_exception}");
        }
        #endregion

        #region Phase State
        private sealed class PhaseState {
            public readonly LoadPhase Phase;
            public readonly List<TaskRecord> Records = new List<TaskRecord>();
            public bool Resolved;

            public PhaseState(LoadPhase _phase) {
                Phase = _phase;
            }

            public bool IsResolved(object _lock) {
                lock (_lock) {
                    return Resolved;
                }
            }

            // Tasks that have not completed yet: all of them on the first run, the unfinished ones on a retry.
            public TaskRecord[] SnapshotPending(object _lock) {
                lock (_lock) {
                    return Records.FindAll(_record => !_record.IsCompleted).ToArray();
                }
            }

            // Both called with the operation lock held.
            public float GetWeight() {
                if (Phase.IsDeferred) {
                    return Phase.ReservedWeight;
                }

                float _total = 0f;
                foreach (TaskRecord _record in Records) {
                    _total += _record.Task.Weight;
                }
                return _total;
            }

            public float GetProgress() {
                if (Phase.IsDeferred && !Resolved) {
                    return 0f;
                }
                if (Records.Count == 0) {
                    return 1f;
                }

                float _totalWeight = 0f;
                float _weighted = 0f;
                float _sum = 0f;
                foreach (TaskRecord _record in Records) {
                    float _progress = _record.Progress;
                    _totalWeight += _record.Task.Weight;
                    _weighted += _record.Task.Weight * _progress;
                    _sum += _progress;
                }
                return _totalWeight > 0f ? _weighted / _totalWeight : _sum / Records.Count;
            }
        }
        #endregion

        #region Threading
        private void RaiseTextKeyChanged(string _taskId, string _key) {
            if (Thread.CurrentThread.ManagedThreadId == PlayerLoopHelper.MainThreadId) {
                Raise(TextKeyChanged, nameof(TextKeyChanged), _taskId, _key);
                return;
            }

            int _generation = Volatile.Read(ref m_generation);
            PlayerLoopHelper.UnitySynchronizationContext.Post(_ => {
                if (_generation == Volatile.Read(ref m_generation) && !IsTerminal) {
                    Raise(TextKeyChanged, nameof(TextKeyChanged), _taskId, _key);
                }
            }, null);
        }

        // Once its run ended, or the operation reached a final status, a context ignores what the task still sends.
        private sealed class TaskContext : ILoadContext {
            private readonly LoadOperation m_operation;
            private readonly TaskRecord m_record;
            private int m_active = 1;

            public CancellationToken Token { get; }

            public TaskContext(LoadOperation _operation, TaskRecord _record, CancellationToken _token) {
                Token = _token;
                m_operation = _operation;
                m_record = _record;
            }

            private bool IsActive => Volatile.Read(ref m_active) == 1 && !m_operation.IsTerminal;

            public void Deactivate() {
                Volatile.Write(ref m_active, 0);
            }

            public void Report(float _progress) {
                if (IsActive) {
                    m_record.ReportProgress(_progress);
                }
            }

            public void SetTextKey(string _key) {
                if (!IsActive) {
                    return;
                }

                m_record.SetTextKey(_key);
                lock (m_operation.m_lock) {
                    m_operation.m_currentTextKey = _key;
                }
                m_operation.RaiseTextKeyChanged(m_record.Task.Id, _key);
            }
        }
        #endregion
    }
}
