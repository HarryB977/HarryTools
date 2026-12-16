using System;
using System.Threading;
using System.Text.RegularExpressions;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.TestTools;

namespace HarryTools.GameFlow.Tests {
    /// <summary>
    /// Load task driven manually from the test: each run stays pending until <see cref="Complete"/> or <see cref="Fail"/> is called.
    /// </summary>
    public sealed class FakeTask : ILoadTask {
        // ==================== VARIABLES ===================
        public string Id { get; }
        public string SystemId { get; }
        public float Weight { get; }
        public int StartedCount { get; private set; }
        public bool WasCancelled { get; private set; }
        public ILoadContext Context { get; private set; }
        public Action Started;

        private UniTaskCompletionSource m_completion = new UniTaskCompletionSource();

        // ==================== METHODS ====================
        public FakeTask(string _id, string _systemId = "Sys", float _weight = 1f) {
            Id = _id;
            SystemId = _systemId;
            Weight = _weight;
        }

        public async UniTask Run(ILoadContext _context, CancellationToken _token) {
            if (StartedCount > 0) {
                m_completion = new UniTaskCompletionSource();
            }
            StartedCount++;
            Context = _context;
            Started?.Invoke();
            UniTaskCompletionSource _completion = m_completion;
            using (_token.Register(() => {
                WasCancelled = true;
                _completion.TrySetCanceled();
            })) {
                await _completion.Task;
            }
        }

        public void Report(float _progress) {
            Context.Report(_progress);
        }

        public void SetText(string _key) {
            Context.SetTextKey(_key);
        }

        public void Complete() {
            m_completion.TrySetResult();
        }

        // The operation logs the failure, and the test runner fails on unexpected errors.
        public void Fail(Exception _exception, bool _expectLog = true) {
            if (_expectLog) {
                LogAssert.Expect(LogType.Error, new Regex("Loading failed in"));
            }
            m_completion.TrySetException(_exception);
        }
    }
}
