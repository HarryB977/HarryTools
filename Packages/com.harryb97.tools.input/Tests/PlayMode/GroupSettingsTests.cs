using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using Object = UnityEngine.Object;

namespace HarryTools.InputTool.Tests {
    public class GroupSettingsTests : InputTestFixture {
        // ==================== VARIABLES ===================
        #region Private Variables
        private InputActionAsset asset;
        private GameInputSettings settings;
        private InputAction action;
        #endregion

        // ==================== SETUP ====================
        #region Setup
        public override void Setup() {
            base.Setup();
            asset = ScriptableObject.CreateInstance<InputActionAsset>();
            asset.name = "GroupActions";
            action = asset.AddActionMap("Gameplay").AddAction("Fire");
            action.AddBinding("<Gamepad>/buttonSouth", groups: "Pad");
            action.AddBinding("", groups: "Pad");
            settings = ScriptableObject.CreateInstance<GameInputSettings>();
            settings.Configure(asset, "Gameplay").ConfigureGroups("KBM", "Pad");
            GameInputSettings.Use(settings);
            GameInput.SetSaveStore(new FakeSaveStore());
        }

        public override void TearDown() {
            GameInputSettings.Use(null);
            GameInput.SetSaveStore(null);
            Object.DestroyImmediate(settings);
            Object.DestroyImmediate(asset);
            base.TearDown();
        }
        #endregion

        // ==================== TESTS ====================
        #region Tests
        [Test]
        public void Initialize_UsesSettingsGroupNames() {
            GameInput.Initialize();
            Assert.IsTrue(BindingSlots.HasSlot(action, BindingSlot.GamepadSecondary));
            Assert.AreEqual(1, BindingSlots.Find(action, BindingSlot.GamepadSecondary));

            GameInput.ResetState();
            InputAction _other = asset.FindActionMap("Gameplay").AddAction("Other");
            _other.AddBinding("", groups: "Gamepad");
            Assert.IsTrue(BindingSlots.HasSlot(_other, BindingSlot.GamepadPrimary));
        }
        #endregion
    }
}
