using System.Collections;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace HarryTools.GameFlow.Tests {
    public class LoadOperationDeferredTests {
        // ==================== METHODS ====================
        [UnityTest]
        public IEnumerator Deferred_ResolvedWhenPhaseStarts() => UniTask.ToCoroutine(async () => {
            FakeTask _a = new FakeTask("a");
            FakeTask _x = new FakeTask("x");
            int _resolveCalls = 0;
            LoadPhase _deferred = LoadPhase.Deferred("late", () => {
                _resolveCalls++;
                return new ILoadTask[] { _x };
            });
            LoadOperation _op = new LoadOperation(new[] { new LoadPhase("first", _a), _deferred });

            Assert.IsTrue(_deferred.IsDeferred);
            Assert.AreEqual(0, _deferred.Tasks.Count);

            UniTask<LoadStatus> _run = _op.RunAsync();
            await UniTask.Yield();
            Assert.AreEqual(0, _resolveCalls);
            Assert.IsFalse(_op.TryGetTaskProgress("x", out _));

            _a.Complete();
            await TestWait.Until(() => _x.StartedCount == 1);
            Assert.AreEqual(1, _resolveCalls);

            _x.Complete();
            Assert.AreEqual(LoadStatus.Completed, await _run);
            Assert.AreEqual(1, _resolveCalls);
        });

        [UnityTest]
        public IEnumerator Deferred_UsesReservedWeight() => UniTask.ToCoroutine(async () => {
            FakeTask _a = new FakeTask("a", "Sys", 1f);
            FakeTask _x = new FakeTask("x", "Sys", 1f);
            FakeTask _y = new FakeTask("y", "Sys", 3f);
            LoadOperation _op = new LoadOperation(new[] {
                new LoadPhase("first", _a),
                LoadPhase.Deferred("late", () => new ILoadTask[] { _x, _y }, 1f)
            });

            UniTask<LoadStatus> _run = _op.RunAsync();
            await UniTask.Yield();
            Assert.AreEqual(0f, _op.Progress, 0.0001f);

            _a.Complete();
            await TestWait.Until(() => _x.StartedCount == 1);
            Assert.AreEqual(0.5f, _op.Progress, 0.0001f);

            _x.Report(1f);
            Assert.AreEqual(0.625f, _op.Progress, 0.0001f);

            _x.Complete();
            _y.Complete();
            await _run;
            Assert.AreEqual(1f, _op.Progress);
        });

        [UnityTest]
        public IEnumerator Deferred_ProgressNeverDecreasesOnResolve() => UniTask.ToCoroutine(async () => {
            FakeTask _a = new FakeTask("a", "Sys", 1f);
            FakeTask _x = new FakeTask("x", "Sys", 5f);
            float _before = -1f;
            LoadOperation _op = null;
            _op = new LoadOperation(new[] {
                new LoadPhase("first", _a),
                LoadPhase.Deferred("late", () => {
                    _before = _op.Progress;
                    return new ILoadTask[] { _x };
                }, 4f)
            });

            UniTask<LoadStatus> _run = _op.RunAsync();
            await UniTask.Yield();
            _a.Report(0.5f);
            _a.Complete();
            await TestWait.Until(() => _x.StartedCount == 1);

            Assert.AreEqual(0.2f, _before, 0.0001f);
            Assert.AreEqual(0.2f, _op.Progress, 0.0001f);

            float _last = _op.Progress;
            foreach (float _step in new[] { 0f, 0.3f, 0.2f, 1f }) {
                _x.Report(_step);
                Assert.GreaterOrEqual(_op.Progress, _last);
                _last = _op.Progress;
            }

            _x.Complete();
            await _run;
        });

        [UnityTest]
        public IEnumerator Deferred_ResolvesEmpty_CountsComplete() => UniTask.ToCoroutine(async () => {
            FakeTask _a = new FakeTask("a");
            FakeTask _c = new FakeTask("c");
            LoadOperation _op = new LoadOperation(new[] {
                new LoadPhase("first", _a),
                LoadPhase.Deferred("late", () => new List<ILoadTask>()),
                new LoadPhase("last", _c)
            });

            UniTask<LoadStatus> _run = _op.RunAsync();
            await UniTask.Yield();
            Assert.AreEqual(0f, _op.Progress, 0.0001f);

            _a.Complete();
            await TestWait.Until(() => _c.StartedCount == 1);
            Assert.AreEqual(LoadStatus.Running, _op.Status);
            Assert.AreEqual(2f / 3f, _op.Progress, 0.0001f);

            _c.Complete();
            Assert.AreEqual(LoadStatus.Completed, await _run);
            Assert.AreEqual(1f, _op.Progress);
        });

        [UnityTest]
        public IEnumerator Deferred_SystemAndTaskQueriesIncludeResolved() => UniTask.ToCoroutine(async () => {
            FakeTask _a = new FakeTask("a", "Sys", 1f);
            FakeTask _x = new FakeTask("x", "Sys", 1f);
            FakeTask _y = new FakeTask("y", "Other", 1f);
            LoadOperation _op = new LoadOperation(new[] {
                new LoadPhase("first", _a),
                LoadPhase.Deferred("late", () => new ILoadTask[] { _x, _y })
            });

            UniTask<LoadStatus> _run = _op.RunAsync();
            await UniTask.Yield();
            Assert.AreEqual(0f, _op.GetSystemProgress("Other"));
            Assert.IsNull(_op.GetTaskTextKey("x"));

            _a.Complete();
            await TestWait.Until(() => _x.StartedCount == 1);
            _x.Report(0.5f);
            _x.SetText("k.x");

            Assert.AreEqual(0.75f, _op.GetSystemProgress("Sys"), 0.0001f);
            Assert.IsTrue(_op.TryGetTaskProgress("x", out float _progress));
            Assert.AreEqual(0.5f, _progress, 0.0001f);
            Assert.AreEqual("k.x", _op.GetTaskTextKey("x"));

            _x.Complete();
            _y.Complete();
            await _run;
            Assert.AreEqual(1f, _op.GetSystemProgress("Other"));
        });
    }
}
