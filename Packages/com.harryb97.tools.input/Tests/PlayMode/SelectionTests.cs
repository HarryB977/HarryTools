using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using UnityEngine.UI;
using Is = NUnit.Framework.Is;
using Object = UnityEngine.Object;

namespace HarryTools.InputTool.Tests {
    /// <summary> Builds an EventSystem, a screen space overlay canvas and selectables in code. Hover comes from real mouse moves read by the UI module </summary>
    public class SelectionTests : InputTestFixture {
        // ==================== VARIABLES ===================
        #region Private Variables
        private Mouse mouse;
        private Gamepad pad;
        private InputActionAsset asset;
        private InputSettings settings;
        private EventSystem eventSystem;
        private Transform canvas;
        private readonly List<GameObject> created = new List<GameObject>();
        #endregion

        // ==================== SETUP ====================
        #region Setup
        public override void Setup() {
            base.Setup();
            // The Editor window is rarely focused during a run, and the input system would drop device input otherwise
            InputSystem.settings.backgroundBehavior = UnityEngine.InputSystem.InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = UnityEngine.InputSystem.InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            mouse = InputSystem.AddDevice<Mouse>();
            pad = InputSystem.AddDevice<Gamepad>();

            asset = ScriptableObject.CreateInstance<InputActionAsset>();
            asset.name = "SelectionActions";
            asset.AddActionMap("Gameplay").AddAction("Jump", InputActionType.Button, "<Keyboard>/space");
            InputActionMap _ui = asset.AddActionMap("UI");
            _ui.AddAction("Point", InputActionType.PassThrough, "<Mouse>/position", expectedControlLayout: "Vector2");
            _ui.AddAction("Click", InputActionType.PassThrough, "<Mouse>/leftButton", expectedControlLayout: "Button");
            _ui.AddAction("Submit", InputActionType.Button, "<Gamepad>/buttonSouth");

            settings = ScriptableObject.CreateInstance<InputSettings>();
            settings.Configure(asset, "UI");
            InputSettings.Use(settings);
            GameInput.SetSaveStore(new FakeSaveStore());
            GameInput.Initialize();
        }

        public override void TearDown() {
            for (int i = created.Count - 1; i >= 0; i--) {
                if (created[i] != null) Object.DestroyImmediate(created[i]);
            }
            created.Clear();
            InputSettings.Use(null);
            GameInput.SetSaveStore(null);
            Object.DestroyImmediate(settings);
            Object.DestroyImmediate(asset);
            base.TearDown();
        }

        private void BuildEventSystem() {
            GameObject _go = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            created.Add(_go);
            eventSystem = _go.GetComponent<EventSystem>();
            InputSystemUIInputModule _module = _go.GetComponent<InputSystemUIInputModule>();
            _module.actionsAsset = asset;
            _module.point = InputActionReference.Create(asset.FindAction("UI/Point"));
            _module.leftClick = InputActionReference.Create(asset.FindAction("UI/Click"));
            _module.submit = InputActionReference.Create(asset.FindAction("UI/Submit"));

            GameObject _canvas = new GameObject("Canvas", typeof(Canvas), typeof(GraphicRaycaster));
            created.Add(_canvas);
            _canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            canvas = _canvas.transform;
        }

        /// <summary> Full screen panel with a background that receives raycasts </summary>
        private GameObject CreatePanel(string _name, bool _withComponent, bool _active = true) {
            GameObject _go = new GameObject(_name, typeof(RectTransform), typeof(Image));
            _go.SetActive(_active);
            RectTransform _rect = (RectTransform)_go.transform;
            _rect.SetParent(canvas, false);
            _rect.anchorMin = Vector2.zero;
            _rect.anchorMax = Vector2.one;
            _rect.offsetMin = Vector2.zero;
            _rect.offsetMax = Vector2.zero;
            _go.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.1f);
            if (_withComponent) _go.AddComponent<SelectionPanel>();
            return _go;
        }

        private T CreateSelectable<T>(GameObject _panel, string _name, Vector2 _offset) where T : Selectable {
            GameObject _go = new GameObject(_name, typeof(RectTransform), typeof(Image));
            RectTransform _rect = (RectTransform)_go.transform;
            _rect.SetParent(_panel.transform, false);
            _rect.anchorMin = new Vector2(0.5f, 0.5f);
            _rect.anchorMax = new Vector2(0.5f, 0.5f);
            _rect.sizeDelta = new Vector2(100f, 40f);
            _rect.anchoredPosition = _offset;
            T _selectable = _go.AddComponent<T>();
            _selectable.targetGraphic = _go.GetComponent<Image>();
            return _selectable;
        }

        private static Vector2 ScreenCenter(Component _component) {
            Canvas.ForceUpdateCanvases();
            return RectTransformUtility.WorldToScreenPoint(null, _component.transform.position);
        }

        private static IEnumerator Frames(int _count) {
            for (int i = 0; i < _count; i++) yield return null;
        }

        private GameObject Selected => eventSystem.currentSelectedGameObject;
        #endregion

        // ==================== TESTS ====================
        #region Tests
        [UnityTest]
        public IEnumerator Selection_SwitchToGamepad_SelectsLastHovered() {
            BuildEventSystem();
            GameObject _panelGo = CreatePanel("Panel", true);
            SelectionPanel _panel = _panelGo.GetComponent<SelectionPanel>();
            Button _first = CreateSelectable<Button>(_panelGo, "First", new Vector2(-150f, 0f));
            Slider _slider = CreateSelectable<Slider>(_panelGo, "Slider", new Vector2(150f, 0f));
            _panel.Initial = _first;
            yield return Frames(2);

            Move(mouse.position, ScreenCenter(_slider));
            yield return Frames(2);
            Assert.AreSame(_slider, _panel.LastInteracted, "Hover was not recorded");

            // Click on the panel background, away from every selectable
            Move(mouse.position, ScreenCenter(_slider) + new Vector2(0f, 120f));
            yield return Frames(2);
            Press(mouse.leftButton);
            yield return null;
            Release(mouse.leftButton);
            yield return Frames(2);
            Assert.IsNull(Selected);
            Assert.AreSame(_slider, _panel.LastInteracted);

            Press(pad.buttonSouth);
            yield return Frames(2);
            Assert.AreSame(_slider.gameObject, Selected);
        }

        [UnityTest]
        public IEnumerator Selection_NoHistory_UsesInitial() {
            BuildEventSystem();
            GameObject _panelGo = CreatePanel("Panel", true);
            SelectionPanel _panel = _panelGo.GetComponent<SelectionPanel>();
            CreateSelectable<Button>(_panelGo, "First", new Vector2(-150f, 0f));
            Button _second = CreateSelectable<Button>(_panelGo, "Second", new Vector2(150f, 0f));
            _panel.Initial = _second;
            yield return Frames(2);
            Assert.IsNull(Selected);

            Press(pad.buttonSouth);
            yield return Frames(2);
            Assert.AreSame(_second.gameObject, Selected);
            Assert.AreSame(_second, _panel.LastInteracted);
        }

        [UnityTest]
        public IEnumerator Selection_NoPanel_UsesFirstSelected() {
            BuildEventSystem();
            GameObject _root = CreatePanel("Root", false);
            CreateSelectable<Button>(_root, "First", new Vector2(-150f, 0f));
            Button _second = CreateSelectable<Button>(_root, "Second", new Vector2(150f, 0f));
            yield return Frames(2);
            // Set after the module activated, which selects the first selected object itself
            eventSystem.firstSelectedGameObject = _second.gameObject;
            Assert.IsNull(Selected);

            Press(pad.buttonSouth);
            yield return Frames(2);
            Assert.AreSame(_second.gameObject, Selected);
        }

        [UnityTest]
        public IEnumerator Selection_PopupClosed_ReturnsToPanelBelow() {
            BuildEventSystem();
            GameObject _panelGo = CreatePanel("PanelA", true);
            SelectionPanel _panelA = _panelGo.GetComponent<SelectionPanel>();
            Button _b1 = CreateSelectable<Button>(_panelGo, "B1", new Vector2(-150f, 0f));
            Button _b2 = CreateSelectable<Button>(_panelGo, "B2", new Vector2(150f, 0f));
            _panelA.Initial = _b1;

            GameObject _popupGo = CreatePanel("PopupB", true, false);
            SelectionPanel _popup = _popupGo.GetComponent<SelectionPanel>();
            Button _c1 = CreateSelectable<Button>(_popupGo, "C1", new Vector2(0f, -100f));
            _popup.Initial = _c1;
            yield return Frames(2);

            Press(pad.buttonSouth);
            Release(pad.buttonSouth);
            yield return Frames(2);
            Assert.AreSame(_b1.gameObject, Selected);

            // Navigation moves the selection to b2, which becomes the panel's last element
            eventSystem.SetSelectedGameObject(_b2.gameObject);
            yield return Frames(2);
            Assert.AreSame(_b2, _panelA.LastInteracted);

            _popupGo.SetActive(true);
            yield return Frames(2);
            Assert.AreSame(_c1.gameObject, Selected);

            _popupGo.SetActive(false);
            yield return Frames(2);
            Assert.AreSame(_b2.gameObject, Selected);
            Assert.AreSame(_b2, _panelA.LastInteracted);
        }

        [UnityTest]
        public IEnumerator Selection_SelectedDisabled_Reselects() {
            BuildEventSystem();
            GameObject _panelGo = CreatePanel("Panel", true);
            SelectionPanel _panel = _panelGo.GetComponent<SelectionPanel>();
            Button _b1 = CreateSelectable<Button>(_panelGo, "B1", new Vector2(-150f, 0f));
            Button _b2 = CreateSelectable<Button>(_panelGo, "B2", new Vector2(0f, 0f));
            Button _b3 = CreateSelectable<Button>(_panelGo, "B3", new Vector2(150f, 0f));
            _panel.Initial = _b1;
            yield return Frames(2);
            eventSystem.firstSelectedGameObject = _b3.gameObject;

            Press(pad.buttonSouth);
            Release(pad.buttonSouth);
            yield return Frames(2);
            eventSystem.SetSelectedGameObject(_b2.gameObject);
            yield return Frames(2);

            // Last element inactive: the panel's initial is next
            _b2.gameObject.SetActive(false);
            yield return Frames(2);
            Assert.AreSame(_b1.gameObject, Selected);

            // Last element and initial not interactable: the EventSystem's first selected is next
            _b1.interactable = false;
            yield return Frames(2);
            Assert.AreSame(_b3.gameObject, Selected);
        }

        [UnityTest]
        public IEnumerator Selection_SwitchToMouse_Deselects() {
            BuildEventSystem();
            GameObject _panelGo = CreatePanel("Panel", true);
            Button _b1 = CreateSelectable<Button>(_panelGo, "B1", new Vector2(-150f, 0f));
            _panelGo.GetComponent<SelectionPanel>().Initial = _b1;
            yield return Frames(2);

            Press(pad.buttonSouth);
            Release(pad.buttonSouth);
            yield return Frames(2);
            Assert.AreSame(_b1.gameObject, Selected);

            Move(mouse.delta, new Vector2(20f, 0f));
            Assert.IsFalse(GameInput.Device.IsGamepad);
            Assert.IsNull(Selected);
            yield return Frames(2);
            Assert.IsNull(Selected, "Something was selected again while the mouse is in use");
        }

        [UnityTest]
        public IEnumerator Selection_ManageSelectionOff_NoChanges() {
            settings.ConfigureSelection(false);
            InputSettings.Use(settings);
            GameInput.Initialize();
            BuildEventSystem();
            GameObject _panelGo = CreatePanel("Panel", true);
            Button _b1 = CreateSelectable<Button>(_panelGo, "B1", new Vector2(-150f, 0f));
            Button _b2 = CreateSelectable<Button>(_panelGo, "B2", new Vector2(150f, 0f));
            _panelGo.GetComponent<SelectionPanel>().Initial = _b1;
            yield return Frames(2);
            eventSystem.firstSelectedGameObject = _b1.gameObject;

            Press(pad.buttonSouth);
            Release(pad.buttonSouth);
            yield return Frames(2);
            Assert.IsNull(Selected);

            eventSystem.SetSelectedGameObject(_b2.gameObject);
            Move(mouse.delta, new Vector2(20f, 0f));
            yield return Frames(2);
            Assert.AreSame(_b2.gameObject, Selected);
        }

        [UnityTest]
        public IEnumerator Selection_Tick_DoesNotAllocate() {
            BuildEventSystem();
            GameObject _panelGo = CreatePanel("Panel", true);
            Button _b1 = CreateSelectable<Button>(_panelGo, "B1", new Vector2(-150f, 0f));
            _panelGo.GetComponent<SelectionPanel>().Initial = _b1;
            yield return Frames(2);

            Move(mouse.position, ScreenCenter(_b1));
            yield return Frames(2);
            SelectionKeeper _keeper = GameInput.Selection;
            Assert.IsNotNull(_keeper);
            Assert.That(() => _keeper.Tick(), Is.Not.AllocatingGCMemory());

            Press(pad.buttonSouth);
            Release(pad.buttonSouth);
            yield return Frames(2);
            Assert.AreSame(_b1.gameObject, Selected);
            Assert.That(() => _keeper.Tick(), Is.Not.AllocatingGCMemory());
        }
        #endregion
    }
}
