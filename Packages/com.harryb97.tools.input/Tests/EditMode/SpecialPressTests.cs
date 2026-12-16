using NUnit.Framework;
using UnityEngine.InputSystem;

namespace HarryTools.InputTool.Tests {
    public class SpecialPressTests {
        // ==================== HOLD ====================
        #region Hold
        [Test]
        public void Hold_CompletesAfterDuration() {
            HoldPress _press = new HoldPress((InputAction)null, 1f);
            int _count = 0;
            _press.Completed += () => _count++;

            _press.Step(0.5f, true, true);
            _press.Step(0.5f, false, true);
            _press.Step(0.5f, false, true);

            Assert.AreEqual(1f, _press.Progress, 0.0001f);
            Assert.AreEqual(1, _count);
        }

        [Test]
        public void Hold_ReleaseResets() {
            HoldPress _press = new HoldPress((InputAction)null, 1f);
            _press.Step(0.6f, true, true);
            _press.Step(0.1f, false, false);
            Assert.AreEqual(0f, _press.Progress, 0.0001f);
        }

        [Test]
        public void Hold_ReleaseDecays() {
            HoldPress _press = new HoldPress((InputAction)null, 1f, 2f);
            _press.Step(0.6f, true, true);
            _press.Step(0.1f, false, false);
            Assert.AreEqual(0.4f, _press.Progress, 0.0001f);
        }

        [Test]
        public void Hold_Completed_StopsRunning() {
            HoldPress _press = new HoldPress((InputAction)null, 1f);
            _press.Start();
            Assert.IsTrue(_press.IsRunning);
            _press.Step(1f, true, true);
            Assert.IsFalse(_press.IsRunning);
        }
        #endregion

        // ==================== MASH ====================
        #region Mash
        [Test]
        public void Mash_WinsAtOne() {
            MashPress _press = new MashPress((InputAction)null, 0.25f, 0f);
            int _won = 0;
            int _lost = 0;
            _press.Won += () => _won++;
            _press.Lost += () => _lost++;

            for (int i = 0; i < 4; i++) _press.Step(0.01f, true, true);
            _press.Step(0.01f, true, true);

            Assert.AreEqual(1f, _press.Progress, 0.0001f);
            Assert.AreEqual(1, _won);
            Assert.AreEqual(0, _lost);
        }

        [Test]
        public void Mash_Decays() {
            MashPress _press = new MashPress((InputAction)null, 0.5f, 0.4f);
            _press.Step(0f, true, true);
            Assert.AreEqual(0.5f, _press.Progress, 0.0001f);
            _press.Step(0.5f, false, false);
            Assert.AreEqual(0.3f, _press.Progress, 0.0001f);
        }

        [Test]
        public void Mash_TimeLimit_Loses() {
            MashPress _press = new MashPress((InputAction)null, 0.1f, 0f, 2f);
            int _lost = 0;
            _press.Lost += () => _lost++;

            _press.Step(1f, false, false);
            Assert.AreEqual(1f, _press.RemainingTime, 0.0001f);
            _press.Step(1.5f, false, false);
            _press.Step(1f, false, false);

            Assert.AreEqual(0f, _press.RemainingTime, 0.0001f);
            Assert.AreEqual(1, _lost);
        }

        [Test]
        public void Mash_NoLimit_NeverLoses() {
            MashPress _press = new MashPress((InputAction)null, 0.1f, 0f);
            int _lost = 0;
            _press.Lost += () => _lost++;
            _press.Step(1000f, false, false);
            Assert.AreEqual(0, _lost);
            Assert.AreEqual(0f, _press.RemainingTime);
        }
        #endregion

        // ==================== TIMED ====================
        #region Timed
        private static TimedResult Run(float _pressAt) {
            TimedPress _press = new TimedPress((InputAction)null, 2f, 0.2f, 0.6f);
            TimedResult _result = TimedResult.None;
            int _count = 0;
            _press.Finished += _r => { _result = _r; _count++; };
            _press.Step(_pressAt, true, true);
            Assert.AreEqual(1, _count);
            Assert.AreEqual(_result, _press.Result);
            return _result;
        }

        [Test] public void Timed_Perfect() => Assert.AreEqual(TimedResult.Perfect, Run(1.05f));
        [Test] public void Timed_Good() => Assert.AreEqual(TimedResult.Good, Run(1.25f));
        [Test] public void Timed_EarlyMiss() => Assert.AreEqual(TimedResult.Miss, Run(0.3f));

        [Test]
        public void Timed_NoPress_Miss() {
            TimedPress _press = new TimedPress((InputAction)null, 2f, 0.2f, 0.6f);
            int _count = 0;
            _press.Finished += _ => _count++;
            _press.Step(1f, false, false);
            Assert.AreEqual(TimedResult.None, _press.Result);
            Assert.AreEqual(1f, _press.Remaining, 0.0001f);
            _press.Step(1.5f, false, false);
            _press.Step(1f, true, true);
            Assert.AreEqual(TimedResult.Miss, _press.Result);
            Assert.AreEqual(1, _count);
        }
        #endregion
    }
}
