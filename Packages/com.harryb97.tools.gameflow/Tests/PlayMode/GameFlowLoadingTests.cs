using System;
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HarryTools.GameFlow.Tests {
    /// <summary>Loads declared by the states themselves, and the loading events of the flow.</summary>
    public class GameFlowLoadingTests {
        // ==================== VARIABLES ===================
        private List<string> m_log;
        private List<string> m_events;
        private List<float> m_progress;
        private GameFlow m_flow;
        private StateA m_a;
        private StateB m_b;
        private StateP m_p;

        [SetUp]
        public void SetUp() {
            m_log = new List<string>();
            m_events = new List<string>();
            m_progress = new List<float>();
            m_flow = new GameFlow();
            m_a = new StateA(m_log);
            m_b = new StateB(m_log);
            m_p = new StateP(m_log);
            m_flow.Register(m_a, m_b, m_p);

            m_flow.LoadingStarted += _state => m_events.Add("started:" + _state?.GetType().Name);
            m_flow.LoadingProgress += _value => m_progress.Add(_value);
            m_flow.WaitingForContinue += () => m_events.Add("waiting");
            m_flow.LoadingEnded += () => m_events.Add("ended");
        }

        [TearDown]
        public void TearDown() {
            m_flow.Dispose();
        }

        // =================================================
        #region Loads of the states
        [Test]
        public void Register_NullArray_Throws() {
            Assert.Throws<ArgumentNullException>(() => m_flow.Register(null));
        }

        [UnityTest]
        public IEnumerator OnLoad_RunsBeforeEnter_WithPayload() => UniTask.ToCoroutine(async () => {
            FakeTask _task = new FakeTask("t");
            object _payload = null;
            m_a.LoadHook = _plan => { _payload = _plan.Payload; _plan.Then(_task); };

            UniTask<TransitionOutcome> _go = m_flow.GoTo<StateA>("data");
            await TestWait.Frames(3);
            Assert.AreEqual("data", _payload);
            Assert.AreEqual(1, _task.StartedCount);
            CollectionAssert.IsEmpty(m_log);

            _task.Complete();
            Assert.AreEqual(TransitionOutcome.Completed, await _go);
            CollectionAssert.AreEqual(new[] { "A.Enter" }, m_log);
        });

        [UnityTest]
        public IEnumerator Definition_ReplacesOnLoad() => UniTask.ToCoroutine(async () => {
            int _onLoad = 0;
            int _defined = 0;
            m_b.LoadHook = _plan => _onLoad++;
            m_flow.DefineEnter<StateA, StateB>(_plan => _defined++);

            await m_flow.GoTo<StateB>();
            Assert.AreEqual(1, _onLoad);
            await m_flow.GoTo<StateA>();
            await m_flow.GoTo<StateB>();

            Assert.AreEqual(1, _onLoad);
            Assert.AreEqual(1, _defined);
        });

        [UnityTest]
        public IEnumerator Close_DoesNotCallOnLoad() => UniTask.ToCoroutine(async () => {
            int _onLoad = 0;
            m_a.LoadHook = _plan => _onLoad++;
            m_p.LoadHook = _plan => _onLoad++;
            await m_flow.GoTo<StateA>();
            await m_flow.GoTo<StateP>();
            Assert.AreEqual(2, _onLoad);

            await m_flow.Close();

            Assert.AreEqual(2, _onLoad);
        });

        [UnityTest]
        public IEnumerator OnUnload_SeveralSteps_ExitsAfterTheLastOne() => UniTask.ToCoroutine(async () => {
            FakeTask _first = new FakeTask("first");
            FakeTask _second = new FakeTask("second");
            m_a.UnloadHook = _steps => _steps.Then(_first).Then(_second);
            await m_flow.GoTo<StateA>();
            m_log.Clear();

            UniTask<TransitionOutcome> _go = m_flow.GoTo<StateB>();
            await TestWait.Frames(3);
            _first.Complete();
            await TestWait.Frames(3);
            Assert.AreEqual(1, _second.StartedCount);
            CollectionAssert.IsEmpty(m_log);

            _second.Complete();
            Assert.AreEqual(TransitionOutcome.Completed, await _go);
            CollectionAssert.AreEqual(new[] { "A.Exit", "B.Enter" }, m_log);
        });

        [UnityTest]
        public IEnumerator OnLoadThrows_Failed_StackUnchanged() => UniTask.ToCoroutine(async () => {
            await m_flow.GoTo<StateA>();
            m_b.LoadHook = _plan => throw new InvalidOperationException("bad plan");
            LogAssert.Expect(LogType.Error, new Regex("bad plan"));

            Assert.AreEqual(TransitionOutcome.Failed, await m_flow.GoTo<StateB>());

            Assert.AreSame(m_a, m_flow.Top);
            CollectionAssert.IsEmpty(m_events);
        });
        #endregion

        // =================================================
        #region Loading events
        [UnityTest]
        public IEnumerator Events_WithLoads_StartedProgressEnded() => UniTask.ToCoroutine(async () => {
            FakeTask _task = new FakeTask("t");
            m_a.LoadHook = _plan => _plan.Then(_task);
            m_a.EnterHook = () => m_events.Add("enter");
            m_flow.TransitionCompleted += _t => m_events.Add("completed");

            UniTask<TransitionOutcome> _go = m_flow.GoTo<StateA>();
            await TestWait.Frames(3);
            CollectionAssert.AreEqual(new[] { "started:StateA" }, m_events);
            CollectionAssert.AreEqual(new[] { 0f }, m_progress);

            _task.Report(0.5f);
            await TestWait.Frames(3);
            CollectionAssert.AreEqual(new[] { 0f, 0.5f }, m_progress);

            _task.Complete();
            await _go;
            CollectionAssert.AreEqual(new[] { 0f, 0.5f, 1f }, m_progress);
            CollectionAssert.AreEqual(new[] { "started:StateA", "enter", "ended", "completed" }, m_events);

            await TestWait.Frames(3);
            Assert.AreEqual(3, m_progress.Count);
        });

        [UnityTest]
        public IEnumerator Events_WithoutLoads_NotRaised() => UniTask.ToCoroutine(async () => {
            await m_flow.GoTo<StateA>();
            await m_flow.GoTo<StateP>();
            await m_flow.Close();

            CollectionAssert.IsEmpty(m_events);
            CollectionAssert.IsEmpty(m_progress);
        });

        [UnityTest]
        public IEnumerator Events_OnlyExitWork_NotRaisedUnlessAsked() => UniTask.ToCoroutine(async () => {
            m_p.UnloadHook = _steps => _steps.Then(_load => UniTask.CompletedTask);
            await m_flow.GoTo<StateA>();
            await m_flow.GoTo<StateP>();
            await m_flow.Close();
            CollectionAssert.IsEmpty(m_events);

            m_flow.DefineClose<StateP>(_plan => _plan.ShowLoading = true);
            await m_flow.GoTo<StateP>();
            await m_flow.Close();
            CollectionAssert.AreEqual(new[] { "started:StateA", "ended" }, m_events);
        });

        [UnityTest]
        public IEnumerator Events_ShowLoadingFalse_NotRaised() => UniTask.ToCoroutine(async () => {
            m_a.LoadHook = _plan => {
                _plan.Then(_load => UniTask.CompletedTask);
                _plan.ShowLoading = false;
            };

            Assert.AreEqual(TransitionOutcome.Completed, await m_flow.GoTo<StateA>());

            CollectionAssert.IsEmpty(m_events);
            CollectionAssert.IsEmpty(m_progress);
        });

        [UnityTest]
        public IEnumerator Events_WaitForContinue_RaisedWithFullProgress() => UniTask.ToCoroutine(async () => {
            m_a.LoadHook = _plan => {
                _plan.Then(_load => UniTask.CompletedTask);
                _plan.WaitForContinue = true;
            };
            float _progressWhenWaiting = -1f;
            m_flow.WaitingForContinue += () => _progressWhenWaiting = m_progress[m_progress.Count - 1];

            UniTask<TransitionOutcome> _go = m_flow.GoTo<StateA>();
            await TestWait.Until(() => m_events.Contains("waiting"));
            Assert.AreEqual(1f, _progressWhenWaiting);
            CollectionAssert.AreEqual(new[] { "started:StateA", "waiting" }, m_events);

            m_flow.Continue();
            Assert.AreEqual(TransitionOutcome.Completed, await _go);
            CollectionAssert.AreEqual(new[] { "started:StateA", "waiting", "ended" }, m_events);
        });

        [UnityTest]
        public IEnumerator Events_FailureThenRetry_EndedOnlyOnce() => UniTask.ToCoroutine(async () => {
            FakeTask _task = new FakeTask("t");
            m_a.LoadHook = _plan => _plan.Then(_task);

            UniTask<TransitionOutcome> _go = m_flow.GoTo<StateA>();
            await TestWait.Frames(3);
            _task.Fail(new Exception("boom"));
            Assert.AreEqual(TransitionOutcome.Failed, await _go);
            CollectionAssert.AreEqual(new[] { "started:StateA" }, m_events);

            UniTask<TransitionOutcome> _retry = m_flow.Retry();
            await TestWait.Frames(3);
            _task.Report(0.5f);
            await TestWait.Frames(3);
            Assert.AreEqual(0.5f, m_progress[m_progress.Count - 1]);
            _task.Complete();
            Assert.AreEqual(TransitionOutcome.Completed, await _retry);
            CollectionAssert.AreEqual(new[] { "started:StateA", "ended" }, m_events);
        });

        [UnityTest]
        public IEnumerator Events_FailureThenOtherRequest_EndedBeforeNext() => UniTask.ToCoroutine(async () => {
            FakeTask _task = new FakeTask("t");
            m_a.LoadHook = _plan => _plan.Then(_task);
            m_b.LoadHook = _plan => _plan.Then(_load => UniTask.CompletedTask);

            UniTask<TransitionOutcome> _go = m_flow.GoTo<StateA>();
            await TestWait.Frames(3);
            _task.Fail(new Exception("boom"));
            await _go;
            await m_flow.GoTo<StateB>();

            CollectionAssert.AreEqual(new[] { "started:StateA", "ended", "started:StateB", "ended" }, m_events);
        });

        [UnityTest]
        public IEnumerator Events_Dispose_EndedOnce() => UniTask.ToCoroutine(async () => {
            FakeTask _task = new FakeTask("t");
            m_a.LoadHook = _plan => _plan.Then(_task);

            UniTask<TransitionOutcome> _go = m_flow.GoTo<StateA>();
            await TestWait.Frames(3);
            m_flow.Dispose();
            Assert.AreEqual(TransitionOutcome.Cancelled, await _go);

            CollectionAssert.AreEqual(new[] { "started:StateA", "ended" }, m_events);
        });

        [UnityTest]
        public IEnumerator Events_DisposeAfterFailure_Ended() => UniTask.ToCoroutine(async () => {
            FakeTask _task = new FakeTask("t");
            m_a.LoadHook = _plan => _plan.Then(_task);

            UniTask<TransitionOutcome> _go = m_flow.GoTo<StateA>();
            await TestWait.Frames(3);
            _task.Fail(new Exception("boom"));
            await _go;
            m_flow.Dispose();

            CollectionAssert.AreEqual(new[] { "started:StateA", "ended" }, m_events);
        });

        [UnityTest]
        public IEnumerator Events_ThrowingSubscriber_LoggedAndTransitionCompletes() => UniTask.ToCoroutine(async () => {
            m_a.LoadHook = _plan => _plan.Then(_load => UniTask.CompletedTask);
            m_flow.LoadingStarted += _state => throw new Exception("bad screen");
            LogAssert.Expect(LogType.Error, new Regex("bad screen"));

            Assert.AreEqual(TransitionOutcome.Completed, await m_flow.GoTo<StateA>());
            CollectionAssert.AreEqual(new[] { "started:StateA", "ended" }, m_events);
        });
        #endregion
    }
}
