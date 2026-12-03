using System;
using System.Threading;
using Cysharp.Threading.Tasks;

namespace HarryTools.GameFlow {
    /// <summary>
    /// Delegate-based <see cref="ILoadTask"/>, built with the static factories.
    /// </summary>
    public sealed class LoadTask : ILoadTask {
        // ==================== VARIABLES ===================
        #region Public Variables
        public string Id { get; }
        public string SystemId { get; }
        public float Weight { get; }
        #endregion

        #region Private Variables
        private readonly Func<ILoadContext, CancellationToken, UniTask> m_run;
        private readonly string m_textKey;
        #endregion

        // ==================== METHODS ====================
        #region Construction
        private LoadTask(string _id, string _systemId, Func<ILoadContext, CancellationToken, UniTask> _run, float _weight, string _textKey) {
            if (string.IsNullOrEmpty(_id)) {
                throw new ArgumentException("Task id cannot be null or empty.", nameof(_id));
            }
            if (_run == null) {
                throw new ArgumentNullException(nameof(_run));
            }
            if (_weight < 0f || float.IsNaN(_weight) || float.IsInfinity(_weight)) {
                throw new ArgumentOutOfRangeException(nameof(_weight), "Task weight must be a finite, non-negative number.");
            }

            Id = _id;
            SystemId = _systemId;
            Weight = _weight;
            m_run = _run;
            m_textKey = _textKey;
        }

        public static LoadTask Create(string _id, string _systemId, Func<ILoadContext, CancellationToken, UniTask> _run, float _weight = 1f, string _textKey = null) {
            return new LoadTask(_id, _systemId, _run, _weight, _textKey);
        }

        public static LoadTask FromProgress(string _id, string _systemId, Func<IProgress<float>, CancellationToken, UniTask> _run, float _weight = 1f, string _textKey = null) {
            if (_run == null) {
                throw new ArgumentNullException(nameof(_run));
            }
            return new LoadTask(_id, _systemId, (_context, _token) => _run(new ProgressAdapter<float>(_context.Report), _token), _weight, _textKey);
        }

        public static LoadTask FromProgress(string _id, string _systemId, Func<IProgress<float>, IProgress<string>, CancellationToken, UniTask> _run, float _weight = 1f, string _textKey = null) {
            if (_run == null) {
                throw new ArgumentNullException(nameof(_run));
            }
            return new LoadTask(_id, _systemId,
                (_context, _token) => _run(new ProgressAdapter<float>(_context.Report), new ProgressAdapter<string>(_context.SetTextKey), _token),
                _weight, _textKey);
        }
        #endregion

        #region ILoadTask
        public UniTask Run(ILoadContext _context, CancellationToken _token) {
            if (m_textKey != null) {
                _context.SetTextKey(m_textKey);
            }
            return m_run(_context, _token);
        }
        #endregion

        // Calls the callback directly: the context already handles threading.
        private sealed class ProgressAdapter<T> : IProgress<T> {
            private readonly Action<T> m_callback;

            public ProgressAdapter(Action<T> _callback) {
                m_callback = _callback;
            }

            public void Report(T _value) {
                m_callback(_value);
            }
        }
    }
}
