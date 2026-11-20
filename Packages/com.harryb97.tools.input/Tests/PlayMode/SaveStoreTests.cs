using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using Object = UnityEngine.Object;

namespace HarryTools.InputTool.Tests {
    public class SaveStoreTests : InputTestFixture {
        // ==================== VARIABLES ===================
        #region Private Variables
        private Keyboard keyboard;
        private InputActionAsset asset;
        private InputSettings settings;
        private InputAction jump;
        private FakeSaveStore store;
        #endregion

        // ==================== SETUP ====================
        #region Setup
        public override void Setup() {
            base.Setup();
            keyboard = InputSystem.AddDevice<Keyboard>();
            asset = ScriptableObject.CreateInstance<InputActionAsset>();
            asset.name = "SaveStoreActions";
            InputActionMap _map = asset.AddActionMap("Gameplay");
            jump = _map.AddAction("Jump", InputActionType.Button);
            jump.AddBinding("<Keyboard>/space");
            settings = ScriptableObject.CreateInstance<InputSettings>();
            settings.Configure(asset, "Gameplay");
            InputSettings.Use(settings);
            store = new FakeSaveStore();
            GameInput.SetSaveStore(store);
        }

        public override void TearDown() {
            InputSettings.Use(null);
            GameInput.SetSaveStore(null);
            Object.DestroyImmediate(settings);
            Object.DestroyImmediate(asset);
            base.TearDown();
        }
        #endregion

        // ==================== TESTS ====================
        #region Tests
        [Test]
        public void Rebind_Completed_SavesToStore() {
            GameInput.Initialize();
            Assert.AreEqual(0, store.SaveCount);

            GameInput.Bindings.Rebind(jump, BindingSlot.Primary);
            Press(keyboard.jKey);
            currentTime += 0.2;
            InputSystem.Update();

            Assert.AreEqual(1, store.SaveCount);
            Assert.AreEqual(1, store.Stored.bindings.Count);
            Assert.AreEqual("<Keyboard>/j", store.Stored.bindings[0].path);
        }

        [Test]
        public void Controls_Set_SavesToStore() {
            GameInput.Initialize();
            ControlSettingsData _data = ControlSettingsData.Default;
            _data.mouseSensitivity = 3f;
            GameInput.Controls.Set(_data);

            Assert.AreEqual(1, store.SaveCount);
            Assert.IsTrue(store.Stored.hasControls);
            Assert.AreEqual(3f, store.Stored.controls.mouseSensitivity);
        }

        [Test]
        public void Init_LoadsFromStore_FiresChanged() {
            InputSaveData _saved = new InputSaveData();
            _saved.bindings.Add(new SavedBinding { actionId = jump.id.ToString(), bindingId = jump.bindings[0].id.ToString(), path = "<Keyboard>/k" });
            ControlSettingsData _controls = ControlSettingsData.Default;
            _controls.stickSensitivity = 0.25f;
            _saved.controls = _controls;
            _saved.hasControls = true;
            store.Stored = _saved;
            store.DeferLoad = true;

            int _changed = 0;
            GameInput.Bindings.Changed += () => _changed++;
            store.Deliver();

            Assert.AreEqual(1, _changed);
            Assert.AreEqual("<Keyboard>/k", jump.bindings[0].effectivePath);
            Assert.AreEqual(0.25f, GameInput.Controls.Current.stickSensitivity);
            Assert.AreEqual(0, store.SaveCount, "Loading must not write back");
        }

        [Test]
        public void Load_AfterChangeBeforeDelivery_KeepsTheChange() {
            InputSaveData _saved = new InputSaveData();
            _saved.bindings.Add(new SavedBinding { actionId = jump.id.ToString(), bindingId = jump.bindings[0].id.ToString(), path = "<Keyboard>/k" });
            ControlSettingsData _old = ControlSettingsData.Default;
            _old.mouseSensitivity = 9f;
            _saved.controls = _old;
            _saved.hasControls = true;
            store.Stored = _saved;
            store.DeferLoad = true;
            GameInput.Initialize();

            ControlSettingsData _new = ControlSettingsData.Default;
            _new.mouseSensitivity = 3f;
            GameInput.Controls.Set(_new);
            InputSaveData _written = store.Stored;
            store.Deliver();

            Assert.AreEqual(3f, GameInput.Controls.Current.mouseSensitivity);
            Assert.AreEqual("<Keyboard>/space", jump.bindings[0].effectivePath);
            Assert.AreSame(_written, store.Stored);
            Assert.AreEqual(1, store.SaveCount);
        }

        [Test]
        public void SetSaveStore_AfterInit_LoadsFromNewStore() {
            GameInput.Initialize();
            FakeSaveStore _other = new FakeSaveStore();
            InputSaveData _saved = new InputSaveData();
            _saved.bindings.Add(new SavedBinding { actionId = jump.id.ToString(), bindingId = jump.bindings[0].id.ToString(), path = "<Keyboard>/l" });
            _other.Stored = _saved;

            GameInput.SetSaveStore(_other);

            Assert.AreEqual("<Keyboard>/l", jump.bindings[0].effectivePath);
        }
        #endregion
    }
}
