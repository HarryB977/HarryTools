using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.XInput;
using UnityEngine.TestTools.Constraints;
using Is = NUnit.Framework.Is;

namespace HarryTools.InputTool.Tests {
    public class DeviceTrackerTests : InputTestFixture {
        // ==================== VARIABLES ===================
        #region Private Variables
        private DeviceTracker tracker;
        private int changes;
        private DeviceKind lastFrom;
        private DeviceKind lastTo;
        private Gamepad lastDisconnected;
        private int disconnects;
        #endregion

        // ==================== SETUP ====================
        #region Setup
        public override void Setup() {
            base.Setup();
            changes = 0;
            disconnects = 0;
            lastDisconnected = null;
            tracker = new DeviceTracker(10f, 0.3f);
            tracker.Changed += (_from, _to) => {
                changes++;
                lastFrom = _from;
                lastTo = _to;
            };
            tracker.GamepadDisconnected += _pad => {
                disconnects++;
                lastDisconnected = _pad;
            };
        }

        public override void TearDown() {
            tracker.Dispose();
            base.TearDown();
        }
        #endregion

        // ==================== TESTS ====================
        #region Tests
        [Test]
        public void Starts_AsKeyboardMouse() {
            Assert.AreEqual(DeviceKind.KeyboardMouse, tracker.Current);
            Assert.IsFalse(tracker.IsGamepad);
            Assert.IsNull(tracker.CurrentGamepad);
        }

        [Test]
        public void GamepadButton_SwitchesToKind() {
            XInputControllerWindows _pad = InputSystem.AddDevice<XInputControllerWindows>();
            Press(_pad.buttonSouth);

            Assert.AreEqual(1, changes);
            Assert.AreEqual(DeviceKind.KeyboardMouse, lastFrom);
            Assert.AreEqual(DeviceKind.Xbox, lastTo);
            Assert.AreEqual(DeviceKind.Xbox, tracker.Current);
            Assert.IsTrue(tracker.IsGamepad);
            Assert.AreSame(_pad, tracker.CurrentGamepad);
        }

        [Test]
        public void StickBelowDeadzone_NoSwitch() {
            Gamepad _pad = InputSystem.AddDevice<Gamepad>();
            Move(_pad.leftStick, new Vector2(0.2f, 0f));
            Assert.AreEqual(DeviceKind.KeyboardMouse, tracker.Current);
            Assert.AreEqual(0, changes);
        }

        [Test]
        public void StickAboveDeadzone_Switches() {
            Gamepad _pad = InputSystem.AddDevice<Gamepad>();
            Move(_pad.leftStick, new Vector2(0.5f, 0f));
            Assert.AreEqual(DeviceKind.Generic, tracker.Current);
        }

        [Test]
        public void MouseJitter_NoSwitch() {
            Gamepad _pad = InputSystem.AddDevice<Gamepad>();
            Mouse _mouse = InputSystem.AddDevice<Mouse>();
            Press(_pad.buttonSouth);
            for (int i = 0; i < 3; i++) MouseDelta(_mouse, new Vector2(2f, 0f));
            Assert.AreEqual(DeviceKind.Generic, tracker.Current);
        }

        [Test]
        public void MouseMoveOverThreshold_Switches() {
            Gamepad _pad = InputSystem.AddDevice<Gamepad>();
            Mouse _mouse = InputSystem.AddDevice<Mouse>();
            Press(_pad.buttonSouth);
            MouseDelta(_mouse, new Vector2(6f, 0f));
            MouseDelta(_mouse, new Vector2(6f, 0f));
            Assert.AreEqual(DeviceKind.KeyboardMouse, tracker.Current);
            Assert.IsNull(tracker.CurrentGamepad);
        }

        [Test]
        public void Key_SwitchesInstantly() {
            Gamepad _pad = InputSystem.AddDevice<Gamepad>();
            Keyboard _keyboard = InputSystem.AddDevice<Keyboard>();
            Press(_pad.buttonSouth);
            Press(_keyboard.spaceKey);
            Assert.AreEqual(DeviceKind.KeyboardMouse, tracker.Current);
        }

        [Test]
        public void SameKind_NoEvent() {
            Gamepad _pad = InputSystem.AddDevice<Gamepad>();
            Press(_pad.buttonSouth);
            Release(_pad.buttonSouth);
            Press(_pad.buttonEast);
            Assert.AreEqual(1, changes);
        }

        [Test]
        public void ActiveGamepadRemoved_FiresDisconnected() {
            Gamepad _used = InputSystem.AddDevice<Gamepad>();
            Gamepad _other = InputSystem.AddDevice<Gamepad>();
            Press(_used.buttonSouth);

            InputSystem.RemoveDevice(_other);
            Assert.AreEqual(0, disconnects);

            InputSystem.RemoveDevice(_used);
            Assert.AreEqual(1, disconnects);
            Assert.AreSame(_used, lastDisconnected);
            Assert.IsNull(tracker.CurrentGamepad);
        }

        [Test]
        public void NoAllocations_OnRepeatedInput() {
            Gamepad _pad = InputSystem.AddDevice<Gamepad>();
            Press(_pad.buttonSouth);
            Release(_pad.buttonSouth);
            Press(_pad.buttonSouth);

            Assert.That(() => {
                for (int i = 0; i < 10; i++) {
                    Release(_pad.buttonSouth);
                    Press(_pad.buttonSouth);
                }
            }, Is.Not.AllocatingGCMemory());
        }

        [Test]
        public void HeldStick_UnchangedInLaterEvents_DoesNotReSwitch() {
            Gamepad _pad = InputSystem.AddDevice<Gamepad>();
            Mouse _mouse = InputSystem.AddDevice<Mouse>();
            Move(_pad.leftStick, new Vector2(0.5f, 0f));
            MouseDelta(_mouse, new Vector2(12f, 0f));
            Assert.AreEqual(DeviceKind.KeyboardMouse, tracker.Current);
            int _before = changes;

            InputSystem.QueueStateEvent(_pad, new GamepadState { leftStick = new Vector2(0.5f, 0f), rightStick = new Vector2(0.1f, 0f) });
            InputSystem.Update();

            Assert.AreEqual(DeviceKind.KeyboardMouse, tracker.Current);
            Assert.AreEqual(_before, changes);
        }

        [Test]
        public void ActiveGamepadDisconnected_KeepsKind_UntilNextKey() {
            Gamepad _pad = InputSystem.AddDevice<Gamepad>();
            Keyboard _keyboard = InputSystem.AddDevice<Keyboard>();
            Press(_pad.buttonSouth);
            InputSystem.RemoveDevice(_pad);

            Assert.AreEqual(DeviceKind.Generic, tracker.Current);
            Assert.IsNull(tracker.CurrentGamepad);
            Press(_keyboard.spaceKey);
            Assert.AreEqual(DeviceKind.KeyboardMouse, tracker.Current);
        }

        [Test]
        public void MouseAccumulator_ResetsAfterPause() {
            Gamepad _pad = InputSystem.AddDevice<Gamepad>();
            Mouse _mouse = InputSystem.AddDevice<Mouse>();
            Press(_pad.buttonSouth);
            currentTime = 10;
            MouseDelta(_mouse, new Vector2(6f, 0f));
            currentTime = 11;
            MouseDelta(_mouse, new Vector2(6f, 0f));
            Assert.AreEqual(DeviceKind.Generic, tracker.Current);
        }

        [Test]
        public void Dispose_StopsTracking() {
            tracker.Dispose();
            Gamepad _pad = InputSystem.AddDevice<Gamepad>();
            Press(_pad.buttonSouth);
            Assert.AreEqual(0, changes);
        }
        #endregion

        // ==================== HELPERS ====================
        #region Helpers
        // Queues a plain delta so the fixture does not add its own compensating events
        private static void MouseDelta(Mouse _mouse, Vector2 _delta) {
            InputSystem.QueueStateEvent(_mouse, new MouseState { delta = _delta });
            InputSystem.Update();
        }
        #endregion
    }
}
