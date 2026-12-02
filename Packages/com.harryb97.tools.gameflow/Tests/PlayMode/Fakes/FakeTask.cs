using System;
using System.Threading;
using Cysharp.Threading.Tasks;

namespace HarryTools.GameFlow.Tests {
    /// <summary>
    /// Load task driven manually from the test: it stays pending until <see cref="Complete"/> or <see cref="Fail"/> is called.
    /// </summary>
    public sealed class FakeTask : ILoadTask {
        // ==================== VARIABLES ===================
        public string Id { get; }
        public string System { get; }
        public float Weight { get; }
        public int StartedCount { get; private set; }
        public bool WasCancelled { get; private set; }
        public ILoadContext Context { get; private set; }

        private readonly UniTaskCompletionSource m_completion = new UniTaskCompletionSource();

        // ==================== METHODS ====================
        public FakeTask(string _id, string _system = "Sys", float _weight = 1f) {
            Id = _id;
            System = _system;
            Weight = _weight;
        }

        public async UniTask Run(ILoadContext _context, CancellationToken _token) {
            StartedCount++;
            Context = _context;
            using (_token.Register(() => {
                WasCancelled = true;
                m_completion.TrySetCanceled();
            })) {
                await m_completion.Task;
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

        public void Fail(Exception _exception) {
            m_completion.TrySetException(_exception);
        }
    }
}
