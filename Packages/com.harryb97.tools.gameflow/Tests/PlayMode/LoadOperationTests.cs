using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using System.Text.RegularExpressions;
using UnityEngine;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace HarryTools.GameFlow.Tests {
    public class LoadOperationTests {
        // ==================== VARIABLES ===================
        private int m_mainThreadId;

        // ==================== METHODS ====================
        [SetUp]
        public void SetUp() {
            m_mainThreadId = Thread.CurrentThread.ManagedThreadId;
        }

        private static LoadOperation Op(params LoadPhase[] _phases) {
            return new LoadOperation(_phases);
        }

        private static LoadPhase Phase(string _name, params ILoadTask[] _tasks) {
            return new LoadPhase(_name, _tasks);
        }

        // =================================================
        [UnityTest]
        public IEnumerator Phases_RunInOrder_TasksInPhaseInParallel() => UniTask.ToCoroutine(async () => {
            FakeTask _a = new FakeTask("a");
            FakeTask _b = new FakeTask("b");
            FakeTask _c = new FakeTask("c");
            LoadOperation _op = Op(Phase("one", _a, _b), Phase("two", _c));

            UniTask<LoadStatus> _run = _op.RunAsync();
            await UniTask.Yield();

            Assert.AreEqual(1, _a.StartedCount);
            Assert.AreEqual(1, _b.StartedCount);
            Assert.AreEqual(0, _c.StartedCount);

            _a.Complete();
            await UniTask.Yield();
            Assert.AreEqual(0, _c.StartedCount);

            _b.Complete();
            await UniTask.Yield();
            Assert.AreEqual(1, _c.StartedCount);

            _c.Complete();
            Assert.AreEqual(LoadStatus.Completed, await _run);
        });

        [UnityTest]
        public IEnumerator Progress_WeightedAcrossPhases() => UniTask.ToCoroutine(async () => {
            FakeTask _a = new FakeTask("a", "Sys", 1f);
            FakeTask _b = new FakeTask("b", "Sys", 3f);
            LoadOperation _op = Op(Phase("one", _a, _b));

            UniTask<LoadStatus> _run = _op.RunAsync();
            await UniTask.Yield();
            _a.Report(0.5f);
            Assert.AreEqual(0.125f, _op.Progress, 0.0001f);

            _b.Report(1f);
            Assert.AreEqual(0.875f, _op.Progress, 0.0001f);

            _a.Complete();
            _b.Complete();
            await _run;
            Assert.AreEqual(1f, _op.Progress);
        });

        [UnityTest]
        public IEnumerator Progress_TwoPhases_Weighted() => UniTask.ToCoroutine(async () => {
            FakeTask _a = new FakeTask("a", "Sys", 1f);
            FakeTask _b = new FakeTask("b", "Sys", 3f);
            LoadOperation _op = Op(Phase("one", _a), Phase("two", _b));

            UniTask<LoadStatus> _run = _op.RunAsync();
            await UniTask.Yield();
            _a.Complete();
            await UniTask.Yield();
            Assert.AreEqual(0.25f, _op.Progress, 0.0001f);

            _b.Report(0.5f);
            Assert.AreEqual(0.625f, _op.Progress, 0.0001f);

            _b.Complete();
            await _run;
        });

        [UnityTest]
        public IEnumerator SystemProgress_WeightedPerSystem() => UniTask.ToCoroutine(async () => {
            FakeTask _a = new FakeTask("a", "S1");
            FakeTask _b = new FakeTask("b", "S1");
            FakeTask _c = new FakeTask("c", "S2");
            LoadOperation _op = Op(Phase("one", _a, _b, _c));

            UniTask<LoadStatus> _run = _op.RunAsync();
            await UniTask.Yield();
            _a.Report(1f);

            Assert.AreEqual(0.5f, _op.GetSystemProgress("S1"), 0.0001f);
            Assert.AreEqual(0f, _op.GetSystemProgress("S2"), 0.0001f);
            Assert.AreEqual(0f, _op.GetSystemProgress("Nope"));

            _a.Complete();
            _b.Complete();
            _c.Complete();
            await _run;
        });

        [UnityTest]
        public IEnumerator TaskProgress_ClampedMonotonicAndOneOnCompletion() => UniTask.ToCoroutine(async () => {
            FakeTask _a = new FakeTask("a");
            FakeTask _b = new FakeTask("b");
            FakeTask _c = new FakeTask("c");
            LoadOperation _op = Op(Phase("one", _a, _b, _c));

            UniTask<LoadStatus> _run = _op.RunAsync();
            await UniTask.Yield();
            float _value;

            _a.Report(1.5f);
            Assert.IsTrue(_op.TryGetTaskProgress("a", out _value));
            Assert.AreEqual(1f, _value);

            _b.Report(0.4f);
            _b.Report(float.NaN);
            _b.Report(-3f);
            _op.TryGetTaskProgress("b", out _value);
            Assert.AreEqual(0.4f, _value, 0.0001f);

            _b.Report(0.6f);
            _b.Report(0.2f);
            _op.TryGetTaskProgress("b", out _value);
            Assert.AreEqual(0.6f, _value, 0.0001f);

            Assert.IsFalse(_op.TryGetTaskProgress("missing", out _value));

            _c.Complete();
            await UniTask.Yield();
            _op.TryGetTaskProgress("c", out _value);
            Assert.AreEqual(1f, _value);

            float _before = _op.Progress;
            _b.Report(0.1f);
            Assert.GreaterOrEqual(_op.Progress, _before);

            _a.Complete();
            _b.Complete();
            await _run;
            Assert.AreEqual(1f, _op.Progress);
        });

        [UnityTest]
        public IEnumerator TextKey_LastReportedAndPerTask() => UniTask.ToCoroutine(async () => {
            FakeTask _a = new FakeTask("a");
            FakeTask _b = new FakeTask("b");
            LoadOperation _op = Op(Phase("one", _a, _b));
            List<(string, string)> _events = new List<(string, string)>();
            _op.TextKeyChanged += (_id, _key) => _events.Add((_id, _key));

            UniTask<LoadStatus> _run = _op.RunAsync();
            await UniTask.Yield();
            Assert.IsNull(_op.CurrentTextKey);
            Assert.IsNull(_op.GetTaskTextKey("a"));

            _a.SetText("k.a");
            _b.SetText("k.b");

            Assert.AreEqual("k.b", _op.CurrentTextKey);
            Assert.AreEqual("k.a", _op.GetTaskTextKey("a"));
            Assert.AreEqual("k.b", _op.GetTaskTextKey("b"));
            Assert.IsNull(_op.GetTaskTextKey("missing"));
            CollectionAssert.AreEqual(new[] { ("a", "k.a"), ("b", "k.b") }, _events);

            _a.Complete();
            _b.Complete();
            await _run;
        });

        [UnityTest]
        public IEnumerator Context_ReportsProgressTextAndCancellation() => UniTask.ToCoroutine(async () => {
            CancellationToken _token = default;
            LoadTask _task = LoadTask.Create(async _load => {
                _token = _load.Token;
                IProgress<float> _progress = _load;
                _progress.Report(0.5f);
                _load.SetTextKey("k.key");
                await UniTask.WaitUntilCanceled(_load.Token);
                _load.Token.ThrowIfCancellationRequested();
            }, "p");
            LoadOperation _op = Op(Phase("one", _task));
            CancellationTokenSource _cts = new CancellationTokenSource();

            UniTask<LoadStatus> _run = _op.RunAsync(_cts.Token);
            await UniTask.Yield();

            _op.TryGetTaskProgress("p", out float _value);
            Assert.AreEqual(0.5f, _value, 0.0001f);
            Assert.AreEqual("k.key", _op.GetTaskTextKey("p"));
            Assert.IsFalse(_token.IsCancellationRequested);

            _cts.Cancel();
            Assert.AreEqual(LoadStatus.Cancelled, await _run);
            Assert.IsTrue(_token.IsCancellationRequested);
        });

        private static UniTask DoNothing(ILoadContext _load) => UniTask.CompletedTask;

        [UnityTest]
        public IEnumerator TasksWithoutId_CanRepeat() => UniTask.ToCoroutine(async () => {
            LoadOperation _op = new LoadOperation(new LoadSteps().Then(DoNothing, DoNothing).Then(DoNothing));

            Assert.AreEqual(LoadStatus.Completed, await _op.RunAsync());
            Assert.AreEqual(1f, _op.Progress);
        });

        [UnityTest]
        public IEnumerator Steps_RunInOrder_MethodsOfAStepTogether() => UniTask.ToCoroutine(async () => {
            List<string> _log = new List<string>();
            UniTaskCompletionSource _gate = new UniTaskCompletionSource();
            LoadSteps _steps = new LoadSteps()
                .Then(async _load => { _log.Add("a"); await _gate.Task; }, async _load => { _log.Add("b"); await _gate.Task; })
                .Then(_load => { _log.Add("c"); return UniTask.CompletedTask; });

            UniTask<LoadStatus> _run = new LoadOperation(_steps).RunAsync();
            await TestWait.Frames(3);
            CollectionAssert.AreEqual(new[] { "a", "b" }, _log);

            _gate.TrySetResult();
            Assert.AreEqual(LoadStatus.Completed, await _run);
            CollectionAssert.AreEqual(new[] { "a", "b", "c" }, _log);
        });

        [Test]
        public void TaskDescription_IsIdOrMethodOrScene() {
            UniTask Local(ILoadContext _load) => UniTask.CompletedTask;

            Assert.AreEqual("id", LoadTask.Create(DoNothing, "id").ToString());
            Assert.AreEqual("LoadOperationTests.DoNothing", LoadTask.Create(DoNothing).ToString());
            Assert.AreEqual("LoadOperationTests.Local", LoadTask.Create(Local).ToString());
            Assert.AreEqual("LoadOperationTests.TaskDescription_IsIdOrMethodOrScene (lambda)", LoadTask.Create(_load => UniTask.CompletedTask).ToString());
            Assert.AreEqual("Scene 'Name'", LoadTask.Scene("Name").ToString());
        }

        [UnityTest]
        public IEnumerator LoadScene_NotInBuild_FailsWithClearError() => UniTask.ToCoroutine(async () => {
            LogAssert.Expect(LogType.Error, new Regex("Loading failed in Scene '__Missing__'.*Build Profiles"));
            LoadOperation _op = new LoadOperation(new LoadSteps().LoadScene("__Missing__"));

            Assert.AreEqual(LoadStatus.Failed, await _op.RunAsync());
            Assert.AreEqual("Scene '__Missing__'", _op.Failure.TaskName);
            Assert.IsInstanceOf<InvalidOperationException>(_op.Failure.Exception);
        });

        [UnityTest]
        public IEnumerator InitialTextKey_AppliedOnTaskStart() => UniTask.ToCoroutine(async () => {
            UniTaskCompletionSource _gate = new UniTaskCompletionSource();
            LoadTask _task = LoadTask.Create(async _load => await _gate.Task, "a", _textKey: "k.initial");
            LoadOperation _op = Op(Phase("one", _task));

            UniTask<LoadStatus> _run = _op.RunAsync();
            await UniTask.Yield();

            Assert.AreEqual("k.initial", _op.CurrentTextKey);
            Assert.AreEqual("k.initial", _op.GetTaskTextKey("a"));

            _gate.TrySetResult();
            await _run;
        });

        [Test]
        public void LoadTask_NonFiniteWeight_Throws() {
            Assert.Throws<ArgumentOutOfRangeException>(() => LoadTask.Create(DoNothing, _weight: float.PositiveInfinity));
            Assert.Throws<ArgumentOutOfRangeException>(() => LoadTask.Create(DoNothing, _weight: float.NaN));
        }

        [Test]
        public void LoadTask_NegativeWeight_Throws() {
            Assert.Throws<ArgumentOutOfRangeException>(() => LoadTask.Create(DoNothing, _weight: -1f));
        }

        [UnityTest]
        public IEnumerator Events_Order() => UniTask.ToCoroutine(async () => {
            FakeTask _a = new FakeTask("a");
            FakeTask _b = new FakeTask("b");
            LoadOperation _op = Op(Phase("one", _a), Phase("two", _b));
            List<string> _log = new List<string>();
            _op.Started += () => _log.Add("Started");
            _op.PhaseStarted += (_i, _n) => _log.Add($"PhaseStarted {_i} {_n}");
            _op.PhaseCompleted += (_i, _n) => _log.Add($"PhaseCompleted {_i} {_n}");
            _op.Completed += () => _log.Add("Completed");

            UniTask<LoadStatus> _run = _op.RunAsync();
            await UniTask.Yield();
            Assert.AreEqual(0, _op.PhaseIndex);
            Assert.AreEqual("one", _op.PhaseName);
            _a.Complete();
            await UniTask.Yield();
            Assert.AreEqual(1, _op.PhaseIndex);
            _b.Complete();
            await _run;

            CollectionAssert.AreEqual(new[] {
                "Started",
                "PhaseStarted 0 one", "PhaseCompleted 0 one",
                "PhaseStarted 1 two", "PhaseCompleted 1 two",
                "Completed"
            }, _log);
        });

        [Test]
        public void PhaseIndex_BeforeStart_IsMinusOne() {
            LoadOperation _op = Op(Phase("one", new FakeTask("a")));
            Assert.AreEqual(-1, _op.PhaseIndex);
            Assert.AreEqual(LoadStatus.NotStarted, _op.Status);
            Assert.AreEqual(0f, _op.Progress);
        }

        [UnityTest]
        public IEnumerator WaitForContinue_HoldsUntilContinue() => UniTask.ToCoroutine(async () => {
            FakeTask _a = new FakeTask("a");
            LoadOperation _op = new LoadOperation(new[] { Phase("one", _a) }, new LoadOptions { WaitForContinue = true });
            int _waiting = 0;
            int _completed = 0;
            float _progressAtCompleted = -1f;
            _op.WaitingForContinue += () => _waiting++;
            _op.Completed += () => {
                _completed++;
                _progressAtCompleted = _op.Progress;
            };

            UniTask<LoadStatus> _run = _op.RunAsync();
            await UniTask.Yield();
            _a.Complete();
            await UniTask.Yield();
            await UniTask.Yield();

            Assert.AreEqual(LoadStatus.WaitingForContinue, _op.Status);
            Assert.AreEqual(1, _waiting);
            Assert.AreEqual(0, _completed);
            Assert.AreEqual(1f, _op.Progress);

            _op.Continue();
            Assert.AreEqual(LoadStatus.Completed, await _run);
            Assert.AreEqual(LoadStatus.Completed, _op.Status);
            Assert.AreEqual(1, _completed);
            Assert.AreEqual(1f, _progressAtCompleted);
        });

        [UnityTest]
        public IEnumerator Continue_WhenNotWaiting_DoesNothing() => UniTask.ToCoroutine(async () => {
            FakeTask _a = new FakeTask("a");
            LoadOperation _op = Op(Phase("one", _a));

            _op.Continue();
            Assert.AreEqual(LoadStatus.NotStarted, _op.Status);

            UniTask<LoadStatus> _run = _op.RunAsync();
            await UniTask.Yield();
            _op.Continue();
            Assert.AreEqual(LoadStatus.Running, _op.Status);

            _a.Complete();
            Assert.AreEqual(LoadStatus.Completed, await _run);
            _op.Continue();
            Assert.AreEqual(LoadStatus.Completed, _op.Status);
        });

        [UnityTest]
        public IEnumerator EmptyOperation_CompletesWithProgressOne() => UniTask.ToCoroutine(async () => {
            LoadOperation _op = new LoadOperation(new LoadPhase[0]);
            int _completed = 0;
            _op.Completed += () => _completed++;

            Assert.AreEqual(LoadStatus.Completed, await _op.RunAsync());
            Assert.AreEqual(1f, _op.Progress);
            Assert.AreEqual(1, _completed);
        });

        [UnityTest]
        public IEnumerator ZeroWeight_CompletesWithProgressOne() => UniTask.ToCoroutine(async () => {
            FakeTask _a = new FakeTask("a", "Sys", 0f);
            LoadOperation _op = Op(Phase("one", _a));

            UniTask<LoadStatus> _run = _op.RunAsync();
            await UniTask.Yield();
            _a.Report(0.5f);
            Assert.AreEqual(0f, _op.Progress);

            _a.Complete();
            await _run;
            Assert.AreEqual(1f, _op.Progress);
        });

        [Test]
        public void DuplicateIds_Throws() {
            Assert.Throws<ArgumentException>(() => Op(Phase("one", new FakeTask("a"), new FakeTask("a"))));
            Assert.Throws<ArgumentException>(() => Op(Phase("one", new FakeTask("a")), Phase("two", new FakeTask("a"))));
        }

        [UnityTest]
        public IEnumerator RunTwice_Throws() => UniTask.ToCoroutine(async () => {
            FakeTask _a = new FakeTask("a");
            LoadOperation _op = Op(Phase("one", _a));

            UniTask<LoadStatus> _run = _op.RunAsync();
            await UniTask.Yield();
            Assert.Throws<InvalidOperationException>(() => _op.RunAsync());

            _a.Complete();
            await _run;
            Assert.Throws<InvalidOperationException>(() => _op.RunAsync());
        });

        [UnityTest]
        public IEnumerator Cancel_SetsCancelledAndCancelsTasks() => UniTask.ToCoroutine(async () => {
            FakeTask _a = new FakeTask("a");
            LoadOperation _op = Op(Phase("one", _a));
            CancellationTokenSource _cts = new CancellationTokenSource();

            UniTask<LoadStatus> _run = _op.RunAsync(_cts.Token);
            await UniTask.Yield();
            _cts.Cancel();

            Assert.AreEqual(LoadStatus.Cancelled, await _run);
            Assert.AreEqual(LoadStatus.Cancelled, _op.Status);
            Assert.IsTrue(_a.WasCancelled);
        });

        [Test]
        public void InvalidCustomTask_Throws() {
            Assert.Throws<ArgumentException>(() => Op(Phase("one", new FakeTask("a", "Sys", -1f))));
            Assert.Throws<ArgumentException>(() => Op(Phase("one", new FakeTask("a", "Sys", float.NaN))));
            Assert.Throws<ArgumentException>(() => Op(Phase("one", new FakeTask("a", "Sys", float.PositiveInfinity))));
        }

        [UnityTest]
        public IEnumerator PhaseAndCompletionEvents_RaisedOnMainThread() => UniTask.ToCoroutine(async () => {
            FakeTask _a = new FakeTask("a");
            LoadOperation _op = Op(Phase("one", _a));
            List<int> _threads = new List<int>();
            _op.PhaseStarted += (_i, _n) => _threads.Add(Thread.CurrentThread.ManagedThreadId);
            _op.PhaseCompleted += (_i, _n) => _threads.Add(Thread.CurrentThread.ManagedThreadId);
            _op.Completed += () => _threads.Add(Thread.CurrentThread.ManagedThreadId);

            UniTask<LoadStatus> _run = _op.RunAsync();
            await UniTask.Yield();
            await UniTask.RunOnThreadPool(() => _a.Complete());
            await _run;

            Assert.AreEqual(3, _threads.Count);
            foreach (int _thread in _threads) {
                Assert.AreEqual(m_mainThreadId, _thread);
            }
        });

        [UnityTest]
        public IEnumerator Report_FromThreadPool_EventsOnMainThread() => UniTask.ToCoroutine(async () => {
            FakeTask _a = new FakeTask("a");
            LoadOperation _op = Op(Phase("one", _a));
            List<int> _threads = new List<int>();
            _op.TextKeyChanged += (_id, _key) => _threads.Add(Thread.CurrentThread.ManagedThreadId);

            UniTask<LoadStatus> _run = _op.RunAsync();
            await UniTask.Yield();

            await UniTask.RunOnThreadPool(() => {
                _a.Report(0.5f);
                _a.SetText("k.pool");
            });
            await UniTask.SwitchToMainThread();

            Assert.AreEqual(0.5f, _op.GetSystemProgress("Sys"), 0.0001f);
            Assert.AreEqual("k.pool", _op.CurrentTextKey);

            for (int _i = 0; _i < 10 && _threads.Count == 0; _i++) {
                await UniTask.Yield();
            }
            Assert.AreEqual(1, _threads.Count);
            Assert.AreEqual(m_mainThreadId, _threads[0]);

            _a.Complete();
            await _run;
        });
    }
}
