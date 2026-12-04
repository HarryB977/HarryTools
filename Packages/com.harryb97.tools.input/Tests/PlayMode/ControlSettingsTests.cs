using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using Object = UnityEngine.Object;

namespace HarryTools.InputTool.Tests {
    public class ControlSettingsTests : InputTestFixture {
        // ==================== VARIABLES ===================
        #region Private Variables
        private Mouse mouse;
        private Gamepad gamepad;
        private InputActionAsset asset;
        private GameInputSettings settings;
        private InputActionReference lookReference;
        private InputAction look;
        private InputActionReference keysReference;
        private InputAction keys;
        private Keyboard keyboard;
        #endregion

        // ==================== SETUP ====================
        #region Setup
        public override void Setup() {
            base.Setup();
            mouse = InputSystem.AddDevice<Mouse>();
            gamepad = InputSystem.AddDevice<Gamepad>();
            keyboard = InputSystem.AddDevice<Keyboard>();

            asset = ScriptableObject.CreateInstance<InputActionAsset>();
            asset.name = "ControlActions";
            InputActionMap _map = asset.AddActionMap("Gameplay");
            look = _map.AddAction("Look", InputActionType.Value, expectedControlLayout: "Vector2");
            look.AddBinding("<Mouse>/delta");
            look.AddBinding("<Gamepad>/rightStick");
            lookReference = InputActionReference.Create(look);
            keys = _map.AddAction("LookKeys", InputActionType.Value, expectedControlLayout: "Vector2");
            keys.AddCompositeBinding("2DVector")
                .With("up", "<Keyboard>/upArrow")
                .With("down", "<Keyboard>/downArrow")
                .With("left", "<Keyboard>/leftArrow")
                .With("right", "<Keyboard>/rightArrow");
            keysReference = InputActionReference.Create(keys);

            settings = ScriptableObject.CreateInstance<GameInputSettings>();
            settings.Configure(asset, "Gameplay");
            settings.ConfigureLook(lookReference, keysReference);
            GameInputSettings.Use(settings);
            GameInput.SetSaveStore(new FakeSaveStore());
            GameInput.Initialize();
        }

        public override void TearDown() {
            GameInputSettings.Use(null);
            GameInput.SetSaveStore(null);
            Object.DestroyImmediate(lookReference);
            Object.DestroyImmediate(keysReference);
            Object.DestroyImmediate(settings);
            Object.DestroyImmediate(asset);
            base.TearDown();
        }

        /// <summary> The unprocessed mouse delta. The test mouse accumulates a moved delta, so the expectations are relative to it </summary>
        private Vector2 Raw() {
            Vector2 _raw = mouse.delta.ReadValue();
            Assert.AreNotEqual(Vector2.zero, _raw);
            return _raw;
        }

        private static void Apply(float _mouse = 1f, float _stick = 1f, bool _invertMouse = false, bool _invertPad = false, bool _invertMouseX = false, bool _invertPadX = false) {
            ControlSettingsData _data = ControlSettingsData.Default;
            _data.mouseSensitivity = _mouse;
            _data.stickSensitivity = _stick;
            _data.invertMouseX = _invertMouseX;
            _data.invertGamepadX = _invertPadX;
            _data.invertMouseY = _invertMouse;
            _data.invertGamepadY = _invertPad;
            GameInput.Controls.Set(_data);
        }
        #endregion

        // ==================== TESTS ====================
        #region Tests
        [Test]
        public void Look_MouseSensitivity() {
            Apply(_mouse: 2f);
            Move(mouse.delta, new Vector2(3f, 4f));
            Assert.AreEqual(Raw() * 2f, look.ReadValue<Vector2>());
        }

        [Test]
        public void Look_InvertMouseY() {
            Apply(_invertMouse: true);
            Move(mouse.delta, new Vector2(3f, 4f));
            Assert.AreEqual(new Vector2(Raw().x, -Raw().y), look.ReadValue<Vector2>());
        }

        [Test]
        public void Processor_InvertMouseX() {
            Apply(_invertMouseX: true);
            Move(mouse.delta, new Vector2(2f, 3f));
            Assert.AreEqual(new Vector2(-Raw().x, Raw().y), look.ReadValue<Vector2>());
        }

        [Test]
        public void Processor_InvertGamepadX() {
            // The stick control applies its own deadzone, so the expectation is the value read without inversion
            Apply();
            Set(gamepad.rightStick, new Vector2(0.5f, 0.2f));
            Vector2 _plain = look.ReadValue<Vector2>();
            Apply(_invertPadX: true);
            Vector2 _value = look.ReadValue<Vector2>();
            Assert.AreEqual(-_plain.x, _value.x, 0.001f);
            Assert.AreEqual(_plain.y, _value.y, 0.001f);
            Assert.Greater(_plain.x, 0.4f);
        }

        [Test]
        public void Processor_InvertX_DoesNotCrossDevices() {
            Apply();
            Set(gamepad.rightStick, new Vector2(0.5f, 0.2f));
            Vector2 _plain = look.ReadValue<Vector2>();
            Apply(_invertMouseX: true);
            Assert.AreEqual(_plain, look.ReadValue<Vector2>());
        }

        [Test]
        public void ApplyDefaultsLoaded_OnlyInvertXDiffers_RaisesChanged() {
            Apply(_invertMouseX: true);
            int _changed = 0;
            GameInput.Controls.Changed += () => _changed++;
            GameInput.Controls.ApplyDefaultsLoaded();
            Assert.AreEqual(1, _changed);
            Assert.IsFalse(GameInput.Controls.Current.invertMouseX);
        }

        [Test]
        public void Look_GamepadUsesStickSettings() {
            Apply(_mouse: 5f, _stick: 0.5f, _invertPad: true);
            Set(gamepad.rightStick, new Vector2(0f, 1f));
            Vector2 _value = look.ReadValue<Vector2>();
            Assert.AreEqual(0f, _value.x, 0.001f);
            Assert.AreEqual(-0.5f, _value.y, 0.001f);
        }

        [Test]
        public void Look_ProcessorsKeptAfterRebind() {
            // Real rebind of the gamepad slot through the package, then the stick processor must still apply to the new control
            Apply(_stick: 0.5f, _invertPad: true);
            GameInput.Bindings.Rebind(look, BindingSlot.GamepadPrimary);
            Set(gamepad.leftStick, new Vector2(0f, 1f));
            currentTime += 0.2;
            InputSystem.Update();
            Assert.AreEqual("<Gamepad>/leftStick", look.bindings[1].overridePath);
            Assert.IsTrue(look.bindings[1].effectiveProcessors.Contains(LookSettingsProcessor.ProcessorName));

            Set(gamepad.leftStick, new Vector2(0f, 1f));
            Vector2 _value = look.ReadValue<Vector2>();
            Assert.AreEqual(-0.5f, _value.y, 0.001f);
        }

        [Test]
        public void Look_ProcessorsReappliedAfterUsePlayerInput() {
            GameObject _go = new GameObject("Player");
            try {
                PlayerInput _player = _go.AddComponent<PlayerInput>();
                _player.actions = Object.Instantiate(asset);
                GameInput.UsePlayerInput(_player);

                Apply(_mouse: 2f);
                InputAction _copyLook = GameInput.Actions.FindAction("Gameplay/Look");
                Assert.AreNotSame(look, _copyLook);
                Move(mouse.delta, new Vector2(3f, 4f));
                Assert.AreEqual(Raw() * 2f, _copyLook.ReadValue<Vector2>());
            } finally {
                Object.DestroyImmediate(_go);
            }
        }

        [Test]
        public void Look_CompositeBinding_GetsProcessor() {
            Apply(_stick: 2f);
            Assert.IsTrue(keys.bindings[0].isComposite);
            Assert.IsTrue(keys.bindings[0].effectiveProcessors.Contains(LookSettingsProcessor.ProcessorName));
            Assert.IsFalse(keys.bindings[1].effectiveProcessors != null && keys.bindings[1].effectiveProcessors.Contains(LookSettingsProcessor.ProcessorName));
            Press(keyboard.upArrowKey);
            Assert.AreEqual(2f, keys.ReadValue<Vector2>().y, 0.001f);
        }

        [Test]
        public void Controls_Set_RaisesChanged() {
            int _changed = 0;
            GameInput.Controls.Changed += () => _changed++;
            Apply(_mouse: 2f);
            Assert.AreEqual(1, _changed);
            Assert.AreEqual(2f, GameInput.Controls.Current.mouseSensitivity);
        }

        [Test]
        public void Controls_Reset_ToDefaults() {
            Apply(_mouse: 3f, _stick: 2f, _invertMouse: true, _invertPad: true);
            GameInput.Controls.ResetToDefaults();
            ControlSettingsData _d = GameInput.Controls.Current;
            Assert.AreEqual(ControlSettingsData.Default.mouseSensitivity, _d.mouseSensitivity);
            Assert.AreEqual(ControlSettingsData.Default.stickSensitivity, _d.stickSensitivity);
            Assert.IsFalse(_d.invertMouseY);
            Assert.IsFalse(_d.invertGamepadY);
            Move(mouse.delta, new Vector2(3f, 4f));
            Assert.AreEqual(Raw(), look.ReadValue<Vector2>());
        }

        [Test]
        public void Controls_StartFromSettingsDefaults() {
            ControlSettingsData _custom = ControlSettingsData.Default;
            _custom.mouseSensitivity = 4f;
            GameInputSettings.Use(null);
            settings.ConfigureControls(_custom);
            GameInputSettings.Use(settings);
            GameInput.Initialize();
            Assert.AreEqual(4f, GameInput.Controls.Current.mouseSensitivity);
        }
        #endregion
    }
}
