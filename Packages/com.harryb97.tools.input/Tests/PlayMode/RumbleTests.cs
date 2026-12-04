using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using Object = UnityEngine.Object;

namespace HarryTools.InputTool.Tests {
    /// <summary> Gamepad that records the motor speeds it is given. InputTestFixture keeps its runtime internal, so reading haptic commands is not possible, but SetMotorSpeeds is virtual </summary>
    public class RumbleGamepad : Gamepad {
        public float Low;
        public float High;
        public int Calls;

        public override void SetMotorSpeeds(float _low, float _high) {
            Low = _low;
            High = _high;
            Calls++;
        }
    }

    public class RumbleTests : InputTestFixture {
        // ==================== VARIABLES ===================
        #region Private Variables
        private RumbleGamepad pad;
        private InputActionAsset asset;
        private GameInputSettings settings;
        #endregion

        // ==================== SETUP ====================
        #region Setup
        public override void Setup() {
            base.Setup();
            // The Editor window is rarely focused during a run, and the input system would drop gamepad events from a frame loop test
            InputSystem.settings.backgroundBehavior = UnityEngine.InputSystem.InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = UnityEngine.InputSystem.InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.RegisterLayout<RumbleGamepad>();
            pad = InputSystem.AddDevice<RumbleGamepad>();

            asset = ScriptableObject.CreateInstance<InputActionAsset>();
            asset.name = "RumbleActions";
            asset.AddActionMap("Gameplay").AddAction("Fire", InputActionType.Button, "<Gamepad>/buttonSouth");
            settings = ScriptableObject.CreateInstance<GameInputSettings>();
            settings.Configure(asset, "Gameplay");
            GameInputSettings.Use(settings);
            GameInput.SetSaveStore(new FakeSaveStore());
            GameInput.Initialize();
        }

        public override void TearDown() {
            GameInputSettings.Use(null);
            GameInput.SetSaveStore(null);
            Object.DestroyImmediate(settings);
            Object.DestroyImmediate(asset);
            base.TearDown();
        }

        /// <summary> A button press makes the tracker take the pad as the current gamepad </summary>
        private void ActivatePad() {
            Press(pad.buttonSouth);
            Release(pad.buttonSouth);
            Assert.AreSame(pad, GameInput.Device.CurrentGamepad);
        }
        #endregion

        // ==================== TESTS ====================
        #region Tests
        [Test]
        public void Rumble_Applies_ScaledByIntensity() {
            ActivatePad();
            ControlSettingsData _data = ControlSettingsData.Default;
            _data.vibrationIntensity = 0.5f;
            GameInput.Controls.Set(_data);

            GameInput.Controls.Rumble(0.8f, 0.8f, 5f);

            Assert.AreEqual(0.4f, pad.Low, 0.001f);
            Assert.AreEqual(0.4f, pad.High, 0.001f);
            GameInput.Controls.StopRumble();
            Assert.AreEqual(0f, pad.Low);
            Assert.AreEqual(0f, pad.High);
        }

        [Test]
        public void Rumble_TwoMotors_ScaledByIntensity() {
            ActivatePad();
            ControlSettingsData _data = ControlSettingsData.Default;
            _data.vibrationIntensity = 0.5f;
            GameInput.Controls.Set(_data);

            GameInput.Controls.Rumble(0.8f, 0.4f, 5f);

            Assert.AreEqual(0.4f, pad.Low, 0.001f);
            Assert.AreEqual(0.2f, pad.High, 0.001f);
            GameInput.Controls.StopRumble();
        }

        [Test]
        public void Rumble_ClampsEachMotor() {
            ActivatePad();

            GameInput.Controls.Rumble(2f, -1f, 5f);

            Assert.AreEqual(1f, pad.Low, 0.001f);
            Assert.AreEqual(0f, pad.High, 0.001f);
            GameInput.Controls.StopRumble();
        }

        [Test]
        public void Rumble_Disabled_NoMotor() {
            ActivatePad();
            ControlSettingsData _data = ControlSettingsData.Default;
            _data.vibrationEnabled = false;
            GameInput.Controls.Set(_data);

            GameInput.Controls.Rumble(1f, 1f, 1f);

            Assert.AreEqual(0, pad.Calls, "No motor command may be sent while vibration is disabled");
            Assert.IsFalse(GameInput.Controls.IsRumbling);
        }

        [Test]
        public void Rumble_NoGamepad_NoThrow() {
            Assert.IsNull(GameInput.Device.CurrentGamepad);
            Assert.DoesNotThrow(() => GameInput.Controls.Rumble(1f, 1f, 1f));
            Assert.DoesNotThrow(() => GameInput.Controls.StopRumble());
            Assert.AreEqual(0, pad.Calls);
        }

        [Test]
        public void Rumble_NewCall_ReplacesPrevious() {
            ActivatePad();
            GameInput.Controls.Rumble(1f, 1f, 5f);
            GameInput.Controls.Rumble(0.25f, 0.25f, 5f);
            Assert.AreEqual(0.25f, pad.Low, 0.001f);
            GameInput.Controls.StopRumble();
        }

        [Test]
        public void FocusLost_Pauses_FocusRegained_Resumes() {
            ActivatePad();
            float _now = 10f;
            RumbleDriver.Clock = () => _now;
            try {
                GameInput.Controls.Rumble(1f, 0.5f, 2f);
                _now = 11f;

                GameInput.Controls.HandleFocusChanged(false);
                Assert.AreEqual(0f, pad.Low);
                Assert.AreEqual(0f, pad.High);
                Assert.IsTrue(GameInput.Controls.IsRumbling);
                Assert.IsFalse(GameInput.Controls.IsRumblePaused, "Focus loss is not the user pause");

                _now = 40f;
                GameInput.Controls.TickRumble();
                Assert.IsTrue(GameInput.Controls.IsRumbling);

                GameInput.Controls.HandleFocusChanged(true);
                Assert.AreEqual(1f, pad.Low, 0.001f);
                Assert.AreEqual(0.5f, pad.High, 0.001f);

                _now = 40.9f;
                GameInput.Controls.TickRumble();
                Assert.IsTrue(GameInput.Controls.IsRumbling);
                _now = 41.01f;
                GameInput.Controls.TickRumble();
                Assert.IsFalse(GameInput.Controls.IsRumbling);
                Assert.AreEqual(0f, pad.Low);
            } finally {
                RumbleDriver.Clock = () => Time.unscaledTime;
                GameInput.Controls.StopRumble();
            }
        }

        [Test]
        public void FocusRegained_UserPaused_StaysPaused() {
            ActivatePad();
            GameInput.Controls.Rumble(1f, 1f, 5f);
            GameInput.Controls.PauseRumble();

            GameInput.Controls.HandleFocusChanged(false);
            GameInput.Controls.HandleFocusChanged(true);

            Assert.AreEqual(0f, pad.Low);
            Assert.AreEqual(0f, pad.High);
            Assert.IsTrue(GameInput.Controls.IsRumblePaused);
            GameInput.Controls.StopRumble();
        }

        [Test]
        public void UserResume_WhileUnfocused_StaysSilent() {
            ActivatePad();
            GameInput.Controls.Rumble(1f, 1f, 5f);
            GameInput.Controls.PauseRumble();
            GameInput.Controls.HandleFocusChanged(false);

            GameInput.Controls.ResumeRumble();
            Assert.AreEqual(0f, pad.Low);
            Assert.IsFalse(GameInput.Controls.IsRumblePaused);

            GameInput.Controls.HandleFocusChanged(true);
            Assert.AreEqual(1f, pad.Low, 0.001f);
            GameInput.Controls.StopRumble();
        }

        [Test]
        public void Pause_StopsMotors_ResumeKeepsRemaining() {
            ActivatePad();
            float _now = 10f;
            RumbleDriver.Clock = () => _now;
            try {
                GameInput.Controls.Rumble(0.6f, 0.3f, 2f);
                _now = 11f;
                GameInput.Controls.PauseRumble();
                Assert.AreEqual(0f, pad.Low);
                Assert.AreEqual(0f, pad.High);
                Assert.IsTrue(GameInput.Controls.IsRumblePaused);

                _now = 50f;
                GameInput.Controls.TickRumble();
                Assert.IsTrue(GameInput.Controls.IsRumbling);

                GameInput.Controls.ResumeRumble();
                Assert.AreEqual(0.6f, pad.Low, 0.001f);
                Assert.AreEqual(0.3f, pad.High, 0.001f);
                Assert.IsFalse(GameInput.Controls.IsRumblePaused);

                _now = 50.9f;
                GameInput.Controls.TickRumble();
                Assert.IsTrue(GameInput.Controls.IsRumbling);
                _now = 51.01f;
                GameInput.Controls.TickRumble();
                Assert.IsFalse(GameInput.Controls.IsRumbling);
                Assert.AreEqual(0f, pad.Low);
            } finally {
                RumbleDriver.Clock = () => Time.unscaledTime;
                GameInput.Controls.StopRumble();
            }
        }

        [Test]
        public void Rumble_WhilePaused_PendingUntilResume() {
            ActivatePad();
            GameInput.Controls.PauseRumble();
            pad.Calls = 0;

            GameInput.Controls.Rumble(0.5f, 0.5f, 1f);
            Assert.AreEqual(0, pad.Calls);
            Assert.AreEqual(0f, pad.Low);
            Assert.IsTrue(GameInput.Controls.IsRumbling);

            GameInput.Controls.ResumeRumble();
            Assert.AreEqual(0.5f, pad.Low, 0.001f);
            Assert.AreEqual(0.5f, pad.High, 0.001f);
            GameInput.Controls.StopRumble();
        }

        [Test]
        public void Pause_WithoutRumble_ThenRumble_Pending() {
            ActivatePad();
            GameInput.Controls.PauseRumble();
            GameInput.Controls.Rumble(0.5f, 0.5f, 1f);
            Assert.AreEqual(0f, pad.Low);
            GameInput.Controls.ResumeRumble();
            Assert.AreEqual(0.5f, pad.Low, 0.001f);
            GameInput.Controls.StopRumble();
        }

        [Test]
        public void Stop_WhilePaused_DropsPending_StaysPaused() {
            ActivatePad();
            GameInput.Controls.Rumble(1f, 1f, 5f);
            GameInput.Controls.PauseRumble();
            GameInput.Controls.StopRumble();
            Assert.IsFalse(GameInput.Controls.IsRumbling);
            Assert.IsTrue(GameInput.Controls.IsRumblePaused);

            GameInput.Controls.ResumeRumble();
            Assert.AreEqual(0f, pad.Low);
            Assert.IsFalse(GameInput.Controls.IsRumbling);
        }

        [Test]
        public void Pause_Twice_ResumeOnce() {
            ActivatePad();
            GameInput.Controls.Rumble(1f, 1f, 5f);
            GameInput.Controls.PauseRumble();
            GameInput.Controls.PauseRumble();
            GameInput.Controls.ResumeRumble();
            Assert.AreEqual(1f, pad.Low, 0.001f);
            Assert.IsFalse(GameInput.Controls.IsRumblePaused);
            GameInput.Controls.StopRumble();
        }

        [Test]
        public void Disconnect_WhilePaused_DropsPending() {
            ActivatePad();
            GameInput.Controls.Rumble(1f, 1f, 5f);
            GameInput.Controls.PauseRumble();
            InputSystem.RemoveDevice(pad);
            Assert.IsFalse(GameInput.Controls.IsRumbling);

            RumbleGamepad _other = InputSystem.AddDevice<RumbleGamepad>();
            Press(_other.buttonSouth);
            Release(_other.buttonSouth);
            Assert.AreSame(_other, GameInput.Device.CurrentGamepad);
            _other.Calls = 0;

            GameInput.Controls.ResumeRumble();

            Assert.AreEqual(0, _other.Calls);
            Assert.AreEqual(0f, _other.Low);
            Assert.IsFalse(GameInput.Controls.IsRumbling);
        }

        [Test]
        public void Resume_NoGamepad_DropsPending() {
            ActivatePad();
            GameInput.Controls.Rumble(1f, 1f, 5f);
            GameInput.Controls.PauseRumble();
            InputSystem.RemoveDevice(pad);
            GameInput.Controls.ResumeRumble();
            Assert.IsFalse(GameInput.Controls.IsRumbling);
        }

        [Test]
        public void DisableVibration_WhilePaused_DropsPending() {
            ActivatePad();
            GameInput.Controls.Rumble(1f, 1f, 5f);
            GameInput.Controls.PauseRumble();
            ControlSettingsData _data = ControlSettingsData.Default;
            _data.vibrationEnabled = false;
            GameInput.Controls.Set(_data);
            Assert.IsFalse(GameInput.Controls.IsRumbling);

            GameInput.Controls.Set(ControlSettingsData.Default);
            pad.Calls = 0;
            GameInput.Controls.ResumeRumble();
            Assert.AreEqual(0, pad.Calls);
            Assert.AreEqual(0f, pad.Low);
        }

        [Test]
        public void Reinitialize_AfterQuittingWhilePaused_NotPaused() {
            ActivatePad();
            GameInput.Controls.PauseRumble();
            Assert.IsTrue(GameInput.Controls.IsRumblePaused);

            GameInput.HandleQuitting();
            GameInput.ResetState();
            GameInput.Initialize();

            Assert.IsFalse(GameInput.Controls.IsRumblePaused);
        }

        [Test]
        public void Quitting_StopsRumble() {
            ActivatePad();
            GameInput.Controls.Rumble(1f, 1f, 5f);
            GameInput.HandleQuitting();
            Assert.IsFalse(GameInput.Controls.IsRumbling);
            Assert.AreEqual(0f, pad.Low);
        }

        [Test]
        public void Rumble_GamepadRemoved_StopsWithoutThrowing() {
            ActivatePad();
            GameInput.Controls.Rumble(1f, 1f, 5f);
            Assert.IsTrue(GameInput.Controls.IsRumbling);
            Assert.DoesNotThrow(() => InputSystem.RemoveDevice(pad));
            Assert.IsFalse(GameInput.Controls.IsRumbling, "Disconnecting the pad ends the rumble and its timer");
            Assert.DoesNotThrow(() => GameInput.Controls.StopRumble());
        }

        // A frame loop test cannot deliver input events (the test input runtime drops them once a frame passes), so the clock is replaced and the runner tick is called by hand
        [Test]
        public void Rumble_StopsAfterDuration() {
            ActivatePad();
            float _now = 10f;
            RumbleDriver.Clock = () => _now;
            try {
                GameInput.Controls.Rumble(1f, 1f, 0.1f);
                Assert.AreEqual(1f, pad.Low);

                _now += 0.05f;
                GameInput.Controls.TickRumble();
                Assert.AreEqual(1f, pad.Low);

                _now += 0.1f;
                GameInput.Controls.TickRumble();
                Assert.AreEqual(0f, pad.Low);
                Assert.AreEqual(0f, pad.High);
            } finally {
                RumbleDriver.Clock = () => Time.unscaledTime;
            }
        }
        #endregion
    }
}
