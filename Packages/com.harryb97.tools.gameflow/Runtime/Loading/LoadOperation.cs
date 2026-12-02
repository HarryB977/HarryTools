using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;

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
        /// <summary>Raised as (taskId, key) whenever a task sets its text key.</summary>
        public event Action<string, string> TextKeyChanged;
        public event Action WaitingForContinue;
        public event Action Completed;
        #endregion

        #region Public Variables
        public LoadStatus Status => (LoadStatus)Volatile.Read(ref m_status);
        public int PhaseIndex => Volatile.Read(ref m_phaseIndex);
        public string PhaseName => Volatile.Read(ref m_phaseName);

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
        private string m_phaseName;
        private int m_started;
        private bool m_phasesDone;
        private float m_maxProgress;
        private string m_currentTextKey;
        private int m_mainThreadId;
        private SynchronizationContext m_mainContext;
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

        private static void ValidateTask(ILoadTask _task) {
            if (_task == null) {
                throw new ArgumentException("A phase cannot contain null tasks.");
            }
            if (string.IsNullOrEmpty(_task.Id)) {
                throw new ArgumentException("Load task id cannot be null or empty.");
            }
            if (_task.Weight < 0f || float.IsNaN(_task.Weight) || float.IsInfinity(_task.Weight)) {
                throw new ArgumentException($"Load task '{_task.Id}' has an invalid weight ({_task.Weight}); it must be finite and non-negative.");
            }
        }

        private void RegisterTasks(PhaseState _state, IEnumerable<ILoadTask> _tasks) {
            foreach (ILoadTask _task in _tasks) {
                ValidateTask(_task);
                lock (m_lock) {
                    if (m_recordsById.ContainsKey(_task.Id)) {
                        throw new ArgumentException($"Duplicate load task id '{_task.Id}'.");
                    }

                    TaskRecord _record = new TaskRecord(_task);
                    m_records.Add(_record);
                    m_recordsById.Add(_task.Id, _record);
                    _state.Records.Add(_record);
                }
            }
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
                if (_record.Task.System != _system) {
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
        /// <summary>Runs the operation. It can only be run once.</summary>
        public UniTask<LoadStatus> RunAsync(CancellationToken _token = default) {
            if (Interlocked.Exchange(ref m_started, 1) != 0) {
                throw new InvalidOperationException("A LoadOperation can only be run once.");
            }
            return RunInternal(_token);
        }

        /// <summary>Releases an operation that is waiting for confirmation. Does nothing in any other status.</summary>
        public void Continue() {
            if (Status == LoadStatus.WaitingForContinue) {
                m_continue?.TrySetResult();
            }
        }

        private async UniTask<LoadStatus> RunInternal(CancellationToken _token) {
            m_mainThreadId = Thread.CurrentThread.ManagedThreadId;
            m_mainContext = SynchronizationContext.Current;
            SetStatus(LoadStatus.Running);
            Started?.Invoke();

            try {
                for (int _i = 0; _i < m_phases.Count; _i++) {
                    LoadPhase _phase = m_phases[_i];
                    PhaseState _state = m_states[_i];
                    Volatile.Write(ref m_phaseIndex, _i);
                    Volatile.Write(ref m_phaseName, _phase.Name);
                    if (_phase.IsDeferred) {
                        RegisterTasks(_state, _phase.Resolver());
                        lock (m_lock) {
                            _state.Resolved = true;
                        }
                    }
                    PhaseStarted?.Invoke(_i, _phase.Name);

                    TaskRecord[] _phaseRecords = _state.SnapshotRecords(m_lock);
                    UniTask[] _running = new UniTask[_phaseRecords.Length];
                    for (int _t = 0; _t < _running.Length; _t++) {
                        _running[_t] = RunTask(_phaseRecords[_t], _token);
                    }
                    await UniTask.WhenAll(_running);
                    await UniTask.SwitchToMainThread();
                    _token.ThrowIfCancellationRequested();

                    PhaseCompleted?.Invoke(_i, _phase.Name);
                }

                lock (m_lock) {
                    m_phasesDone = true;
                }

                if (m_options.WaitForContinue) {
                    m_continue = new UniTaskCompletionSource();
                    SetStatus(LoadStatus.WaitingForContinue);
                    WaitingForContinue?.Invoke();
                    await m_continue.Task.AttachExternalCancellation(_token);
                    await UniTask.SwitchToMainThread();
                }

                SetStatus(LoadStatus.Completed);
                Completed?.Invoke();
                return LoadStatus.Completed;
            }
            catch (Exception _exception) when (_exception is OperationCanceledException || _token.IsCancellationRequested) {
                SetStatus(LoadStatus.Cancelled);
                return LoadStatus.Cancelled;
            }
            catch {
                SetStatus(LoadStatus.Failed);
                throw;
            }
        }

        private async UniTask RunTask(TaskRecord _record, CancellationToken _token) {
            await _record.Task.Run(new TaskContext(this, _record), _token);
            _record.MarkCompleted();
        }

        private void SetStatus(LoadStatus _status) {
            Volatile.Write(ref m_status, (int)_status);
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

            public TaskRecord[] SnapshotRecords(object _lock) {
                lock (_lock) {
                    return Records.ToArray();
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
            if (Thread.CurrentThread.ManagedThreadId == m_mainThreadId || m_mainContext == null) {
                TextKeyChanged?.Invoke(_taskId, _key);
                return;
            }
            m_mainContext.Post(_ => TextKeyChanged?.Invoke(_taskId, _key), null);
        }

        private sealed class TaskContext : ILoadContext {
            private readonly LoadOperation m_operation;
            private readonly TaskRecord m_record;

            public TaskContext(LoadOperation _operation, TaskRecord _record) {
                m_operation = _operation;
                m_record = _record;
            }

            public void Report(float _progress) {
                m_record.ReportProgress(_progress);
            }

            public void SetTextKey(string _key) {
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
