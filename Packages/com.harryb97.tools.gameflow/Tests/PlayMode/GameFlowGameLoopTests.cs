#if HARRYTOOLS_GAMEFLOW_GAMELOOP
using System.Collections;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using HarryTools.GameLoop;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace HarryTools.GameFlow.Tests {
    public class GameFlowGameLoopTests {
        // ==================== VARIABLES ===================
        private const string LoopX = "GameFlowTest.X";
        private const string LoopY = "GameFlowTest.Y";

        private sealed class LoopA : GameState {
            public readonly List<string> Loops = new List<string>();
            public override StateMode Mode => StateMode.Replace;
            public override IReadOnlyList<string> LoopsPausedWhileCovered => Loops;
        }

        private sealed class LoopP : GameState {
            public readonly List<string> Loops = new List<string>();
            public override StateMode Mode => StateMode.Stack;
            public override IReadOnlyList<string> LoopsPausedWhileCovered => Loops;
        }

        private sealed class LoopQ : GameState {
            public override StateMode Mode => StateMode.Stack;
        }

        private GameFlow m_flow;
        private LoopA m_a;
        private LoopP m_p;
        private LoopQ m_q;
        private Loop m_x;
        private Loop m_y;

        [SetUp]
        public void SetUp() {
            m_x = new Loop(LoopX);
            m_y = new Loop(LoopY);
            LoopSystem.AddLoop(m_x);
            LoopSystem.AddLoop(m_y);
            m_flow = new GameFlow();
            m_a = new LoopA();
            m_p = new LoopP();
            m_q = new LoopQ();
            m_flow.Register(m_a);
            m_flow.Register(m_p);
            m_flow.Register(m_q);
        }

        [TearDown]
        public void TearDown() {
            m_flow.Dispose();
            LoopSystem.RemoveLoop(LoopX);
            LoopSystem.RemoveLoop(LoopY);
        }

        // ==================== METHODS ====================
        private async UniTask Boot() {
            Assert.AreEqual(TransitionOutcome.Completed, await m_flow.GoTo<LoopA>());
        }

        // =================================================
        #region Pausing
        [UnityTest]
        public IEnumerator Cover_PausesDeclaredLoops_UncoverResumes() => UniTask.ToCoroutine(async () => {
            m_a.Loops.Add(LoopX);
            await Boot();
            Assert.IsFalse(m_x.IsPaused);

            Assert.AreEqual(TransitionOutcome.Completed, await m_flow.GoTo<LoopP>());
            Assert.IsTrue(m_x.IsPaused);
            Assert.IsFalse(m_y.IsPaused);

            Assert.AreEqual(TransitionOutcome.Completed, await m_flow.Close());
            Assert.IsFalse(m_x.IsPaused);
        });

        [UnityTest]
        public IEnumerator AlreadyPausedLoop_StaysPausedAfterUncover() => UniTask.ToCoroutine(async () => {
            m_a.Loops.Add(LoopX);
            m_a.Loops.Add(LoopY);
            await Boot();
            m_x.IsPaused = true;

            await m_flow.GoTo<LoopP>();
            Assert.IsTrue(m_x.IsPaused);
            Assert.IsTrue(m_y.IsPaused);

            await m_flow.Close();
            Assert.IsTrue(m_x.IsPaused);
            Assert.IsFalse(m_y.IsPaused);
        });

        [UnityTest]
        public IEnumerator MissingLoop_IgnoredSilently() => UniTask.ToCoroutine(async () => {
            m_a.Loops.Add("GameFlowTest.Missing");
            m_a.Loops.Add(LoopX);
            await Boot();

            Assert.AreEqual(TransitionOutcome.Completed, await m_flow.GoTo<LoopP>());
            Assert.IsTrue(m_x.IsPaused);
            Assert.AreEqual(TransitionOutcome.Completed, await m_flow.Close());
            Assert.IsFalse(m_x.IsPaused);
            LogAssert.NoUnexpectedReceived();
        });

        [UnityTest]
        public IEnumerator LoopRemovedAndReAdded_UncoverResumesTheNewOne() => UniTask.ToCoroutine(async () => {
            m_a.Loops.Add(LoopX);
            await Boot();
            await m_flow.GoTo<LoopP>();
            Assert.IsTrue(m_x.IsPaused);

            LoopSystem.RemoveLoop(LoopX);
            Loop _replacement = new Loop(LoopX);
            _replacement.IsPaused = true;
            LoopSystem.AddLoop(_replacement);

            await m_flow.Close();
            Assert.IsFalse(_replacement.IsPaused);
        });

        [UnityTest]
        public IEnumerator CoveredStateExitsOnReplace_LoopsResumed() => UniTask.ToCoroutine(async () => {
            m_a.Loops.Add(LoopX);
            await Boot();
            await m_flow.GoTo<LoopP>();
            Assert.IsTrue(m_x.IsPaused);

            Assert.AreEqual(TransitionOutcome.Completed, await m_flow.GoTo<LoopA>());
            Assert.IsFalse(m_x.IsPaused);
        });

        [UnityTest]
        public IEnumerator SameLoopDeclaredByTwoStackedStates_ResumedWhenBottomUncovered() => UniTask.ToCoroutine(async () => {
            m_a.Loops.Add(LoopX);
            m_p.Loops.Add(LoopX);
            await Boot();
            await m_flow.GoTo<LoopP>();
            await m_flow.GoTo<LoopQ>();
            Assert.IsTrue(m_x.IsPaused);

            await m_flow.Close();
            Assert.IsTrue(m_x.IsPaused);

            await m_flow.Close();
            Assert.IsFalse(m_x.IsPaused);
        });

        [UnityTest]
        public IEnumerator Dispose_ResumesLoopsPausedByTheFlow() => UniTask.ToCoroutine(async () => {
            m_a.Loops.Add(LoopX);
            m_a.Loops.Add(LoopY);
            await Boot();
            m_y.IsPaused = true;
            await m_flow.GoTo<LoopP>();
            Assert.IsTrue(m_x.IsPaused);

            m_flow.Dispose();
            Assert.IsFalse(m_x.IsPaused);
            Assert.IsTrue(m_y.IsPaused);
        });
        #endregion
    }
}
#endif
