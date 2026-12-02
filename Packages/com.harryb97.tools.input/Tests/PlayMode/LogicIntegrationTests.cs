#if HARRYTOOLS_INPUT_LOGIC
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XInput;

using HarryTools.Conditions;

namespace HarryTools.InputTool.Tests {
    public class LogicIntegrationTests : InputTestFixture {
        // ==================== VARIABLES ===================
        #region Private Variables
        private RumbleGamepad pad;
        private InputActionAsset asset;
        private GameInputSettings settings;
        private LogicContext context;
        #endregion

        // ==================== SETUP ====================
        #region Setup
        public override void Setup() {
            base.Setup();
            InputSystem.settings.backgroundBehavior = UnityEngine.InputSystem.InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = UnityEngine.InputSystem.InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.RegisterLayout<RumbleGamepad>();
            pad = InputSystem.AddDevice<RumbleGamepad>();

            asset = ScriptableObject.CreateInstance<InputActionAsset>();
            asset.name = "LogicActions";
            asset.AddActionMap("Gameplay").AddAction("Fire", InputActionType.Button, "<Gamepad>/buttonSouth");
            asset.AddActionMap("UI").AddAction("Click", InputActionType.Button, "<Mouse>/leftButton");
            settings = ScriptableObject.CreateInstance<GameInputSettings>();
            settings.Configure(asset, "Gameplay");
            GameInputSettings.Use(settings);
            GameInput.SetSaveStore(new FakeSaveStore());
            GameInput.Initialize();
            context = new LogicContext(null);
        }

        public override void TearDown() {
            GameInputSettings.Use(null);
            GameInput.SetSaveStore(null);
            Object.DestroyImmediate(settings);
            Object.DestroyImmediate(asset);
            base.TearDown();
        }

        private void ActivatePad() {
            Press(pad.buttonSouth);
            Release(pad.buttonSouth);
        }
        #endregion

        // ==================== TESTS ====================
        #region Tests
        [Test]
        public void DeviceCondition_Matches() {
            DeviceKindCondition _xbox = new DeviceKindCondition(DeviceKind.Xbox, false);
            DeviceKindCondition _keyboard = new DeviceKindCondition(DeviceKind.KeyboardMouse, false);
            Assert.IsTrue(_keyboard.Check(context));
            Assert.IsFalse(_xbox.Check(context));

            InputSystem.AddDevice<XInputControllerWindows>();
            XInputControllerWindows _xpad = (XInputControllerWindows)InputSystem.devices[InputSystem.devices.Count - 1];
            Press(_xpad.buttonSouth);

            Assert.IsTrue(_xbox.Check(context));
            Assert.IsFalse(_keyboard.Check(context));
        }

        [Test]
        public void DeviceCondition_AnyGamepad() {
            DeviceKindCondition _any = new DeviceKindCondition(DeviceKind.Xbox, true);
            Assert.IsFalse(_any.Check(context));

            ActivatePad();

            Assert.AreEqual(DeviceKind.Generic, GameInput.Device.Current);
            Assert.IsTrue(_any.Check(context));
        }

        [Test]
        public void DeviceCondition_Invert() {
            DeviceKindCondition _notKeyboard = JsonUtility.FromJson<DeviceKindCondition>("{\"kind\":0,\"invert\":true}");
            Assert.IsFalse(_notKeyboard.Check(context));

            ActivatePad();

            Assert.IsTrue(_notKeyboard.Check(context));
        }

        [Test]
        public void SwitchMapAction_Switches() {
            new SwitchMapAction("UI").Run(context, default);
            Assert.AreEqual("UI", GameInput.Maps.Current.name);
        }

        [Test]
        public void PushPop_Actions() {
            new PushMapAction("UI").Run(context, default);
            Assert.AreEqual("UI", GameInput.Maps.Current.name);
            Assert.AreEqual(1, GameInput.Maps.Depth);

            new PopMapAction().Run(context, default);
            Assert.AreEqual("Gameplay", GameInput.Maps.Current.name);
            Assert.AreEqual(0, GameInput.Maps.Depth);
        }

        [Test]
        public void RumbleAction_CallsRumble() {
            ActivatePad();
            new RumbleAction(0.6f, 5f).Run(context, default);
            Assert.AreEqual(0.6f, pad.Low, 0.001f);
            GameInput.Controls.StopRumble();
        }
        #endregion
    }
}
#endif
