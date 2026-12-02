using System.Collections;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.TestTools;

namespace HarryTools.InputTool.Tests {
    public class MapSwitcherTests {
        // ==================== VARIABLES ===================
        #region Private Variables
        private InputActionAsset asset;
        private GameInputSettings settings;
        private GameObject extra;
        #endregion

        // ==================== SETUP ====================
        #region Setup
        [SetUp]
        public void SetUp() {
            asset = ScriptableObject.CreateInstance<InputActionAsset>();
            asset.name = "TestActions";
            AddMap(asset, "Gameplay", "Move", "Jump");
            AddMap(asset, "UI", "Point", "Click");
            AddMap(asset, "UI2", "Other");
            AddMap(asset, "Global", "Pause");

            settings = ScriptableObject.CreateInstance<GameInputSettings>();
            settings.Configure(asset, "Gameplay", "Global");
            GameInputSettings.Use(settings);
            GameInput.SetSaveStore(new FakeSaveStore());
        }

        [TearDown]
        public void TearDown() {
            GameInputSettings.Use(null);
            GameInput.SetSaveStore(null);
            if (extra != null) Object.DestroyImmediate(extra);
            Object.DestroyImmediate(settings);
            Object.DestroyImmediate(asset);
        }

        private static void AddMap(InputActionAsset _asset, string _map, params string[] _actions) {
            InputActionMap _m = _asset.AddActionMap(_map);
            for (int i = 0; i < _actions.Length; i++) _m.AddAction(_actions[i], InputActionType.Button, "<Keyboard>/" + (char)('a' + i));
        }

        private bool Enabled(string _map) => GameInput.Actions.FindActionMap(_map).enabled;
        #endregion

        // ==================== TESTS ====================
        #region Tests
        [Test]
        public void Init_AppliesInitialMap() {
            GameInput.Initialize();
            Assert.IsTrue(GameInput.IsReady);
            Assert.IsTrue(Enabled("Gameplay"));
            Assert.IsTrue(Enabled("Global"));
            Assert.IsFalse(Enabled("UI"));
            Assert.AreEqual("Gameplay", GameInput.Maps.Current.name);
        }

        [Test]
        public void SwitchTo_DisablesOthers_KeepsAlwaysActive() {
            GameInput.Maps.SwitchTo("UI");
            Assert.IsTrue(Enabled("UI"));
            Assert.IsTrue(Enabled("Global"));
            Assert.IsFalse(Enabled("Gameplay"));
        }

        [Test]
        public void SwitchTo_ClearsStack() {
            GameInput.Maps.Push("UI");
            Assert.AreEqual(1, GameInput.Maps.Depth);
            GameInput.Maps.SwitchTo("Gameplay");
            Assert.AreEqual(0, GameInput.Maps.Depth);
        }

        [Test]
        public void PushPop_RestoresPrevious() {
            GameInput.Maps.Push("UI");
            GameInput.Maps.Push("UI2");
            Assert.IsTrue(Enabled("UI2"));
            Assert.IsFalse(Enabled("UI"));

            GameInput.Maps.Pop();
            Assert.IsFalse(Enabled("UI2"));
            Assert.IsTrue(Enabled("UI"));

            GameInput.Maps.Pop();
            Assert.IsTrue(Enabled("Gameplay"));
            Assert.IsFalse(Enabled("UI"));
            Assert.AreEqual(0, GameInput.Maps.Depth);
        }

        [Test]
        public void Pop_EmptyStack_WarnsNoChange() {
            GameInput.Initialize();
            LogAssert.Expect(LogType.Warning, new Regex("Pop"));
            GameInput.Maps.Pop();
            Assert.AreEqual("Gameplay", GameInput.Maps.Current.name);
            Assert.IsTrue(Enabled("Gameplay"));
        }

        [Test]
        public void Changed_FiresWithPreviousAndNew() {
            GameInput.Initialize();
            InputActionMap _previous = null, _next = null;
            int _count = 0;
            GameInput.Maps.Changed += (_a, _b) => { _previous = _a; _next = _b; _count++; };
            GameInput.Maps.SwitchTo("UI");
            Assert.AreEqual(1, _count);
            Assert.AreEqual("Gameplay", _previous.name);
            Assert.AreEqual("UI", _next.name);
        }

        [UnityTest]
        public IEnumerator UiModule_DisabledWhenUiMapOff() {
            GameInput.Initialize();
            extra = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            InputSystemUIInputModule _module = extra.GetComponent<InputSystemUIInputModule>();
            _module.actionsAsset = asset;
            _module.point = InputActionReference.Create(asset.FindAction("UI/Point"));
            yield return null;

            GameInput.Maps.SwitchTo("Gameplay");
            Assert.IsFalse(_module.enabled);
            GameInput.Maps.SwitchTo("UI");
            Assert.IsTrue(_module.enabled);
        }

        [UnityTest]
        public IEnumerator UiModule_AssetWithoutItsMap_IsLeftUntouched() {
            InputActionAsset _noUi = ScriptableObject.CreateInstance<InputActionAsset>();
            AddMap(_noUi, "Gameplay", "Move", "Jump");
            GameInputSettings _noUiSettings = ScriptableObject.CreateInstance<GameInputSettings>();
            _noUiSettings.Configure(_noUi, "Gameplay");
            GameInputSettings.Use(_noUiSettings);
            GameInput.Initialize();

            extra = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            InputSystemUIInputModule _module = extra.GetComponent<InputSystemUIInputModule>();
            _module.AssignDefaultActions();
            InputActionAsset _own = _module.actionsAsset;
            yield return null;

            GameInput.Maps.SwitchTo("Gameplay");
            Assert.AreSame(_own, _module.actionsAsset);
            Assert.IsTrue(_module.enabled);
            Assert.IsNotNull(_module.point);
            Assert.IsNotNull(_module.point.action);
            Assert.IsNotNull(_module.leftClick.action);

            GameInputSettings.Use(null);
            Object.DestroyImmediate(_noUiSettings);
            Object.DestroyImmediate(_noUi);
        }

        [UnityTest]
        public IEnumerator UsePlayerInput_OperatesOnCopy() {
            GameInput.Initialize();
            extra = new GameObject("Player");
            extra.SetActive(false);
            PlayerInput _player = extra.AddComponent<PlayerInput>();
            _player.actions = Object.Instantiate(asset);
            extra.SetActive(true);
            yield return null;

            GameInput.UsePlayerInput(_player);
            Assert.AreSame(_player.actions, GameInput.Actions);
            Assert.AreNotSame(asset, GameInput.Actions);
            GameInput.Maps.SwitchTo("UI");
            Assert.IsTrue(_player.actions.FindActionMap("UI").enabled);
            Assert.IsFalse(_player.actions.FindActionMap("Gameplay").enabled);
            Assert.IsTrue(_player.actions.FindActionMap("Global").enabled);
        }

        [UnityTest]
        public IEnumerator Resolve_ReferenceById_OnCopy() {
            extra = new GameObject("Player");
            extra.SetActive(false);
            PlayerInput _player = extra.AddComponent<PlayerInput>();
            _player.actions = Object.Instantiate(asset);
            extra.SetActive(true);
            yield return null;

            GameInput.UsePlayerInput(_player);
            InputActionReference _reference = InputActionReference.Create(asset.FindAction("Gameplay/Jump"));
            InputAction _resolved = GameInput.Resolve(_reference);
            Assert.IsNotNull(_resolved);
            Assert.AreNotSame(_reference.action, _resolved);
            Assert.AreSame(_player.actions.FindAction("Gameplay/Jump"), _resolved);
            Assert.AreSame(_resolved, GameInput.Find("Gameplay/Jump"));
        }

        [Test]
        public void ResetThenInitialize_LeavesOneLiveSwitcher() {
            GameInput.Initialize();
            int _baseline = MapSwitcher.LiveCount;
            GameInput.ResetState();
            Assert.AreEqual(_baseline - 1, MapSwitcher.LiveCount);
            GameInput.ResetState();
            Assert.AreEqual(_baseline - 1, MapSwitcher.LiveCount);
            GameInput.Initialize();
            Assert.AreEqual(_baseline, MapSwitcher.LiveCount);
        }

        [UnityTest]
        public IEnumerator UsePlayerInput_RebasesCurrentAndRaisesChangedOnce() {
            GameInput.Initialize();
            GameInput.Maps.Push("UI");
            extra = new GameObject("Player");
            extra.SetActive(false);
            PlayerInput _player = extra.AddComponent<PlayerInput>();
            _player.actions = Object.Instantiate(asset);
            extra.SetActive(true);
            yield return null;

            InputActionMap _before = GameInput.Maps.Current;
            InputActionMap _previous = null, _next = null;
            int _count = 0;
            GameInput.Maps.Changed += (_a, _b) => { _previous = _a; _next = _b; _count++; };

            GameInput.UsePlayerInput(_player);
            Assert.AreEqual(1, _count);
            Assert.AreSame(_before, _previous);
            Assert.AreSame(_next, GameInput.Maps.Current);
            Assert.AreSame(GameInput.Actions, GameInput.Maps.Current.asset);
            Assert.AreEqual("UI", GameInput.Maps.Current.name);
            Assert.AreEqual(1, GameInput.Maps.Depth);

            GameInput.Maps.Pop();
            Assert.AreEqual("Gameplay", GameInput.Maps.Current.name);
            Assert.AreSame(GameInput.Actions, GameInput.Maps.Current.asset);
        }

        [Test]
        public void Settings_Missing_ApiNoOps() {
            GameInputSettings.Use(null);
            LogAssert.Expect(LogType.Warning, new Regex("GameInputSettings"));
            Assert.DoesNotThrow(() => GameInput.Maps.SwitchTo("Gameplay"));
            Assert.DoesNotThrow(() => GameInput.Maps.Push("UI"));
            Assert.IsNull(GameInput.Actions);
            Assert.IsNull(GameInput.Resolve(null));
        }
        #endregion
    }
}
