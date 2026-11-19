using NUnit.Framework;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;
using UnityEngine.InputSystem.XInput;

namespace HarryTools.InputTool.Tests {
    public class DeviceClassifierTests : InputTestFixture {
        // ==================== TESTS ====================
        #region Tests
        [Test]
        public void Classify_XInput_Xbox() => AssertKind<XInputControllerWindows>(DeviceKind.Xbox);

        [Test]
        public void Classify_DualShock4_PlayStation() => AssertKind<DualShock4GamepadHID>(DeviceKind.PlayStation);

        [Test]
        public void Classify_DualSense_PlayStation() => AssertKind<DualSenseGamepadHID>(DeviceKind.PlayStation);

        [Test]
        public void Classify_GenericGamepad_Generic() => AssertKind<Gamepad>(DeviceKind.Generic);

        [Test]
        public void Classify_Keyboard_KBM() => AssertKind<Keyboard>(DeviceKind.KeyboardMouse);

        [Test]
        public void Classify_Mouse_KBM() => AssertKind<Mouse>(DeviceKind.KeyboardMouse);

        [Test]
        public void Classify_Joystick_False() {
            Joystick _joystick = InputSystem.AddDevice<Joystick>();
            Assert.IsFalse(DeviceClassifier.TryClassify(_joystick, out _));
        }
        #endregion

        // ==================== HELPERS ====================
        #region Helpers
        private static void AssertKind<T>(DeviceKind _expected) where T : InputDevice {
            T _device = InputSystem.AddDevice<T>();
            Assert.IsTrue(DeviceClassifier.TryClassify(_device, out DeviceKind _kind));
            Assert.AreEqual(_expected, _kind);
        }
        #endregion
    }
}
