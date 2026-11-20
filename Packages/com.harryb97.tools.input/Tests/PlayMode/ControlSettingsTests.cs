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
        private InputSettings settings;
        private InputActionReference lookReference;
        private InputAction look;
        #endregion

        // ==================== SETUP ====================
        #region Setup
        public override void Setup() {
            base.Setup();
            mouse = InputSystem.AddDevice<Mouse>();
            gamepad = InputSystem.AddDevice<Gamepad>();

            asset = ScriptableObject.CreateInstance<InputActionAsset>();
            asset.name = "ControlActions";
            InputActionMap _map = asset.AddActionMap("Gameplay");
            look = _map.AddAction("Look", InputActionType.Value, expectedControlLayout: "Vector2");
            look.AddBinding("<Mouse>/delta");
            look.AddBinding("<Gamepad>/rightStick");
            lookReference = InputActionReference.Create(look);

            settings = ScriptableObject.CreateInstance<InputSettings>();
            settings.Configure(asset, "Gameplay");
            settings.ConfigureLook(lookReference);
            InputSettings.Use(settings);
            GameInput.SetSaveStore(new FakeSaveStore());
            GameInput.Initialize();
        }

        public override void TearDown() {
            InputSettings.Use(null);
            GameInput.SetSaveStore(null);
            Object.DestroyImmediate(lookReference);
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

        private static void Apply(float _mouse = 1f, float _stick = 1f, bool _invertMouse = false, bool _invertPad = false) {
            ControlSettingsData _data = ControlSettingsData.Default;
            _data.mouseSensitivity = _mouse;
            _data.stickSensitivity = _stick;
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
        public void Look_GamepadUsesStickSettings() {
            Apply(_mouse: 5f, _stick: 0.5f, _invertPad: true);
            Set(gamepad.rightStick, new Vector2(0f, 1f));
            Vector2 _value = look.ReadValue<Vector2>();
            Assert.AreEqual(0f, _value.x, 0.001f);
            Assert.AreEqual(-0.5f, _value.y, 0.001f);
        }

        [Test]
        public void Look_ProcessorsKeptAfterRebind() {
            BindingOverrides.SetPath(look, 0, "<Pointer>/delta");
            Apply(_mouse: 2f);
            Move(mouse.delta, new Vector2(1f, 1f));
            Assert.AreEqual(Raw() * 2f, look.ReadValue<Vector2>());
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
            InputSettings.Use(null);
            settings.ConfigureControls(_custom);
            InputSettings.Use(settings);
            GameInput.Initialize();
            Assert.AreEqual(4f, GameInput.Controls.Current.mouseSensitivity);
        }
        #endregion
    }
}
