using System;
using System.Collections;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace HarryTools.InputTool.Tests {
    public class SpecialPressRunnerTests : InputTestFixture {
        // ==================== VARIABLES ===================
        #region Variables
        private Keyboard keyboard;
        private InputAction action;
        private float savedTimeScale;
        #endregion

        // ==================== SETUP ====================
        #region Setup
        public override void Setup() {
            base.Setup();
            InputSystem.settings.backgroundBehavior = UnityEngine.InputSystem.InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = UnityEngine.InputSystem.InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            keyboard = InputSystem.AddDevice<Keyboard>();
            action = new InputAction("Hold", InputActionType.Button, "<Keyboard>/space");
            action.Enable();
            savedTimeScale = Time.timeScale;
        }

        public override void TearDown() {
            Time.timeScale = savedTimeScale;
            SpecialPress.ClearRunning();
            action.Disable();
            action.Dispose();
            base.TearDown();
        }
        #endregion

        // ==================== TESTS ====================
        #region Tests
        [UnityTest]
        public IEnumerator Runner_ScaledTime_PausedByTimeScale() {
            HoldPress _press = new HoldPress(action, 10f);
            _press.Start();
            Press(keyboard.spaceKey);
            Time.timeScale = 0f;
            yield return null;
            yield return null;
            yield return null;
            Assert.AreEqual(0f, _press.Progress, 0.00001f);
            Time.timeScale = 1f;
            yield return null;
            yield return null;
            Assert.Greater(_press.Progress, 0f);
            _press.Stop();
        }

        [UnityTest]
        public IEnumerator Runner_ScaledTime_ReleaseWhilePaused_KeepsHoldProgress() {
            HoldPress _press = new HoldPress(action, 10f);
            _press.Start();
            Press(keyboard.spaceKey);
            yield return null;
            yield return null;
            yield return null;
            Time.timeScale = 0f;
            yield return null;
            float _frozen = _press.Progress;
            Assert.Greater(_frozen, 0f);

            Release(keyboard.spaceKey);
            yield return null;
            yield return null;
            Assert.AreEqual(_frozen, _press.Progress, 0.00001f, "Releasing while time is stopped must not reset the hold");
            _press.Stop();
        }

        [UnityTest]
        public IEnumerator Runner_ScaledTime_PressWhilePaused_DoesNotAdvanceMash() {
            MashPress _press = new MashPress(action, 0.5f, 0f);
            int _won = 0;
            _press.Won += () => _won++;
            _press.Start();
            Time.timeScale = 0f;
            yield return null;
            for (int i = 0; i < 4; i++) {
                Press(keyboard.spaceKey);
                yield return null;
                Release(keyboard.spaceKey);
                yield return null;
            }
            Assert.AreEqual(0f, _press.Progress, 0.00001f);
            Assert.AreEqual(0, _won);
            _press.Stop();
        }

        [UnityTest]
        public IEnumerator Runner_ScaledTime_PressWhilePaused_DoesNotJudgeTimedPress() {
            TimedPress _press = new TimedPress(action, 100f, 1f, 2f);
            _press.Start();
            Time.timeScale = 0f;
            yield return null;
            Press(keyboard.spaceKey);
            yield return null;
            Release(keyboard.spaceKey);
            yield return null;
            Assert.IsTrue(_press.IsRunning);
            Assert.AreEqual(TimedResult.None, _press.Result);
            Assert.AreEqual(0f, _press.Elapsed, 0.00001f);
            _press.Stop();
        }

        [UnityTest]
        public IEnumerator Runner_Paused_Freezes() {
            HoldPress _press = new HoldPress(action, 10f);
            _press.Start();
            _press.Paused = true;
            Press(keyboard.spaceKey);
            yield return null;
            yield return null;
            Assert.AreEqual(0f, _press.Progress, 0.00001f);
            _press.Paused = false;
            yield return null;
            yield return null;
            Assert.Greater(_press.Progress, 0f);
            _press.Stop();
        }

        [UnityTest]
        public IEnumerator Runner_UnscaledTime_IgnoresTimeScale() {
            HoldPress _press = new HoldPress(action, 10f) { UseUnscaledTime = true };
            _press.Start();
            Press(keyboard.spaceKey);
            Time.timeScale = 0f;
            yield return null;
            yield return null;
            yield return null;
            Assert.Greater(_press.Progress, 0f);
            _press.Stop();
        }

        [UnityTest]
        public IEnumerator Runner_Completes_FiresOnceAndUnregisters() {
            HoldPress _press = new HoldPress(action, 0.0001f) { UseUnscaledTime = true };
            int _count = 0;
            _press.Completed += () => _count++;
            _press.Start();
            Press(keyboard.spaceKey);
            for (int i = 0; i < 5; i++) yield return null;
            Assert.AreEqual(1, _count);
            Assert.IsFalse(_press.IsRunning);
            Assert.AreEqual(0, SpecialPress.RunningCount);
        }

        [UnityTest]
        public IEnumerator Runner_StopOthersWhileTicking_IsSafe() {
            HoldPress _a = new HoldPress(action, 0.0001f) { UseUnscaledTime = true };
            HoldPress _b = new HoldPress(action, 10f);
            HoldPress _c = new HoldPress(action, 10f);
            // The first press stops the other two from inside its callback, while the real walk is running
            _a.Completed += () => { _b.Stop(); _c.Stop(); };
            _a.Start();
            _b.Start();
            _c.Start();
            Press(keyboard.spaceKey);
            for (int i = 0; i < 3; i++) yield return null;
            Assert.IsFalse(_a.IsRunning);
            Assert.IsFalse(_b.IsRunning);
            Assert.IsFalse(_c.IsRunning);
            Assert.AreEqual(0, SpecialPress.RunningCount);
        }

        [UnityTest]
        public IEnumerator Runner_CallbackThrows_OthersKeepTicking() {
            HoldPress _a = new HoldPress(action, 0.0001f) { UseUnscaledTime = true };
            HoldPress _b = new HoldPress(action, 100f) { UseUnscaledTime = true };
            _a.Completed += () => throw new InvalidOperationException("boom");
            _a.Start();
            _b.Start();
            LogAssert.Expect(LogType.Exception, new Regex("boom"));
            Press(keyboard.spaceKey);
            yield return null;
            yield return null;
            float _first = _b.Progress;
            yield return null;
            Assert.IsFalse(_a.IsRunning);
            Assert.IsTrue(_b.IsRunning);
            Assert.Greater(_first, 0f);
            Assert.Greater(_b.Progress, _first, "The walk must keep ticking after a callback threw");
            _b.Stop();
        }

        [UnityTest]
        public IEnumerator Runner_ClearRunningInCallback_IsSafe() {
            HoldPress _a = new HoldPress(action, 0.0001f) { UseUnscaledTime = true };
            HoldPress _b = new HoldPress(action, 10f);
            HoldPress _c = new HoldPress(action, 10f);
            _a.Completed += SpecialPress.ClearRunning;
            _a.Start();
            _b.Start();
            _c.Start();
            Press(keyboard.spaceKey);
            for (int i = 0; i < 3; i++) yield return null;
            Assert.AreEqual(0, SpecialPress.RunningCount);
            Assert.IsFalse(_b.IsRunning);
            Assert.IsFalse(_c.IsRunning);
        }

        [UnityTest]
        public IEnumerator Runner_StopDuringTick_IsSafe() {
            HoldPress _a = new HoldPress(action, 0.0001f) { UseUnscaledTime = true };
            HoldPress _b = new HoldPress(action, 10f);
            _a.Completed += () => _b.Stop();
            _a.Start();
            _b.Start();
            Press(keyboard.spaceKey);
            for (int i = 0; i < 3; i++) yield return null;
            Assert.IsFalse(_a.IsRunning);
            Assert.IsFalse(_b.IsRunning);
            Assert.AreEqual(0, SpecialPress.RunningCount);
        }

        [UnityTest]
        public IEnumerator Runner_NoAllocations() {
            HoldPress _a = new HoldPress(action, 100f);
            MashPress _b = new MashPress(action, 0.001f, 0.01f);
            TimedPress _c = new TimedPress(action, 100f, 1f, 2f);
            _a.Start();
            _b.Start();
            _c.Start();
            // No key press here: a press would end the timed one during warm-up
            yield return null;
            SpecialPress.TickAll();
            Assert.AreEqual(3, SpecialPress.RunningCount);

            long _before = GC.GetAllocatedBytesForCurrentThread();
            SpecialPress.TickAll();
            long _after = GC.GetAllocatedBytesForCurrentThread();

            Assert.AreEqual(0, _after - _before);
            Assert.AreEqual(3, SpecialPress.RunningCount);
            _a.Stop();
            _b.Stop();
            _c.Stop();
        }
        #endregion
    }
}
