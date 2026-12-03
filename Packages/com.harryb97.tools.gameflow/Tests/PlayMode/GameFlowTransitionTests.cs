using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HarryTools.GameFlow.Tests {
    public class GameFlowTransitionTests {
        // ==================== VARIABLES ===================
        private List<string> m_log;
        private GameFlow m_flow;
        private StateA m_a;
        private StateB m_b;
        private StateP m_p;
        private StateQ m_q;
        private float m_timeScale;

        [SetUp]
        public void SetUp() {
            m_timeScale = Time.timeScale;
            m_log = new List<string>();
            m_flow = new GameFlow();
            m_a = new StateA(m_log);
            m_b = new StateB(m_log);
            m_p = new StateP(m_log);
            m_q = new StateQ(m_log);
            m_flow.Register(m_a);
            m_flow.Register(m_b);
            m_flow.Register(m_p);
            m_flow.Register(m_q);
        }

        [TearDown]
        public void TearDown() {
            Time.timeScale = m_timeScale;
            m_flow.Dispose();
        }

        // ==================== METHODS ====================
        private static void ExpectWarnings(int _count) {
            for (int _i = 0; _i < _count; _i++) {
                LogAssert.Expect(LogType.Warning, new Regex("GameFlow"));
            }
        }

        private static void ExpectErrors(int _count) {
            for (int _i = 0; _i < _count; _i++) {
                LogAssert.Expect(LogType.Error, new Regex("GameFlow"));
            }
        }

        private static TransitionPlan Plan(string _screenKey, params LoadPhase[] _phases) {
            TransitionPlan _plan = new TransitionPlan { ScreenKey = _screenKey };
            _plan.Phases.AddRange(_phases);
            return _plan;
        }

        private static void AssertStack(GameFlow _flow, params GameState[] _expected) {
            CollectionAssert.AreEqual(_expected, _flow.Stack.ToArray());
        }

        private async UniTask BuildStackAP() {
            await m_flow.GoTo<StateA>();
            await m_flow.GoTo<StateP>();
            m_log.Clear();
        }

        // =================================================
        #region Exit phases
        [UnityTest]
        public IEnumerator ExitTasks_RunInsideTransition_TopToBottom() => UniTask.ToCoroutine(async () => {
            FakeTask _exitA = new FakeTask("exitA");
            FakeTask _exitP = new FakeTask("exitP");
            FakeTask _declared = new FakeTask("declared");
            m_a.ExitTasks.Add(_exitA);
            m_p.ExitTasks.Add(_exitP);
            m_flow.DefineEnter<StateB>(_r => Plan("s", new LoadPhase("load", _declared)));
            await BuildStackAP();

            List<string> _events = new List<string>();
            LoadOperation _operation = null;
            m_flow.TransitionStarted += _t => {
                _operation = _t.Operation;
                _t.Operation.PhaseStarted += (_i, _n) => _events.Add("start:" + _n);
                _t.Operation.PhaseCompleted += (_i, _n) => _events.Add("done:" + _n);
            };

            UniTask<TransitionOutcome> _go = m_flow.GoTo<StateB>();
            await TestWait.Frames(3);

            Assert.AreEqual(1, _exitP.StartedCount);
            Assert.AreEqual(0, _exitA.StartedCount);
            Assert.AreEqual("Exit/StateP", _operation.PhaseName);
            AssertStack(m_flow, m_a, m_p);

            _exitP.Complete();
            await TestWait.Frames(3);

            AssertStack(m_flow, m_a);
            CollectionAssert.AreEqual(new[] { "P.Exit" }, m_log);
            Assert.AreEqual(1, _exitA.StartedCount);
            Assert.Greater(_operation.Progress, 0.3f);
            Assert.Less(_operation.Progress, 0.4f);

            _exitA.Complete();
            await TestWait.Frames(3);

            AssertStack(m_flow);
            Assert.AreEqual(1, _declared.StartedCount);
            Assert.IsEmpty(m_log.Where(_l => _l == "B.Enter"));

            _declared.Complete();
            Assert.AreEqual(TransitionOutcome.Completed, await _go);

            CollectionAssert.AreEqual(new[] { "P.Exit", "A.Exit", "B.Enter" }, m_log);
            CollectionAssert.AreEqual(new[] {
                "start:Exit/StateP", "done:Exit/StateP",
                "start:Exit/StateA", "done:Exit/StateA",
                "start:load", "done:load"
            }, _events);
            AssertStack(m_flow, m_b);
        });

        [UnityTest]
        public IEnumerator ExitPhase_WithoutTasks_StillExitsInOrder() => UniTask.ToCoroutine(async () => {
            await BuildStackAP();
            List<string> _phases = new List<string>();
            m_flow.TransitionStarted += _t => _t.Operation.PhaseCompleted += (_i, _n) => _phases.Add(_n);

            Assert.AreEqual(TransitionOutcome.Completed, await m_flow.GoTo<StateB>());

            CollectionAssert.AreEqual(new[] { "Exit/StateP", "Exit/StateA" }, _phases);
            CollectionAssert.AreEqual(new[] { "P.Exit", "A.Exit", "B.Enter" }, m_log);
        });

        [UnityTest]
        public IEnumerator Close_ExitsOnlyClosingState_PushExitsNone() => UniTask.ToCoroutine(async () => {
            FakeTask _exitA = new FakeTask("exitA");
            FakeTask _exitP = new FakeTask("exitP");
            m_a.ExitTasks.Add(_exitA);
            m_p.ExitTasks.Add(_exitP);
            List<string> _phases = new List<string>();
            m_flow.TransitionStarted += _t => _t.Operation.PhaseStarted += (_i, _n) => _phases.Add(_n);
            await m_flow.GoTo<StateA>();
            Assert.AreEqual(TransitionOutcome.Completed, await m_flow.GoTo<StateP>());
            CollectionAssert.IsEmpty(_phases.Where(_n => _n.StartsWith("Exit/")));
            m_log.Clear();

            UniTask<TransitionOutcome> _close = m_flow.Close();
            await TestWait.Frames(3);
            AssertStack(m_flow, m_a, m_p);
            _exitP.Complete();

            Assert.AreEqual(TransitionOutcome.Completed, await _close);
            CollectionAssert.AreEqual(new[] { "Exit/StateP" }, _phases.Where(_n => _n.StartsWith("Exit/")).ToArray());
            Assert.AreEqual(0, _exitA.StartedCount);
            CollectionAssert.AreEqual(new[] { "P.Exit", "A.Uncovered" }, m_log);
            AssertStack(m_flow, m_a);
        });

        [UnityTest]
        public IEnumerator ReplaceToStateInStack_ExitsItAndReenters() => UniTask.ToCoroutine(async () => {
            await BuildStackAP();
            List<string> _phases = new List<string>();
            m_flow.TransitionStarted += _t => _t.Operation.PhaseCompleted += (_i, _n) => _phases.Add(_n);

            Assert.AreEqual(TransitionOutcome.Completed, await m_flow.GoTo<StateA>());

            CollectionAssert.AreEqual(new[] { "Exit/StateP", "Exit/StateA" }, _phases);
            CollectionAssert.AreEqual(new[] { "P.Exit", "A.Exit", "A.Enter" }, m_log);
            AssertStack(m_flow, m_a);
        });

        [UnityTest]
        public IEnumerator ExitTask_Fails_StopsTransition() => UniTask.ToCoroutine(async () => {
            FakeTask _exitA = new FakeTask("exitA");
            InvalidOperationException _error = new InvalidOperationException("exit failed");
            m_a.ExitTasks.Add(_exitA);
            await m_flow.GoTo<StateA>();
            m_log.Clear();
            LoadFailure _failure = null;
            m_flow.TransitionFailed += (_t, _f) => _failure = _f;

            UniTask<TransitionOutcome> _go = m_flow.GoTo<StateB>();
            await TestWait.Frames(3);
            _exitA.Fail(_error);

            Assert.AreEqual(TransitionOutcome.Failed, await _go);
            Assert.AreSame(_error, _failure.Exception);
            Assert.AreEqual("exitA", _failure.TaskId);
            CollectionAssert.IsEmpty(m_log);
            AssertStack(m_flow, m_a);
            Assert.IsFalse(m_flow.IsTransitioning);
        });

        [UnityTest]
        public IEnumerator FailedAfterExit_StackHoldsOnlyNonExiting() => UniTask.ToCoroutine(async () => {
            FakeTask _replaceTask = new FakeTask("replace");
            FakeTask _pushTask = new FakeTask("push");
            m_flow.DefineEnter<StateB>(_r => Plan("s", new LoadPhase("load", _replaceTask)));
            m_flow.DefineEnter<StateP>(_r => Plan("s", new LoadPhase("load", _pushTask)));
            await m_flow.GoTo<StateA>();
            m_log.Clear();

            UniTask<TransitionOutcome> _replace = m_flow.GoTo<StateB>();
            await TestWait.Frames(3);
            _replaceTask.Fail(new Exception("replace"));
            Assert.AreEqual(TransitionOutcome.Failed, await _replace);
            AssertStack(m_flow);
            CollectionAssert.AreEqual(new[] { "A.Exit" }, m_log);

            await m_flow.GoTo<StateA>();
            m_log.Clear();
            UniTask<TransitionOutcome> _push = m_flow.GoTo<StateP>();
            await TestWait.Frames(3);
            _pushTask.Fail(new Exception("push"));
            Assert.AreEqual(TransitionOutcome.Failed, await _push);
            AssertStack(m_flow, m_a);
            CollectionAssert.IsEmpty(m_log);
        });

        [UnityTest]
        public IEnumerator FailedDuringExit_ExitedStatesRemoved() => UniTask.ToCoroutine(async () => {
            FakeTask _exitA = new FakeTask("exitA");
            m_a.ExitTasks.Add(_exitA);
            await BuildStackAP();

            UniTask<TransitionOutcome> _go = m_flow.GoTo<StateB>();
            await TestWait.Frames(3);
            Assert.AreEqual(1, _exitA.StartedCount);
            _exitA.Fail(new Exception("exit"));

            Assert.AreEqual(TransitionOutcome.Failed, await _go);
            AssertStack(m_flow, m_a);
            CollectionAssert.AreEqual(new[] { "P.Exit" }, m_log);
        });
        #endregion

        // =================================================
        #region Retry
        [UnityTest]
        public IEnumerator Retry_ResumesAndEnters() => UniTask.ToCoroutine(async () => {
            FakeTask _task = new FakeTask("t");
            m_flow.DefineEnter<StateB>(_r => Plan("s", new LoadPhase("load", _task)));
            await m_flow.GoTo<StateA>();
            int _started = 0;
            int _completed = 0;
            m_flow.TransitionStarted += _t => _started++;
            m_flow.TransitionCompleted += _t => _completed++;

            UniTask<TransitionOutcome> _go = m_flow.GoTo<StateB>("payload");
            await TestWait.Frames(3);
            _task.Fail(new Exception("first"));
            Assert.AreEqual(TransitionOutcome.Failed, await _go);
            Transition _failed = m_flow.Current;

            UniTask<TransitionOutcome> _retry = m_flow.Retry();
            await TestWait.Frames(3);
            Assert.IsTrue(m_flow.IsTransitioning);
            Assert.AreSame(_failed, m_flow.Current);
            Assert.AreEqual(2, _task.StartedCount);
            _task.Complete();

            Assert.AreEqual(TransitionOutcome.Completed, await _retry);
            AssertStack(m_flow, m_b);
            Assert.AreEqual("payload", m_b.LastPayload);
            Assert.AreEqual(1, _started);
            Assert.AreEqual(1, _completed);
            Assert.IsNull(m_flow.Current);
        });

        [UnityTest]
        public IEnumerator Retry_AfterExitFailure_ContinuesRemainingExits() => UniTask.ToCoroutine(async () => {
            FakeTask _exitA = new FakeTask("exitA");
            m_a.ExitTasks.Add(_exitA);
            await BuildStackAP();

            UniTask<TransitionOutcome> _go = m_flow.GoTo<StateB>();
            await TestWait.Frames(3);
            _exitA.Fail(new Exception("exit"));
            Assert.AreEqual(TransitionOutcome.Failed, await _go);

            UniTask<TransitionOutcome> _retry = m_flow.Retry();
            await TestWait.Frames(3);
            _exitA.Complete();

            Assert.AreEqual(TransitionOutcome.Completed, await _retry);
            CollectionAssert.AreEqual(new[] { "P.Exit", "A.Exit", "B.Enter" }, m_log);
            AssertStack(m_flow, m_b);
        });

        [UnityTest]
        public IEnumerator Retry_WithoutFailure_Ignored() => UniTask.ToCoroutine(async () => {
            ExpectWarnings(1);
            Assert.AreEqual(TransitionOutcome.Ignored, await m_flow.Retry());

            await m_flow.GoTo<StateA>();
            ExpectWarnings(1);
            Assert.AreEqual(TransitionOutcome.Ignored, await m_flow.Retry());
        });

        [UnityTest]
        public IEnumerator Retry_AfterBuildFailure_RebuildsAsFreshAttempt() => UniTask.ToCoroutine(async () => {
            int _builds = 0;
            m_flow.DefineEnter<StateB>(_r => {
                _builds++;
                if (_builds == 1) {
                    throw new InvalidOperationException("bad build");
                }
                return Plan("s");
            });
            await m_flow.GoTo<StateA>();
            int _started = 0;
            m_flow.TransitionStarted += _t => _started++;
            ExpectErrors(1);

            Assert.AreEqual(TransitionOutcome.Failed, await m_flow.GoTo<StateB>("payload"));
            Assert.AreEqual(0, _started);

            Assert.AreEqual(TransitionOutcome.Completed, await m_flow.Retry());

            Assert.AreEqual(2, _builds);
            Assert.AreEqual(1, _started);
            Assert.AreEqual("payload", m_b.LastPayload);
            AssertStack(m_flow, m_b);
        });

        [UnityTest]
        public IEnumerator Retry_AfterOperationRetriedDirectly_IgnoredWithoutRebuild() => UniTask.ToCoroutine(async () => {
            FakeTask _task = new FakeTask("t");
            int _builds = 0;
            m_flow.DefineEnter<StateA>(_r => {
                _builds++;
                return Plan("s", new LoadPhase("load", _task));
            });
            Transition _failedTransition = null;
            UniTask<LoadStatus> _direct = default;
            m_flow.TransitionFailed += (_t, _f) => {
                _failedTransition = _t;
                _direct = _t.Operation.RetryAsync();
            };

            UniTask<TransitionOutcome> _go = m_flow.GoTo<StateA>();
            await TestWait.Frames(3);
            _task.Fail(new Exception("first"));
            Assert.AreEqual(TransitionOutcome.Failed, await _go);
            await TestWait.Frames(3);
            ExpectWarnings(1);

            Assert.AreEqual(TransitionOutcome.Ignored, await m_flow.Retry());

            Assert.AreEqual(1, _builds);
            Assert.AreSame(_failedTransition, m_flow.Current);
            _task.Complete();
            await _direct;
        });

        [UnityTest]
        public IEnumerator Retry_FromFailedHandler_RunsAfterEvent() => UniTask.ToCoroutine(async () => {
            FakeTask _task = new FakeTask("t");
            m_flow.DefineEnter<StateA>(_r => Plan("s", new LoadPhase("load", _task)));
            UniTask<TransitionOutcome> _retry = default;
            bool _retried = false;
            int _failedRaised = 0;
            m_flow.TransitionFailed += (_t, _f) => {
                _failedRaised++;
                if (!_retried) {
                    _retried = true;
                    _retry = m_flow.Retry();
                }
            };

            UniTask<TransitionOutcome> _go = m_flow.GoTo<StateA>();
            await TestWait.Frames(3);
            _task.Fail(new Exception("first"));
            Assert.AreEqual(TransitionOutcome.Failed, await _go);
            await TestWait.Frames(3);
            Assert.AreEqual(2, _task.StartedCount);
            _task.Complete();

            Assert.AreEqual(TransitionOutcome.Completed, await _retry);
            Assert.AreEqual(1, _failedRaised);
            AssertStack(m_flow, m_a);
        });

        [UnityTest]
        public IEnumerator NewRequestAfterFailure_ResolvesFromCurrentTop() => UniTask.ToCoroutine(async () => {
            FakeTask _task = new FakeTask("t");
            List<TransitionRequest> _requests = new List<TransitionRequest>();
            m_flow.DefineEnter<StateQ>(_r => Plan("s", new LoadPhase("load", _task)));
            m_flow.DefineEnter<StateB>(_r => { _requests.Add(_r); return Plan("s"); });
            await BuildStackAP();

            UniTask<TransitionOutcome> _go = m_flow.GoTo<StateQ>();
            await TestWait.Frames(3);
            _task.Fail(new Exception("push"));
            Assert.AreEqual(TransitionOutcome.Failed, await _go);
            Transition _failed = m_flow.Current;

            Assert.AreEqual(TransitionOutcome.Completed, await m_flow.GoTo<StateB>());

            Assert.AreEqual(1, _requests.Count);
            Assert.AreEqual(typeof(StateP), _requests[0].From);
            Assert.AreNotSame(_failed, m_flow.Current);
            Assert.IsNull(m_flow.Current);
            AssertStack(m_flow, m_b);
        });

        [UnityTest]
        public IEnumerator NewRequestAfterFailure_EmptyStack_FromIsNull() => UniTask.ToCoroutine(async () => {
            FakeTask _task = new FakeTask("t");
            List<TransitionRequest> _requests = new List<TransitionRequest>();
            m_flow.DefineEnter<StateB>(_r => { _requests.Add(_r); return Plan("s", new LoadPhase("load", _task)); });
            await m_flow.GoTo<StateA>();

            UniTask<TransitionOutcome> _go = m_flow.GoTo<StateB>();
            await TestWait.Frames(3);
            _task.Fail(new Exception("replace"));
            Assert.AreEqual(TransitionOutcome.Failed, await _go);
            AssertStack(m_flow);

            UniTask<TransitionOutcome> _again = m_flow.GoTo<StateB>();
            await TestWait.Frames(3);
            _task.Complete();
            Assert.AreEqual(TransitionOutcome.Completed, await _again);

            Assert.AreEqual(2, _requests.Count);
            Assert.AreEqual(typeof(StateA), _requests[0].From);
            Assert.IsNull(_requests[1].From);
        });

        [UnityTest]
        public IEnumerator Close_BuildThrows_Failed() => UniTask.ToCoroutine(async () => {
            m_flow.DefineClose<StateP>(_r => throw new InvalidOperationException("bad close"));
            await BuildStackAP();
            ExpectErrors(1);

            Assert.AreEqual(TransitionOutcome.Failed, await m_flow.Close());

            AssertStack(m_flow, m_a, m_p);
            CollectionAssert.IsEmpty(m_log);
            Assert.IsFalse(m_flow.IsTransitioning);
            Assert.IsNotNull(m_flow.Current);
        });

        [UnityTest]
        public IEnumerator GoTo_FromFailedHandler_RunsAfterEvent() => UniTask.ToCoroutine(async () => {
            FakeTask _task = new FakeTask("t");
            m_flow.DefineEnter<StateB>(_r => Plan("s", new LoadPhase("load", _task)));
            await m_flow.GoTo<StateA>();
            List<string> _events = new List<string>();
            UniTask<TransitionOutcome> _chained = default;
            m_flow.TransitionStarted += _t => _events.Add(_t.Request.To.Name + ".Started");
            m_flow.TransitionFailed += (_t, _f) => {
                _events.Add(_t.Request.To.Name + ".Failed");
                _chained = m_flow.GoTo<StateA>();
                _events.Add("handler end");
            };
            m_flow.TransitionCompleted += _t => _events.Add(_t.Request.To.Name + ".Completed");

            UniTask<TransitionOutcome> _go = m_flow.GoTo<StateB>();
            await TestWait.Frames(3);
            _task.Fail(new Exception("fail"));

            Assert.AreEqual(TransitionOutcome.Failed, await _go);
            Assert.AreEqual(TransitionOutcome.Completed, await _chained);
            CollectionAssert.AreEqual(new[] { "StateB.Started", "StateB.Failed", "handler end", "StateA.Started", "StateA.Completed" }, _events);
            AssertStack(m_flow, m_a);
        });
        #endregion

        // =================================================
        #region Held and applying requests
        [UnityTest]
        public IEnumerator HeldRequest_IgnoredOnStart_CompletesIgnored() => UniTask.ToCoroutine(async () => {
            UniTask<TransitionOutcome> _held = default;
            m_a.EnterHook = () => _held = m_flow.Close();
            ExpectWarnings(1);

            Assert.AreEqual(TransitionOutcome.Completed, await m_flow.GoTo<StateA>());

            Assert.AreEqual(TransitionOutcome.Ignored, await _held);
            AssertStack(m_flow, m_a);
        });

        [UnityTest]
        public IEnumerator RequestFromExitAndCovered_IgnoredWithWarning() => UniTask.ToCoroutine(async () => {
            await m_flow.GoTo<StateA>();
            UniTask<TransitionOutcome> _fromCovered = default;
            UniTask<TransitionOutcome> _fromExit = default;
            m_a.CoveredHook = () => _fromCovered = m_flow.GoTo<StateB>();
            m_p.ExitHook = () => _fromExit = m_flow.GoTo<StateB>();
            ExpectWarnings(2);

            await m_flow.GoTo<StateP>();
            await m_flow.Close();

            Assert.AreEqual(TransitionOutcome.Ignored, await _fromCovered);
            Assert.AreEqual(TransitionOutcome.Ignored, await _fromExit);
            AssertStack(m_flow, m_a);
        });

        [UnityTest]
        public IEnumerator RequestFromUncovered_HeldAndRunsAfterCompleted() => UniTask.ToCoroutine(async () => {
            await BuildStackAP();
            List<string> _events = new List<string>();
            UniTask<TransitionOutcome> _held = default;
            m_flow.TransitionStarted += _t => _events.Add(_t.Request.To.Name + ".Started");
            m_flow.TransitionCompleted += _t => _events.Add(_t.Request.To.Name + ".Completed");
            m_a.UncoveredHook = () => _held = m_flow.GoTo<StateB>();

            Assert.AreEqual(TransitionOutcome.Completed, await m_flow.Close());
            Assert.AreEqual(TransitionOutcome.Completed, await _held);

            CollectionAssert.AreEqual(new[] { "StateA.Started", "StateA.Completed", "StateB.Started", "StateB.Completed" }, _events);
            CollectionAssert.AreEqual(new[] { "P.Exit", "A.Uncovered", "A.Exit", "B.Enter" }, m_log);
            AssertStack(m_flow, m_b);
        });

        [UnityTest]
        public IEnumerator DuplicateTaskId_ExitAndDeclaredPhase_Failed() => UniTask.ToCoroutine(async () => {
            m_a.ExitTasks.Add(new FakeTask("same"));
            m_flow.DefineEnter<StateB>(_r => Plan("s", new LoadPhase("load", new FakeTask("same"))));
            await m_flow.GoTo<StateA>();
            LoadFailure _failure = null;
            m_flow.TransitionFailed += (_t, _f) => _failure = _f;
            ExpectErrors(1);

            Assert.AreEqual(TransitionOutcome.Failed, await m_flow.GoTo<StateB>());

            Assert.IsNotNull(_failure);
            Assert.IsInstanceOf<ArgumentException>(_failure.Exception);
            AssertStack(m_flow, m_a);
        });

        [UnityTest]
        public IEnumerator Retry_WhileRunning_Ignored() => UniTask.ToCoroutine(async () => {
            FakeTask _task = new FakeTask("t");
            m_flow.DefineEnter<StateA>(_r => Plan("s", new LoadPhase("load", _task)));

            UniTask<TransitionOutcome> _go = m_flow.GoTo<StateA>();
            await TestWait.Frames(3);
            ExpectWarnings(1);

            Assert.AreEqual(TransitionOutcome.Ignored, await m_flow.Retry());
            Assert.IsTrue(m_flow.IsTransitioning);

            _task.Complete();
            Assert.AreEqual(TransitionOutcome.Completed, await _go);
        });

        [UnityTest]
        public IEnumerator Stack_IsReadOnlyView() => UniTask.ToCoroutine(async () => {
            await m_flow.GoTo<StateA>();

            IReadOnlyList<GameState> _view = m_flow.Stack;

            Assert.IsNotInstanceOf<List<GameState>>(_view);
            Assert.IsTrue(((IList)_view).IsReadOnly);
        });
        #endregion

        // =================================================
        #region Wait for continue
        [UnityTest]
        public IEnumerator WaitForContinue_EnterOnlyAfterContinue() => UniTask.ToCoroutine(async () => {
            FakeTask _task = new FakeTask("t");
            m_flow.DefineEnter<StateB>(_r => {
                TransitionPlan _plan = Plan("s", new LoadPhase("load", _task));
                _plan.WaitForContinue = true;
                return _plan;
            });
            await m_flow.GoTo<StateA>();
            m_log.Clear();

            UniTask<TransitionOutcome> _go = m_flow.GoTo<StateB>();
            await TestWait.Frames(3);
            _task.Complete();
            await TestWait.Until(() => m_flow.Current.Operation.Status == LoadStatus.WaitingForContinue);

            Assert.IsTrue(m_flow.IsTransitioning);
            CollectionAssert.AreEqual(new[] { "A.Exit" }, m_log);
            AssertStack(m_flow);

            ExpectWarnings(1);
            Assert.AreEqual(TransitionOutcome.Ignored, await m_flow.GoTo<StateP>());

            m_flow.Continue();
            Assert.AreEqual(TransitionOutcome.Completed, await _go);

            CollectionAssert.AreEqual(new[] { "A.Exit", "B.Enter" }, m_log);
            AssertStack(m_flow, m_b);
        });

        [UnityTest]
        public IEnumerator Continue_WithoutWaiting_DoesNothing() => UniTask.ToCoroutine(async () => {
            m_flow.Continue();
            await m_flow.GoTo<StateA>();
            m_flow.Continue();

            AssertStack(m_flow, m_a);
            await UniTask.Yield();
        });

        [UnityTest]
        public IEnumerator TimeScaleZero_TransitionCompletes() => UniTask.ToCoroutine(async () => {
            m_a.ExitTasks.Add(new FastTask("exit"));
            m_flow.DefineEnter<StateB>(_r => {
                TransitionPlan _plan = Plan("s", new LoadPhase("load", new FastTask("load")));
                _plan.WaitForContinue = true;
                return _plan;
            });
            await m_flow.GoTo<StateA>();
            Time.timeScale = 0f;

            UniTask<TransitionOutcome> _go = m_flow.GoTo<StateB>();
            await TestWait.Until(() => m_flow.Current != null && m_flow.Current.Operation.Status == LoadStatus.WaitingForContinue);
            m_flow.Continue();

            Assert.AreEqual(TransitionOutcome.Completed, await _go);
            AssertStack(m_flow, m_b);
        });

        private sealed class FastTask : ILoadTask {
            public string Id { get; }
            public string SystemId => "Sys";
            public float Weight => 1f;

            public FastTask(string _id) {
                Id = _id;
            }

            public async UniTask Run(ILoadContext _context, System.Threading.CancellationToken _token) {
                await UniTask.Yield();
                _context.Report(1f);
            }
        }
        #endregion

        // =================================================
        #region Dispose
        [UnityTest]
        public IEnumerator Dispose_CancelsRunning_OutcomeCancelled() => UniTask.ToCoroutine(async () => {
            FakeTask _exit = new FakeTask("exit");
            m_a.ExitTasks.Add(_exit);
            await m_flow.GoTo<StateA>();
            m_log.Clear();

            UniTask<TransitionOutcome> _go = m_flow.GoTo<StateB>();
            await TestWait.Frames(3);
            m_flow.Dispose();

            Assert.AreEqual(TransitionOutcome.Cancelled, await _go);
            Assert.IsNull(m_flow.Current);
            Assert.IsFalse(m_flow.IsTransitioning);
            CollectionAssert.IsEmpty(m_log);
            AssertStack(m_flow, m_a);
        });

        [UnityTest]
        public IEnumerator Dispose_WhileWaitingForContinue_Cancelled() => UniTask.ToCoroutine(async () => {
            m_flow.DefineEnter<StateA>(_r => {
                TransitionPlan _plan = Plan("s");
                _plan.WaitForContinue = true;
                return _plan;
            });

            UniTask<TransitionOutcome> _go = m_flow.GoTo<StateA>();
            await TestWait.Until(() => m_flow.Current != null && m_flow.Current.Operation.Status == LoadStatus.WaitingForContinue);
            m_flow.Dispose();

            Assert.AreEqual(TransitionOutcome.Cancelled, await _go);
            AssertStack(m_flow);
            CollectionAssert.IsEmpty(m_log);
        });

        [UnityTest]
        public IEnumerator Dispose_FromTransitionStarted_CancelledWithoutException() => UniTask.ToCoroutine(async () => {
            m_flow.TransitionStarted += _t => m_flow.Dispose();

            Assert.AreEqual(TransitionOutcome.Cancelled, await m_flow.GoTo<StateA>());

            AssertStack(m_flow);
            CollectionAssert.IsEmpty(m_log);
        });

        [UnityTest]
        public IEnumerator Dispose_FromLastExitCallback_CancelledWithoutEnteringOrCompleting() => UniTask.ToCoroutine(async () => {
            await BuildStackAP();
            int _completed = 0;
            m_flow.TransitionCompleted += _t => _completed++;
            m_p.ExitHook = () => m_flow.Dispose();

            Assert.AreEqual(TransitionOutcome.Cancelled, await m_flow.Close());

            Assert.AreEqual(0, _completed);
            CollectionAssert.AreEqual(new[] { "P.Exit" }, m_log);
            Assert.IsFalse(m_flow.IsTransitioning);
        });

        [UnityTest]
        public IEnumerator Dispose_WithHeldRequest_CompletesIgnored() => UniTask.ToCoroutine(async () => {
            UniTask<TransitionOutcome> _held = default;
            m_a.EnterHook = () => {
                _held = m_flow.GoTo<StateP>();
                m_flow.Dispose();
            };
            ExpectWarnings(1);

            Assert.AreEqual(TransitionOutcome.Completed, await m_flow.GoTo<StateA>());

            Assert.AreEqual(TransitionOutcome.Ignored, await _held);
            AssertStack(m_flow, m_a);
        });
        #endregion
    }
}
