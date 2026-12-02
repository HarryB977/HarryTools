using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HarryTools.InputTool.Tests {
    public class InputServiceTests : InputTestFixture {
        // ==================== VARIABLES ===================
        #region Private Variables
        private InputActionAsset asset;
        private GameInputSettings settings;
        #endregion

        // ==================== SETUP ====================
        #region Setup
        public override void Setup() {
            base.Setup();
            asset = ScriptableObject.CreateInstance<InputActionAsset>();
            asset.name = "ServiceActions";
            asset.AddActionMap("Gameplay").AddAction("Fire", InputActionType.Button, "<Keyboard>/space");
            settings = ScriptableObject.CreateInstance<GameInputSettings>();
            settings.Configure(asset, "Gameplay");
            GameInputSettings.Use(settings);
            GameInput.SetSaveStore(new MemoryStore());
        }

        public override void TearDown() {
            GameInputSettings.Use(null);
            GameInput.SetSaveStore(null);
            Object.DestroyImmediate(settings);
            Object.DestroyImmediate(asset);
            base.TearDown();
        }

        private sealed class MemoryStore : IInputSaveStore {
            public void Save(InputSaveData _data) { }
            public void Load(System.Action<InputSaveData> _onLoaded) { _onLoaded?.Invoke(null); }
        }
        #endregion

        // ==================== TESTS ====================
        #region Tests
        [Test]
        public void InputService_DelegatesToGameInput() {
            IInputService _service = new InputService();
            Assert.AreSame(GameInput.Maps, _service.Maps);
            Assert.AreSame(GameInput.Device, _service.Device);
            Assert.AreSame(GameInput.Bindings, _service.Bindings);
            Assert.AreSame(GameInput.Controls, _service.Controls);
            Assert.AreSame(GameInput.Icons, _service.Icons);
            Assert.AreSame(GameInput.Cursor, _service.Cursor);
            Assert.AreSame(GameInput.Find("Gameplay/Fire"), _service.Find("Gameplay/Fire"));
            Assert.IsNotNull(_service.Find("Gameplay/Fire"));
        }
        #endregion
    }
}
