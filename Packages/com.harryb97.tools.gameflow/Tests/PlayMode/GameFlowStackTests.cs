using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HarryTools.GameFlow.Tests {
    public class GameFlowStackTests {
        // ==================== VARIABLES ===================
        private List<string> m_log;
        private GameFlow m_flow;
        private StateA m_a;
        private StateB m_b;
        private StateC m_c;
        private StateP m_p;
        private StateQ m_q;

        [SetUp]
        public void SetUp() {
            m_log = new List<string>();
            m_flow = new GameFlow();
            m_a = new StateA(m_log);
            m_b = new StateB(m_log);
            m_c = new StateC(m_log);
            m_p = new StateP(m_log);
            m_q = new StateQ(m_log);
            m_flow.Register(m_a);
            m_flow.Register(m_b);
            m_flow.Register(m_p);
            m_flow.Register(m_q);
        }

        [TearDown]
        public void TearDown() {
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

        // =================================================
        #region Stack operations
        [UnityTest]
        public IEnumerator GoTo_Replace_EmptyStack_Boots() => UniTask.ToCoroutine(async () => {
            TransitionOutcome _outcome = await m_flow.GoTo<StateA>("payload");

            Assert.AreEqual(TransitionOutcome.Completed, _outcome);
            AssertStack(m_flow, m_a);
            Assert.AreSame(m_a, m_flow.Top);
            Assert.AreEqual("payload", m_a.LastPayload);
            Assert.IsFalse(m_flow.IsTransitioning);
            Assert.IsNull(m_flow.Current);
        });

        [UnityTest]
        public IEnumerator GoTo_Replace_ReplacesWholeStack() => UniTask.ToCoroutine(async () => {
            await m_flow.GoTo<StateA>();
            await m_flow.GoTo<StateP>();
            m_log.Clear();

            Assert.AreEqual(TransitionOutcome.Completed, await m_flow.GoTo<StateB>());

            AssertStack(m_flow, m_b);
            CollectionAssert.AreEqual(new[] { "P.Exit", "A.Exit", "B.Enter" }, m_log);
        });

        [UnityTest]
        public IEnumerator GoTo_Stack_Pushes_CoversBelow() => UniTask.ToCoroutine(async () => {
            await m_flow.GoTo<StateA>();
            m_log.Clear();

            Assert.AreEqual(TransitionOutcome.Completed, await m_flow.GoTo<StateP>("p"));

            AssertStack(m_flow, m_a, m_p);
            Assert.AreEqual("p", m_p.LastPayload);
            CollectionAssert.AreEqual(new[] { "A.Covered", "P.Enter" }, m_log);
        });

        [UnityTest]
        public IEnumerator Close_PopsAndUncovers() => UniTask.ToCoroutine(async () => {
            await m_flow.GoTo<StateA>();
            await m_flow.GoTo<StateP>();
            m_log.Clear();

            Assert.AreEqual(TransitionOutcome.Completed, await m_flow.Close());

            AssertStack(m_flow, m_a);
            CollectionAssert.AreEqual(new[] { "P.Exit", "A.Uncovered" }, m_log);
        });

        [UnityTest]
        public IEnumerator Replace_StateAlreadyInStack_Reenters() => UniTask.ToCoroutine(async () => {
            await m_flow.GoTo<StateA>();
            await m_flow.GoTo<StateP>();
            m_log.Clear();

            Assert.AreEqual(TransitionOutcome.Completed, await m_flow.GoTo<StateA>());

            AssertStack(m_flow, m_a);
            CollectionAssert.AreEqual(new[] { "P.Exit", "A.Exit", "A.Enter" }, m_log);
        });

        [UnityTest]
        public IEnumerator Ignored_Cases() => UniTask.ToCoroutine(async () => {
            ExpectWarnings(5);

            Assert.AreEqual(TransitionOutcome.Ignored, await m_flow.GoTo<StateC>());
            Assert.AreEqual(TransitionOutcome.Ignored, await m_flow.GoTo<StateP>());
            Assert.AreEqual(TransitionOutcome.Ignored, await m_flow.Close());
            AssertStack(m_flow);

            await m_flow.GoTo<StateA>();
            Assert.AreEqual(TransitionOutcome.Ignored, await m_flow.Close());
            AssertStack(m_flow, m_a);

            await m_flow.GoTo<StateP>();
            m_log.Clear();
            Assert.AreEqual(TransitionOutcome.Ignored, await m_flow.GoTo<StateP>());
            AssertStack(m_flow, m_a, m_p);
            CollectionAssert.IsEmpty(m_log);
        });

        [Test]
        public void Register_DuplicateType_Throws() {
            Assert.Throws<ArgumentException>(() => m_flow.Register(new StateA(m_log)));
            Assert.Throws<ArgumentNullException>(() => m_flow.Register(null));
            Assert.AreSame(m_a, m_flow.GetState<StateA>());
            Assert.IsNull(m_flow.GetState<StateC>());
        }
        #endregion

        // =================================================
        #region Resolution
        [UnityTest]
        public IEnumerator Resolution_ExactBeatsAny() => UniTask.ToCoroutine(async () => {
            m_flow.Register(m_c);
            m_flow.DefineEnter<StateA, StateB>(_r => Plan("exact"));
            m_flow.DefineEnter<StateB>(_r => Plan("any"));
            List<string> _screens = new List<string>();
            m_flow.TransitionStarted += _t => _screens.Add(_t.ScreenKey);

            await m_flow.GoTo<StateA>();
            await m_flow.GoTo<StateB>();
            await m_flow.GoTo<StateC>();
            await m_flow.GoTo<StateB>();

            CollectionAssert.AreEqual(new[] { null, "exact", null, "any" }, _screens);
        });

        [UnityTest]
        public IEnumerator Resolution_CloseNotUsingEnterDefinition() => UniTask.ToCoroutine(async () => {
            int _enterBuilds = 0;
            int _closeBuilds = 0;
            m_flow.DefineEnter<StateA>(_r => { _enterBuilds++; return Plan(null); });
            m_flow.DefineClose<StateP>(_r => { _closeBuilds++; return Plan(null); });

            await m_flow.GoTo<StateA>();
            await m_flow.GoTo<StateP>();
            await m_flow.Close();

            Assert.AreEqual(1, _enterBuilds);
            Assert.AreEqual(1, _closeBuilds);
        });

        [UnityTest]
        public IEnumerator Build_ReceivesRequestWithPayload() => UniTask.ToCoroutine(async () => {
            List<TransitionRequest> _requests = new List<TransitionRequest>();
            m_flow.DefineEnter<StateP>(_r => { _requests.Add(_r); return Plan(null); });
            m_flow.DefineClose<StateP>(_r => { _requests.Add(_r); return Plan(null); });
            m_flow.DefineEnter<StateA>(_r => { _requests.Add(_r); return Plan(null); });

            await m_flow.GoTo<StateA>("boot");
            await m_flow.GoTo<StateP>("push");
            await m_flow.Close("close");

            Assert.AreEqual(3, _requests.Count);
            Assert.AreEqual(TransitionKind.Replace, _requests[0].Kind);
            Assert.IsNull(_requests[0].From);
            Assert.AreEqual(typeof(StateA), _requests[0].To);
            Assert.AreEqual("boot", _requests[0].Payload);

            Assert.AreEqual(TransitionKind.Push, _requests[1].Kind);
            Assert.AreEqual(typeof(StateA), _requests[1].From);
            Assert.AreEqual(typeof(StateP), _requests[1].To);
            Assert.IsNull(_requests[1].Closing);
            Assert.AreEqual("push", _requests[1].Payload);

            Assert.AreEqual(TransitionKind.Close, _requests[2].Kind);
            Assert.AreEqual(typeof(StateP), _requests[2].From);
            Assert.AreEqual(typeof(StateA), _requests[2].To);
            Assert.AreEqual(typeof(StateP), _requests[2].Closing);
            Assert.AreEqual("close", _requests[2].Payload);
        });

        [UnityTest]
        public IEnumerator DeclaredPhases_RunBeforeEnter() => UniTask.ToCoroutine(async () => {
            FakeTask _task = new FakeTask("t");
            m_flow.DefineEnter<StateA>(_r => Plan("s", new LoadPhase("load", _task)));

            UniTask<TransitionOutcome> _go = m_flow.GoTo<StateA>();
            await TestWait.Frames(3);

            Assert.IsTrue(m_flow.IsTransitioning);
            Assert.AreEqual(1, _task.StartedCount);
            CollectionAssert.IsEmpty(m_log);
            AssertStack(m_flow);

            _task.Complete();
            Assert.AreEqual(TransitionOutcome.Completed, await _go);

            CollectionAssert.AreEqual(new[] { "A.Enter" }, m_log);
            AssertStack(m_flow, m_a);
        });

        [UnityTest]
        public IEnumerator ScreenKey_ExposedOnTransition_NullWithoutDefinition() => UniTask.ToCoroutine(async () => {
            FakeTask _task = new FakeTask("t");
            m_flow.DefineEnter<StateB>(_r => Plan("loading", new LoadPhase("load", _task)));

            await m_flow.GoTo<StateA>();
            Transition _started = null;
            m_flow.TransitionStarted += _t => { if (_started == null) { _started = _t; } };

            UniTask<TransitionOutcome> _go = m_flow.GoTo<StateB>();
            await TestWait.Frames(3);

            Assert.IsNotNull(m_flow.Current);
            Assert.AreEqual("loading", m_flow.Current.ScreenKey);
            Assert.AreSame(m_flow.Current, _started);
            Assert.IsNotNull(m_flow.Current.Operation);
            _task.Complete();
            await _go;

            Transition _noDefinition = null;
            m_flow.TransitionStarted += _t => _noDefinition = _t;
            await m_flow.GoTo<StateP>();
            Assert.IsNotNull(_noDefinition);
            Assert.IsNull(_noDefinition.ScreenKey);
        });
        #endregion

        // =================================================
        #region Concurrent requests
        [UnityTest]
        public IEnumerator DuringTransition_Ignored() => UniTask.ToCoroutine(async () => {
            FakeTask _task = new FakeTask("t");
            m_flow.DefineEnter<StateA>(_r => Plan("s", new LoadPhase("load", _task)));

            UniTask<TransitionOutcome> _go = m_flow.GoTo<StateA>();
            await TestWait.Frames(3);

            ExpectWarnings(2);
            Assert.AreEqual(TransitionOutcome.Ignored, await m_flow.GoTo<StateB>());
            Assert.AreEqual(TransitionOutcome.Ignored, await m_flow.Close());
            Assert.IsTrue(m_flow.IsTransitioning);

            _task.Complete();
            Assert.AreEqual(TransitionOutcome.Completed, await _go);
            AssertStack(m_flow, m_a);
        });

        [UnityTest]
        public IEnumerator GoTo_FromCompletedHandler_Runs() => UniTask.ToCoroutine(async () => {
            List<string> _events = new List<string>();
            UniTask<TransitionOutcome> _chained = default;
            bool _requested = false;
            m_flow.TransitionStarted += _t => _events.Add(_t.Request.To.Name + ".Started");
            m_flow.TransitionCompleted += _t => {
                _events.Add(_t.Request.To.Name + ".Completed");
                if (!_requested) {
                    _requested = true;
                    _chained = m_flow.GoTo<StateB>();
                }
            };

            Assert.AreEqual(TransitionOutcome.Completed, await m_flow.GoTo<StateA>());
            Assert.AreEqual(TransitionOutcome.Completed, await _chained);

            CollectionAssert.AreEqual(new[] { "StateA.Started", "StateA.Completed", "StateB.Started", "StateB.Completed" }, _events);
            AssertStack(m_flow, m_b);
        });

        [UnityTest]
        public IEnumerator GoTo_FromOnEnter_Runs() => UniTask.ToCoroutine(async () => {
            List<string> _events = new List<string>();
            UniTask<TransitionOutcome> _chained = default;
            m_flow.TransitionStarted += _t => _events.Add(_t.Request.To.Name + ".Started");
            m_flow.TransitionCompleted += _t => _events.Add(_t.Request.To.Name + ".Completed");
            m_a.EnterHook = () => _chained = m_flow.GoTo<StateB>();

            Assert.AreEqual(TransitionOutcome.Completed, await m_flow.GoTo<StateA>());
            Assert.AreEqual(TransitionOutcome.Completed, await _chained);

            CollectionAssert.AreEqual(new[] { "StateA.Started", "StateA.Completed", "StateB.Started", "StateB.Completed" }, _events);
            CollectionAssert.AreEqual(new[] { "A.Enter", "A.Exit", "B.Enter" }, m_log);
            AssertStack(m_flow, m_b);
        });

        [UnityTest]
        public IEnumerator SecondRequestInSameWindow_Ignored() => UniTask.ToCoroutine(async () => {
            UniTask<TransitionOutcome> _first = default;
            UniTask<TransitionOutcome> _second = default;
            m_a.EnterHook = () => {
                _first = m_flow.GoTo<StateP>();
                _second = m_flow.GoTo<StateB>();
            };
            ExpectWarnings(1);

            await m_flow.GoTo<StateA>();

            Assert.AreEqual(TransitionOutcome.Completed, await _first);
            Assert.AreEqual(TransitionOutcome.Ignored, await _second);
            AssertStack(m_flow, m_a, m_p);
        });
        #endregion

        // =================================================
        #region Failures and callbacks
        [UnityTest]
        public IEnumerator PhaseFails_StackUnchanged_CurrentIsFailedTransition() => UniTask.ToCoroutine(async () => {
            FakeTask _task = new FakeTask("t");
            InvalidOperationException _error = new InvalidOperationException("boom");
            m_flow.DefineEnter<StateB>(_r => Plan("s", new LoadPhase("load", _task)));
            await m_flow.GoTo<StateA>();
            m_log.Clear();
            Transition _failedTransition = null;
            LoadFailure _failure = null;
            int _completed = 0;
            m_flow.TransitionFailed += (_t, _f) => { _failedTransition = _t; _failure = _f; };
            m_flow.TransitionCompleted += _t => _completed++;

            UniTask<TransitionOutcome> _go = m_flow.GoTo<StateB>();
            await TestWait.Frames(2);
            _task.Fail(_error);

            Assert.AreEqual(TransitionOutcome.Failed, await _go);
            AssertStack(m_flow, m_a);
            CollectionAssert.IsEmpty(m_log);
            Assert.IsFalse(m_flow.IsTransitioning);
            Assert.IsNotNull(m_flow.Current);
            Assert.AreSame(m_flow.Current, _failedTransition);
            Assert.AreSame(_error, _failure.Exception);
            Assert.AreEqual("t", _failure.TaskId);
            Assert.AreEqual(0, _completed);
        });

        [UnityTest]
        public IEnumerator BuildThrows_Failed_StackUnchanged() => UniTask.ToCoroutine(async () => {
            InvalidOperationException _error = new InvalidOperationException("bad build");
            m_flow.DefineEnter<StateB>(_r => throw _error);
            await m_flow.GoTo<StateA>();
            LoadFailure _failure = null;
            m_flow.TransitionFailed += (_t, _f) => _failure = _f;
            ExpectErrors(1);

            Assert.AreEqual(TransitionOutcome.Failed, await m_flow.GoTo<StateB>());

            AssertStack(m_flow, m_a);
            Assert.IsFalse(m_flow.IsTransitioning);
            Assert.IsNotNull(_failure);
            Assert.IsNull(_failure.TaskId);
            Assert.AreEqual(-1, _failure.PhaseIndex);
            Assert.IsNull(_failure.PhaseName);
            Assert.AreSame(_error, _failure.Exception);
            Assert.IsNotNull(m_flow.Current);
        });

        [UnityTest]
        public IEnumerator ThrowingCallbacksAndSubscribers_AreLoggedOutcomeUnchanged() => UniTask.ToCoroutine(async () => {
            await m_flow.GoTo<StateA>();
            m_a.ExitHook = () => throw new Exception("exit");
            m_b.EnterHook = () => throw new Exception("enter");
            m_flow.TransitionStarted += _t => throw new Exception("started");
            m_flow.TransitionCompleted += _t => throw new Exception("completed");
            ExpectErrors(4);

            Assert.AreEqual(TransitionOutcome.Completed, await m_flow.GoTo<StateB>());

            AssertStack(m_flow, m_b);
        });

        [UnityTest]
        public IEnumerator Dispose_CancelsActiveTransition_ThenIgnores() => UniTask.ToCoroutine(async () => {
            FakeTask _task = new FakeTask("t");
            m_flow.DefineEnter<StateA>(_r => Plan("s", new LoadPhase("load", _task)));

            UniTask<TransitionOutcome> _go = m_flow.GoTo<StateA>();
            await TestWait.Frames(3);
            m_flow.Dispose();

            Assert.AreEqual(TransitionOutcome.Cancelled, await _go);
            Assert.IsFalse(m_flow.IsTransitioning);
            Assert.IsNull(m_flow.Current);
            AssertStack(m_flow);
            CollectionAssert.IsEmpty(m_log);

            ExpectWarnings(1);
            Assert.AreEqual(TransitionOutcome.Ignored, await m_flow.GoTo<StateB>());
            m_flow.Dispose();
        });

        [UnityTest]
        public IEnumerator Retry_ReturnsIgnored() => UniTask.ToCoroutine(async () => {
            ExpectWarnings(1);
            Assert.AreEqual(TransitionOutcome.Ignored, await m_flow.Retry());
        });
        #endregion

        // =================================================
        #region Threading
        [UnityTest]
        public IEnumerator GoTo_FromThreadPool_RunsCallbacksOnMainThread() => UniTask.ToCoroutine(async () => {
            int _mainThread = Thread.CurrentThread.ManagedThreadId;
            int _eventThread = -1;
            m_flow.TransitionCompleted += _t => _eventThread = Thread.CurrentThread.ManagedThreadId;
            TransitionOutcome _outcome = TransitionOutcome.Ignored;

            await UniTask.RunOnThreadPool(async () => {
                _outcome = await m_flow.GoTo<StateA>();
            });

            Assert.AreEqual(TransitionOutcome.Completed, _outcome);
            Assert.AreEqual(_mainThread, m_a.EnterThreadId);
            Assert.AreEqual(_mainThread, _eventThread);
        });
        #endregion
    }
}
