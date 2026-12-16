using System;
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HarryTools.GameFlow.Tests {
    public class LoadOperationFailureTests {
        // ==================== VARIABLES ===================
        private sealed class BadTask : ILoadTask {
            public string Id { get; }
            public string SystemId => "Sys";
            public float Weight { get; }

            public BadTask(string _id, float _weight) {
                Id = _id;
                Weight = _weight;
            }

            public UniTask Run(ILoadContext _context, CancellationToken _token) => UniTask.CompletedTask;
        }

        // Waits for cancellation and then throws a different exception, like a task whose cleanup fails.
        private sealed class ThrowOnCancelTask : ILoadTask {
            public string Id { get; }
            public string SystemId => "Sys";
            public float Weight => 1f;

            public ThrowOnCancelTask(string _id) {
                Id = _id;
            }

            public async UniTask Run(ILoadContext _context, CancellationToken _token) {
                await UniTask.WaitUntilCanceled(_token);
                throw new InvalidOperationException("cleanup failed");
            }
        }

        // Returns normally when the token is cancelled, like a polling loop that just exits.
        private sealed class QuietOnCancelTask : ILoadTask {
            public string Id { get; }
            public string SystemId => "Sys";
            public float Weight => 1f;
            public int StartedCount { get; private set; }

            public QuietOnCancelTask(string _id) {
                Id = _id;
            }

            public async UniTask Run(ILoadContext _context, CancellationToken _token) {
                StartedCount++;
                await UniTask.WaitUntilCanceled(_token);
            }
        }

        private int m_mainThreadId;

        [SetUp]
        public void SetUp() {
            m_mainThreadId = Thread.CurrentThread.ManagedThreadId;
        }

        // ==================== METHODS ====================
        private static LoadOperation Op(params LoadPhase[] _phases) {
            return new LoadOperation(_phases);
        }

        private static LoadPhase Phase(string _name, params ILoadTask[] _tasks) {
            return new LoadPhase(_name, _tasks);
        }

        private static void ExpectGameFlowErrors(int _count) {
            for (int _i = 0; _i < _count; _i++) {
                LogAssert.Expect(LogType.Error, new Regex("A subscriber of LoadOperation"));
            }
        }

        // =================================================
        #region Task failure
        [UnityTest]
        public IEnumerator TaskThrows_PhaseCancelled_StatusFailed() => UniTask.ToCoroutine(async () => {
            FakeTask _a = new FakeTask("a");
            FakeTask _b = new FakeTask("b");
            LoadOperation _op = Op(Phase("one", _a, _b));
            LoadFailure _event = null;
            _op.Failed += _failure => _event = _failure;
            InvalidOperationException _error = new InvalidOperationException("boom");

            UniTask<LoadStatus> _run = _op.RunAsync();
            await UniTask.Yield();
            _b.Fail(_error);

            Assert.AreEqual(LoadStatus.Failed, await _run);
            Assert.IsTrue(_a.WasCancelled);
            Assert.AreEqual(LoadStatus.Failed, _op.Status);
            Assert.IsNotNull(_op.Failure);
            Assert.AreEqual("b", _op.Failure.TaskName);
            Assert.AreEqual(0, _op.Failure.PhaseIndex);
            Assert.AreEqual("one", _op.Failure.PhaseName);
            Assert.AreSame(_error, _op.Failure.Exception);
            Assert.AreSame(_op.Failure, _event);
        });

        [UnityTest]
        public IEnumerator TaskThrows_LaterPhasesNotStarted() => UniTask.ToCoroutine(async () => {
            FakeTask _a = new FakeTask("a");
            FakeTask _c = new FakeTask("c");
            LoadOperation _op = Op(Phase("one", _a), Phase("two", _c));
            int _phasesStarted = 0;
            _op.PhaseStarted += (_i, _n) => _phasesStarted++;

            UniTask<LoadStatus> _run = _op.RunAsync();
            await UniTask.Yield();
            _a.Fail(new Exception("boom"));

            Assert.AreEqual(LoadStatus.Failed, await _run);
            await TestWait.Frames();
            Assert.AreEqual(0, _c.StartedCount);
            Assert.AreEqual(1, _phasesStarted);
        });

        [UnityTest]
        public IEnumerator TaskThrowsCancellation_ExternalNotCancelled_IsFailure() => UniTask.ToCoroutine(async () => {
            FakeTask _a = new FakeTask("a");
            FakeTask _b = new FakeTask("b");
            LoadOperation _op = Op(Phase("one", _a, _b));

            UniTask<LoadStatus> _run = _op.RunAsync();
            await UniTask.Yield();
            _b.Fail(new OperationCanceledException());

            Assert.AreEqual(LoadStatus.Failed, await _run);
            Assert.AreEqual("b", _op.Failure.TaskName);
        });

        [UnityTest]
        public IEnumerator SiblingCancellation_NotAFailureNorWarning() => UniTask.ToCoroutine(async () => {
            FakeTask _a = new FakeTask("a");
            FakeTask _b = new FakeTask("b");
            LoadOperation _op = Op(Phase("one", _a, _b));

            UniTask<LoadStatus> _run = _op.RunAsync();
            await UniTask.Yield();
            _b.Fail(new Exception("boom"));

            Assert.AreEqual(LoadStatus.Failed, await _run);
            Assert.AreEqual("b", _op.Failure.TaskName);
            Assert.IsTrue(_a.WasCancelled);
            LogAssert.NoUnexpectedReceived();
        });

        [UnityTest]
        public IEnumerator AdditionalExceptions_LoggedAsWarning_FirstKept() => UniTask.ToCoroutine(async () => {
            FakeTask _a = new FakeTask("a");
            ThrowOnCancelTask _b = new ThrowOnCancelTask("b");
            LoadOperation _op = Op(Phase("one", _a, _b));
            Exception _first = new Exception("first");
            LogAssert.Expect(LogType.Warning, new Regex("GameFlow"));

            UniTask<LoadStatus> _run = _op.RunAsync();
            await UniTask.Yield();
            _a.Fail(_first);

            Assert.AreEqual(LoadStatus.Failed, await _run);
            Assert.AreEqual("a", _op.Failure.TaskName);
            Assert.AreSame(_first, _op.Failure.Exception);
        });

        [UnityTest]
        public IEnumerator Failure_NeverThrowsOutOfRunAsync() => UniTask.ToCoroutine(async () => {
            FakeTask _a = new FakeTask("a");
            LoadOperation _op = Op(Phase("one", _a));

            UniTask<LoadStatus> _run = _op.RunAsync();
            await UniTask.Yield();
            _a.Fail(new Exception("boom"));

            LoadStatus _status = LoadStatus.NotStarted;
            try {
                _status = await _run;
            } catch (Exception _exception) {
                Assert.Fail("RunAsync threw: " + _exception.Message);
            }
            Assert.AreEqual(LoadStatus.Failed, _status);
        });
        #endregion

        // =================================================
        #region Retry
        [UnityTest]
        public IEnumerator Retry_RerunsOnlyUnfinishedTasks() => UniTask.ToCoroutine(async () => {
            FakeTask _a = new FakeTask("a");
            FakeTask _b = new FakeTask("b");
            FakeTask _c = new FakeTask("c");
            LoadOperation _op = Op(Phase("one", _a, _b, _c));

            UniTask<LoadStatus> _run = _op.RunAsync();
            await UniTask.Yield();
            _a.Complete();
            _b.Fail(new Exception("boom"));
            Assert.AreEqual(LoadStatus.Failed, await _run);
            Assert.IsTrue(_c.WasCancelled);

            UniTask<LoadStatus> _retry = _op.RetryAsync();
            await UniTask.Yield();
            Assert.AreEqual(LoadStatus.Running, _op.Status);
            Assert.AreEqual(1, _a.StartedCount);
            Assert.AreEqual(2, _b.StartedCount);
            Assert.AreEqual(2, _c.StartedCount);

            _b.Complete();
            _c.Complete();
            Assert.AreEqual(LoadStatus.Completed, await _retry);
        });

        [UnityTest]
        public IEnumerator Retry_ContinuesWithNextPhases_Completes() => UniTask.ToCoroutine(async () => {
            FakeTask _a = new FakeTask("a");
            FakeTask _b = new FakeTask("b");
            FakeTask _c = new FakeTask("c");
            LoadOperation _op = Op(Phase("one", _a), Phase("two", _b), Phase("three", _c));
            List<string> _completed = new List<string>();
            _op.PhaseCompleted += (_i, _n) => _completed.Add(_n);

            UniTask<LoadStatus> _run = _op.RunAsync();
            await UniTask.Yield();
            _a.Complete();
            await TestWait.Until(() => _b.StartedCount == 1);
            _b.Fail(new Exception("boom"));
            Assert.AreEqual(LoadStatus.Failed, await _run);
            Assert.AreEqual(1, _op.Failure.PhaseIndex);

            UniTask<LoadStatus> _retry = _op.RetryAsync();
            await TestWait.Until(() => _b.StartedCount == 2);
            _b.Complete();
            await TestWait.Until(() => _c.StartedCount == 1);
            Assert.AreEqual(1, _a.StartedCount);
            _c.Complete();

            Assert.AreEqual(LoadStatus.Completed, await _retry);
            Assert.AreEqual(1f, _op.Progress);
            CollectionAssert.AreEqual(new[] { "one", "two", "three" }, _completed);
        });

        [UnityTest]
        public IEnumerator Retry_KeepsProgressMonotonic() => UniTask.ToCoroutine(async () => {
            FakeTask _a = new FakeTask("a");
            FakeTask _b = new FakeTask("b");
            LoadOperation _op = Op(Phase("one", _a, _b));

            UniTask<LoadStatus> _run = _op.RunAsync();
            await UniTask.Yield();
            _b.Report(0.6f);
            _a.Complete();
            Assert.AreEqual(0.8f, _op.Progress, 0.0001f);
            _b.Fail(new Exception("boom"));
            Assert.AreEqual(LoadStatus.Failed, await _run);

            Assert.AreEqual(0.8f, _op.Progress, 0.0001f);
            Assert.IsTrue(_op.TryGetTaskProgress("a", out float _aProgress));
            Assert.AreEqual(1f, _aProgress);
            Assert.IsTrue(_op.TryGetTaskProgress("b", out float _bProgress));
            Assert.AreEqual(0.6f, _bProgress, 0.0001f);

            UniTask<LoadStatus> _retry = _op.RetryAsync();
            await TestWait.Until(() => _b.StartedCount == 2);
            Assert.AreEqual(0.8f, _op.Progress, 0.0001f);
            _b.Report(0.2f);
            Assert.AreEqual(0.8f, _op.Progress, 0.0001f);
            _b.Report(0.9f);
            Assert.AreEqual(0.95f, _op.Progress, 0.0001f);

            _b.Complete();
            Assert.AreEqual(LoadStatus.Completed, await _retry);
            Assert.AreEqual(1f, _op.Progress);
        });

        [UnityTest]
        public IEnumerator Retry_RerunsTaskThatReturnedNormallyAfterCancellation() => UniTask.ToCoroutine(async () => {
            QuietOnCancelTask _a = new QuietOnCancelTask("a");
            FakeTask _b = new FakeTask("b");
            LoadOperation _op = Op(Phase("one", _a, _b));

            UniTask<LoadStatus> _run = _op.RunAsync();
            await UniTask.Yield();
            _b.Fail(new Exception("boom"));
            Assert.AreEqual(LoadStatus.Failed, await _run);

            UniTask<LoadStatus> _retry = _op.RetryAsync();
            await TestWait.Until(() => _b.StartedCount == 2);
            Assert.AreEqual(2, _a.StartedCount);
            Assert.IsTrue(_op.TryGetTaskProgress("a", out float _progress));
            Assert.Less(_progress, 1f);

            _b.Fail(new Exception("again"));
            Assert.AreEqual(LoadStatus.Failed, await _retry);
        });

        [UnityTest]
        public IEnumerator Retry_FromThreadPool_EventsOnMainThread() => UniTask.ToCoroutine(async () => {
            FakeTask _a = new FakeTask("a");
            LoadOperation _op = Op(Phase("one", _a));
            List<int> _threads = new List<int>();
            _op.PhaseStarted += (_i, _n) => _threads.Add(Thread.CurrentThread.ManagedThreadId);
            _op.PhaseCompleted += (_i, _n) => _threads.Add(Thread.CurrentThread.ManagedThreadId);
            _op.Completed += () => _threads.Add(Thread.CurrentThread.ManagedThreadId);
            _op.TextKeyChanged += (_i, _k) => _threads.Add(Thread.CurrentThread.ManagedThreadId);

            UniTask<LoadStatus> _run = _op.RunAsync();
            await UniTask.Yield();
            _a.Fail(new Exception("boom"));
            Assert.AreEqual(LoadStatus.Failed, await _run);
            _threads.Clear();

            UniTask<LoadStatus> _retry = default;
            await UniTask.RunOnThreadPool(() => {
                _retry = _op.RetryAsync();
            });
            await TestWait.Until(() => _a.StartedCount == 2);

            await UniTask.RunOnThreadPool(() => {
                _a.SetText("k.pool");
            });
            await TestWait.Until(() => _threads.Count >= 2);
            _a.Complete();
            Assert.AreEqual(LoadStatus.Completed, await _retry);
            await TestWait.Frames();

            Assert.GreaterOrEqual(_threads.Count, 4);
            foreach (int _thread in _threads) {
                Assert.AreEqual(m_mainThreadId, _thread);
            }
        });

        [UnityTest]
        public IEnumerator Retry_WhenNotFailed_Throws() => UniTask.ToCoroutine(async () => {
            FakeTask _a = new FakeTask("a");
            LoadOperation _op = Op(Phase("one", _a));

            Assert.Throws<InvalidOperationException>(() => _op.RetryAsync());

            UniTask<LoadStatus> _run = _op.RunAsync();
            await UniTask.Yield();
            Assert.Throws<InvalidOperationException>(() => _op.RetryAsync());

            _a.Complete();
            Assert.AreEqual(LoadStatus.Completed, await _run);
            Assert.Throws<InvalidOperationException>(() => _op.RetryAsync());
        });

        [UnityTest]
        public IEnumerator Retry_WhileRetrying_Throws() => UniTask.ToCoroutine(async () => {
            FakeTask _a = new FakeTask("a");
            LoadOperation _op = Op(Phase("one", _a));

            UniTask<LoadStatus> _run = _op.RunAsync();
            await UniTask.Yield();
            _a.Fail(new Exception("boom"));
            await _run;

            UniTask<LoadStatus> _retry = _op.RetryAsync();
            Assert.Throws<InvalidOperationException>(() => _op.RetryAsync());
            Assert.Throws<InvalidOperationException>(() => _op.RunAsync());

            await TestWait.Until(() => _a.StartedCount == 2);
            _a.Complete();
            Assert.AreEqual(LoadStatus.Completed, await _retry);
        });

        [UnityTest]
        public IEnumerator Retry_CanFailAgainAndRetryAgain() => UniTask.ToCoroutine(async () => {
            FakeTask _a = new FakeTask("a");
            LoadOperation _op = Op(Phase("one", _a));
            int _failedEvents = 0;
            _op.Failed += _ => _failedEvents++;

            UniTask<LoadStatus> _run = _op.RunAsync();
            await UniTask.Yield();
            _a.Fail(new Exception("first"));
            Assert.AreEqual(LoadStatus.Failed, await _run);

            UniTask<LoadStatus> _retry = _op.RetryAsync();
            await TestWait.Until(() => _a.StartedCount == 2);
            _a.Fail(new Exception("second"));
            Assert.AreEqual(LoadStatus.Failed, await _retry);
            Assert.AreEqual("second", _op.Failure.Exception.Message);

            UniTask<LoadStatus> _retry2 = _op.RetryAsync();
            await TestWait.Until(() => _a.StartedCount == 3);
            _a.Complete();
            Assert.AreEqual(LoadStatus.Completed, await _retry2);
            Assert.AreEqual(2, _failedEvents);
        });
        #endregion

        // =================================================
        #region Cancellation
        [UnityTest]
        public IEnumerator ExternalCancel_StatusCancelled_NoFailedEvent() => UniTask.ToCoroutine(async () => {
            FakeTask _a = new FakeTask("a");
            LoadOperation _op = Op(Phase("one", _a));
            int _failedEvents = 0;
            _op.Failed += _ => _failedEvents++;
            CancellationTokenSource _cts = new CancellationTokenSource();

            UniTask<LoadStatus> _run = _op.RunAsync(_cts.Token);
            await UniTask.Yield();
            _cts.Cancel();

            Assert.AreEqual(LoadStatus.Cancelled, await _run);
            Assert.AreEqual(LoadStatus.Cancelled, _op.Status);
            Assert.IsTrue(_a.WasCancelled);
            Assert.IsNull(_op.Failure);
            Assert.AreEqual(0, _failedEvents);
            Assert.Throws<InvalidOperationException>(() => _op.RetryAsync());
            _cts.Dispose();
        });
        #endregion

        // =================================================
        #region Deferred failures
        [UnityTest]
        public IEnumerator DeferredDuplicateId_Fails() => UniTask.ToCoroutine(async () => {
            LogAssert.Expect(LogType.Error, new Regex("Loading failed in"));
            FakeTask _a = new FakeTask("a");
            FakeTask _dup = new FakeTask("a");
            LoadOperation _op = Op(Phase("first", _a), LoadPhase.Deferred("late", () => new ILoadTask[] { _dup }));

            UniTask<LoadStatus> _run = _op.RunAsync();
            await UniTask.Yield();
            _a.Complete();

            Assert.AreEqual(LoadStatus.Failed, await _run);
            Assert.IsNull(_op.Failure.TaskName);
            Assert.AreEqual(1, _op.Failure.PhaseIndex);
            Assert.AreEqual("late", _op.Failure.PhaseName);
            Assert.IsInstanceOf<ArgumentException>(_op.Failure.Exception);
            Assert.AreEqual(0, _dup.StartedCount);
        });

        [UnityTest]
        public IEnumerator DeferredDuplicateWithinResolvedSet_Fails_NothingRegistered() => UniTask.ToCoroutine(async () => {
            LogAssert.Expect(LogType.Error, new Regex("Loading failed in"));
            FakeTask _x1 = new FakeTask("x");
            FakeTask _y = new FakeTask("y");
            FakeTask _x2 = new FakeTask("x");
            LoadOperation _op = Op(LoadPhase.Deferred("late", () => new ILoadTask[] { _x1, _y, _x2 }));

            Assert.AreEqual(LoadStatus.Failed, await _op.RunAsync());
            Assert.IsNull(_op.Failure.TaskName);
            Assert.AreEqual("late", _op.Failure.PhaseName);
            Assert.IsFalse(_op.TryGetTaskProgress("x", out _));
            Assert.IsFalse(_op.TryGetTaskProgress("y", out _));
            Assert.AreEqual(0, _x1.StartedCount);
        });

        [UnityTest]
        public IEnumerator DeferredInvalidTask_Fails_NothingRegistered() => UniTask.ToCoroutine(async () => {
            LogAssert.Expect(LogType.Error, new Regex("Loading failed in"));
            FakeTask _x = new FakeTask("x");
            LoadOperation _op = Op(LoadPhase.Deferred("late", () => new ILoadTask[] { _x, new BadTask("bad", -1f) }));

            Assert.AreEqual(LoadStatus.Failed, await _op.RunAsync());
            Assert.IsNull(_op.Failure.TaskName);
            Assert.AreEqual(0, _op.Failure.PhaseIndex);
            Assert.IsInstanceOf<ArgumentException>(_op.Failure.Exception);
            Assert.IsFalse(_op.TryGetTaskProgress("x", out _));
            Assert.AreEqual(0, _x.StartedCount);
        });

        [UnityTest]
        public IEnumerator DeferredResolveThrows_Fails() => UniTask.ToCoroutine(async () => {
            LogAssert.Expect(LogType.Error, new Regex("Loading failed in"));
            FakeTask _a = new FakeTask("a");
            InvalidOperationException _error = new InvalidOperationException("resolver");
            LoadOperation _op = Op(Phase("first", _a), LoadPhase.Deferred("late", () => throw _error));

            UniTask<LoadStatus> _run = _op.RunAsync();
            await UniTask.Yield();
            _a.Complete();

            Assert.AreEqual(LoadStatus.Failed, await _run);
            Assert.IsNull(_op.Failure.TaskName);
            Assert.AreEqual(1, _op.Failure.PhaseIndex);
            Assert.AreEqual("late", _op.Failure.PhaseName);
            Assert.AreSame(_error, _op.Failure.Exception);
        });

        [UnityTest]
        public IEnumerator Retry_AfterDeferredResolveFailure_ResolvesAgain() => UniTask.ToCoroutine(async () => {
            LogAssert.Expect(LogType.Error, new Regex("Loading failed in"));
            FakeTask _a = new FakeTask("a");
            FakeTask _x = new FakeTask("x");
            int _calls = 0;
            LoadOperation _op = Op(Phase("first", _a), LoadPhase.Deferred("late", () => {
                _calls++;
                if (_calls == 1) {
                    throw new Exception("not yet");
                }
                return new ILoadTask[] { _x };
            }));

            UniTask<LoadStatus> _run = _op.RunAsync();
            await UniTask.Yield();
            _a.Complete();
            Assert.AreEqual(LoadStatus.Failed, await _run);

            UniTask<LoadStatus> _retry = _op.RetryAsync();
            await TestWait.Until(() => _x.StartedCount == 1);
            Assert.AreEqual(2, _calls);
            Assert.AreEqual(1, _a.StartedCount);

            _x.Complete();
            Assert.AreEqual(LoadStatus.Completed, await _retry);
        });

        [UnityTest]
        public IEnumerator Retry_AfterResolvedDeferredTaskFails_DoesNotResolveAgain() => UniTask.ToCoroutine(async () => {
            FakeTask _x = new FakeTask("x");
            int _calls = 0;
            LoadOperation _op = Op(LoadPhase.Deferred("late", () => {
                _calls++;
                return new ILoadTask[] { _x };
            }));

            UniTask<LoadStatus> _run = _op.RunAsync();
            await UniTask.Yield();
            _x.Fail(new Exception("boom"));
            Assert.AreEqual(LoadStatus.Failed, await _run);
            Assert.AreEqual("x", _op.Failure.TaskName);

            UniTask<LoadStatus> _retry = _op.RetryAsync();
            await TestWait.Until(() => _x.StartedCount == 2);
            Assert.AreEqual(1, _calls);
            _x.Complete();
            Assert.AreEqual(LoadStatus.Completed, await _retry);
        });
        #endregion

        // =================================================
        #region Subscriber exceptions
        [UnityTest]
        public IEnumerator SubscriberThrows_LoggedAndStatusUnchanged() => UniTask.ToCoroutine(async () => {
            FakeTask _a = new FakeTask("a");
            LoadOperation _op = Op(Phase("one", _a));
            int _secondSubscriber = 0;
            _op.Started += () => throw new Exception("started");
            _op.PhaseStarted += (_i, _n) => throw new Exception("phase started");
            _op.PhaseStarted += (_i, _n) => _secondSubscriber++;
            _op.PhaseCompleted += (_i, _n) => throw new Exception("phase completed");
            _op.TextKeyChanged += (_i, _k) => throw new Exception("text");
            _op.Completed += () => throw new Exception("completed");
            ExpectGameFlowErrors(5);

            UniTask<LoadStatus> _run = _op.RunAsync();
            await UniTask.Yield();
            _a.SetText("k");
            _a.Complete();

            Assert.AreEqual(LoadStatus.Completed, await _run);
            Assert.AreEqual(LoadStatus.Completed, _op.Status);
            Assert.AreEqual(1, _secondSubscriber);
        });

        [UnityTest]
        public IEnumerator WaitingAndFailedSubscribersThrow_LoggedAndStatusUnchanged() => UniTask.ToCoroutine(async () => {
            FakeTask _a = new FakeTask("a");
            LoadOperation _waiting = new LoadOperation(new[] { Phase("one", _a) }, new LoadOptions { WaitForContinue = true });
            _waiting.WaitingForContinue += () => throw new Exception("waiting");
            ExpectGameFlowErrors(1);

            UniTask<LoadStatus> _run = _waiting.RunAsync();
            await UniTask.Yield();
            _a.Complete();
            await TestWait.Until(() => _waiting.Status == LoadStatus.WaitingForContinue);
            _waiting.Continue();
            Assert.AreEqual(LoadStatus.Completed, await _run);

            FakeTask _b = new FakeTask("b");
            LoadOperation _failing = Op(Phase("one", _b));
            _failing.Failed += _ => throw new Exception("failed");
            // Expected in the order they are logged: the failure, then its subscriber.
            LogAssert.Expect(LogType.Error, new Regex("Loading failed in"));
            ExpectGameFlowErrors(1);

            UniTask<LoadStatus> _run2 = _failing.RunAsync();
            await UniTask.Yield();
            _b.Fail(new Exception("boom"), false);
            Assert.AreEqual(LoadStatus.Failed, await _run2);
            Assert.AreEqual(LoadStatus.Failed, _failing.Status);
        });
        #endregion

        // =================================================
        #region Context after end
        [UnityTest]
        public IEnumerator ContextCalls_AfterTaskCompleted_AreIgnored() => UniTask.ToCoroutine(async () => {
            FakeTask _a = new FakeTask("a");
            FakeTask _b = new FakeTask("b");
            LoadOperation _op = Op(Phase("one", _a), Phase("two", _b));
            List<string> _keys = new List<string>();
            _op.TextKeyChanged += (_id, _key) => _keys.Add(_key);

            UniTask<LoadStatus> _run = _op.RunAsync();
            await UniTask.Yield();
            _a.SetText("a.1");
            _a.Complete();
            await TestWait.Until(() => _b.StartedCount == 1);

            _a.SetText("a.late");
            await TestWait.Frames();

            CollectionAssert.AreEqual(new[] { "a.1" }, _keys);
            Assert.AreEqual("a.1", _op.GetTaskTextKey("a"));
            Assert.AreEqual("a.1", _op.CurrentTextKey);

            _b.Complete();
            await _run;
        });

        [UnityTest]
        public IEnumerator ContextCalls_AfterFailureAndCompletion_NoTextKeyEvents() => UniTask.ToCoroutine(async () => {
            FakeTask _a = new FakeTask("a");
            FakeTask _b = new FakeTask("b");
            LoadOperation _failing = Op(Phase("one", _a, _b));
            int _events = 0;
            _failing.TextKeyChanged += (_id, _key) => _events++;

            UniTask<LoadStatus> _run = _failing.RunAsync();
            await UniTask.Yield();
            _b.Fail(new Exception("boom"));
            Assert.AreEqual(LoadStatus.Failed, await _run);

            _a.SetText("after.fail");
            _b.SetText("after.fail");
            await TestWait.Frames();
            Assert.AreEqual(0, _events);
            Assert.IsNull(_failing.CurrentTextKey);

            FakeTask _c = new FakeTask("c");
            LoadOperation _done = Op(Phase("one", _c));
            _done.TextKeyChanged += (_id, _key) => _events++;
            UniTask<LoadStatus> _run2 = _done.RunAsync();
            await UniTask.Yield();
            _c.Complete();
            Assert.AreEqual(LoadStatus.Completed, await _run2);

            _c.SetText("after.complete");
            await TestWait.Frames();
            Assert.AreEqual(0, _events);
        });

        [UnityTest]
        public IEnumerator ContextFromCancelledRun_IgnoredAfterRetryStarts() => UniTask.ToCoroutine(async () => {
            FakeTask _a = new FakeTask("a");
            FakeTask _b = new FakeTask("b");
            LoadOperation _op = Op(Phase("one", _a, _b));
            List<string> _keys = new List<string>();
            _op.TextKeyChanged += (_id, _key) => _keys.Add(_key);

            UniTask<LoadStatus> _run = _op.RunAsync();
            await UniTask.Yield();
            ILoadContext _oldContext = _a.Context;
            _b.Fail(new Exception("boom"));
            await _run;

            UniTask<LoadStatus> _retry = _op.RetryAsync();
            await TestWait.Until(() => _a.StartedCount == 2);
            _oldContext.SetTextKey("stale");
            _oldContext.Report(0.9f);
            await TestWait.Frames();
            CollectionAssert.IsEmpty(_keys);
            Assert.IsTrue(_op.TryGetTaskProgress("a", out float _progress));
            Assert.AreEqual(0f, _progress);

            _a.Complete();
            _b.Complete();
            await _retry;
        });
        #endregion
    }
}
