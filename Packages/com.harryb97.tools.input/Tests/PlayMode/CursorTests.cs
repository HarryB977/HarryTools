using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using Object = UnityEngine.Object;

namespace HarryTools.InputTool.Tests {
    /// <summary> Reads back the values the controller last applied: the Editor does not keep Cursor.lockState while the Game view has no focus </summary>
    public class CursorTests : InputTestFixture {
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
            asset.name = "CursorActions";
            asset.AddActionMap("Gameplay").AddAction("Jump", InputActionType.Button, "<Keyboard>/space");
            asset.AddActionMap("UI").AddAction("Submit", InputActionType.Button, "<Keyboard>/enter");
            asset.AddActionMap("Menu").AddAction("Back", InputActionType.Button, "<Keyboard>/escape");

            settings = ScriptableObject.CreateInstance<GameInputSettings>();
            settings.Configure(asset, "Gameplay");
            settings.ConfigureCursor(
                new MapCursorMode { map = "Gameplay", mode = MapCursorStyle.LockedHidden },
                new MapCursorMode { map = "UI", mode = MapCursorStyle.Free });
            GameInputSettings.Use(settings);
            GameInput.SetSaveStore(new FakeSaveStore());
            GameInput.Initialize();
        }

        public override void TearDown() {
            GameInputSettings.Use(null);
            GameInput.SetSaveStore(null);
            Object.DestroyImmediate(settings);
            Object.DestroyImmediate(asset);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            base.TearDown();
        }

        private static void AssertApplied(CursorLockMode _lock, bool _visible) {
            Assert.AreEqual(_lock, GameInput.Cursor.LastLockState);
            Assert.AreEqual(_visible, GameInput.Cursor.LastVisible);
        }
        #endregion

        // ==================== TESTS ====================
        #region Tests
        [Test]
        public void Cursor_FollowsMapMode() {
            Assert.AreEqual(MapCursorStyle.LockedHidden, GameInput.Cursor.Effective);
            AssertApplied(CursorLockMode.Locked, false);

            GameInput.Maps.SwitchTo("UI");
            Assert.AreEqual(MapCursorStyle.Free, GameInput.Cursor.Effective);
            AssertApplied(CursorLockMode.None, true);

            GameInput.Maps.SwitchTo("Gameplay");
            Assert.AreEqual(MapCursorStyle.LockedHidden, GameInput.Cursor.Effective);
            AssertApplied(CursorLockMode.Locked, false);
        }

        [Test]
        public void Cursor_MapWithoutMode_IsFree() {
            GameInput.Maps.SwitchTo("Menu");
            Assert.AreEqual(MapCursorStyle.Free, GameInput.Cursor.Effective);
            AssertApplied(CursorLockMode.None, true);
        }

        [Test]
        public void Cursor_GamepadHides_KeepsLock() {
            Gamepad _pad = InputSystem.AddDevice<Gamepad>();
            Mouse _mouse = InputSystem.AddDevice<Mouse>();
            GameInput.Maps.SwitchTo("UI");
            AssertApplied(CursorLockMode.None, true);

            Press(_pad.buttonSouth);
            AssertApplied(CursorLockMode.None, false);

            GameInput.Maps.SwitchTo("Gameplay");
            AssertApplied(CursorLockMode.Locked, false);

            GameInput.Cursor.Request(MapCursorStyle.Confined);
            AssertApplied(CursorLockMode.Confined, false);

            Move(_mouse.delta, new Vector2(20f, 0f));
            Assert.IsFalse(GameInput.Device.IsGamepad);
            AssertApplied(CursorLockMode.Confined, true);
        }

        [Test]
        public void Cursor_Request_OverridesAndRelease() {
            CursorRequest _request = GameInput.Cursor.Request(MapCursorStyle.Free);
            Assert.IsTrue(_request.IsActive);
            Assert.AreEqual(MapCursorStyle.Free, GameInput.Cursor.Effective);
            AssertApplied(CursorLockMode.None, true);

            // The map no longer decides while a request is alive
            GameInput.Maps.SwitchTo("UI");
            GameInput.Maps.SwitchTo("Gameplay");
            Assert.AreEqual(MapCursorStyle.Free, GameInput.Cursor.Effective);

            _request.Release();
            Assert.IsFalse(_request.IsActive);
            Assert.AreEqual(MapCursorStyle.LockedHidden, GameInput.Cursor.Effective);
            AssertApplied(CursorLockMode.Locked, false);

            Assert.DoesNotThrow(() => _request.Dispose());
            Assert.AreEqual(MapCursorStyle.LockedHidden, GameInput.Cursor.Effective);
        }

        [Test]
        public void Cursor_TwoRequests_LastWins_ReleaseOrderIndependent() {
            CursorRequest _first = GameInput.Cursor.Request(MapCursorStyle.Free);
            CursorRequest _second = GameInput.Cursor.Request(MapCursorStyle.Confined);
            Assert.AreEqual(MapCursorStyle.Confined, GameInput.Cursor.Effective);
            AssertApplied(CursorLockMode.Confined, true);

            // Releasing the older one keeps the newer one in charge
            _first.Release();
            Assert.AreEqual(MapCursorStyle.Confined, GameInput.Cursor.Effective);

            _first = GameInput.Cursor.Request(MapCursorStyle.Free);
            Assert.AreEqual(MapCursorStyle.Free, GameInput.Cursor.Effective);

            _first.Release();
            Assert.AreEqual(MapCursorStyle.Confined, GameInput.Cursor.Effective);
            AssertApplied(CursorLockMode.Confined, true);

            _second.Dispose();
            Assert.AreEqual(MapCursorStyle.LockedHidden, GameInput.Cursor.Effective);
            AssertApplied(CursorLockMode.Locked, false);
        }

        [Test]
        public void Cursor_Apply_ReappliesEffectiveMode() {
            GameInput.Maps.SwitchTo("UI");
            CursorRequest _request = GameInput.Cursor.Request(MapCursorStyle.LockedHidden);
            GameInput.Cursor.Apply();
            AssertApplied(CursorLockMode.Locked, false);
            _request.Release();
            GameInput.Cursor.Apply();
            AssertApplied(CursorLockMode.None, true);
        }

        [Test]
        public void Cursor_RequestFromBeforeReset_ReleaseIsHarmless() {
            CursorRequest _old = GameInput.Cursor.Request(MapCursorStyle.Free);
            GameInputSettings.Use(settings);
            GameInput.Initialize();
            Assert.AreEqual(MapCursorStyle.LockedHidden, GameInput.Cursor.Effective);
            Assert.IsFalse(_old.IsActive);

            _old.Release();
            Assert.AreEqual(MapCursorStyle.LockedHidden, GameInput.Cursor.Effective);
            AssertApplied(CursorLockMode.Locked, false);
        }
        #endregion
    }
}
