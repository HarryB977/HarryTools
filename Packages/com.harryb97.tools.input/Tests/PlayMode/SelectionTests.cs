using System;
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
        private Keyboard keyboard;
        private Gamepad pad;
        private InputActionAsset asset;
        private GameInputSettings settings;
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
            keyboard = InputSystem.AddDevice<Keyboard>();
            pad = InputSystem.AddDevice<Gamepad>();

            asset = ScriptableObject.CreateInstance<InputActionAsset>();
            asset.name = "SelectionActions";
            asset.AddActionMap("Gameplay").AddAction("Jump", InputActionType.Button, "<Keyboard>/space");
            InputActionMap _ui = asset.AddActionMap("UI");
            _ui.AddAction("Point", InputActionType.PassThrough, "<Mouse>/position", expectedControlLayout: "Vector2");
            _ui.AddAction("Click", InputActionType.PassThrough, "<Mouse>/leftButton", expectedControlLayout: "Button");
            _ui.AddAction("Submit", InputActionType.Button, "<Gamepad>/buttonSouth").AddBinding("<Keyboard>/enter");

            settings = ScriptableObject.CreateInstance<GameInputSettings>();
            settings.Configure(asset, "UI");
            GameInputSettings.Use(settings);
            GameInput.SetSaveStore(new FakeSaveStore());
            GameInput.Initialize();
        }

        public override void TearDown() {
            for (int i = created.Count - 1; i >= 0; i--) {
                if (created[i] != null) Object.DestroyImmediate(created[i]);
            }
            created.Clear();
            GameInputSettings.Use(null);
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
            GameInputSettings.Use(settings);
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

            SelectionPanel _panel = _panelGo.GetComponent<SelectionPanel>();
            Move(mouse.position, ScreenCenter(_b1));
            yield return Frames(2);
            SelectionKeeper _keeper = GameInput.Selection;
            Assert.IsNotNull(_keeper);

            // Moved in this frame, so the measured ticks take the hover branch and record the element again
            _panel.LastInteracted = null;
            Move(mouse.position, ScreenCenter(_b1) + new Vector2(2f, 0f));
            Assert.That(() => _keeper.Tick(), Is.Not.AllocatingGCMemory());
            Assert.AreSame(_b1, _panel.LastInteracted, "The hover branch did not run");

            Press(pad.buttonSouth);
            Release(pad.buttonSouth);
            yield return Frames(2);
            Assert.AreSame(_b1.gameObject, Selected);
            Assert.That(() => _keeper.Tick(), Is.Not.AllocatingGCMemory());
        }

        [UnityTest]
        public IEnumerator Selection_KeyPress_KeepsGamepadSelection() {
            BuildEventSystem();
            GameObject _panelGo = CreatePanel("Panel", true);
            Button _b1 = CreateSelectable<Button>(_panelGo, "B1", new Vector2(-150f, 0f));
            _panelGo.GetComponent<SelectionPanel>().Initial = _b1;
            yield return Frames(2);

            Press(pad.buttonSouth);
            Release(pad.buttonSouth);
            yield return Frames(2);
            Assert.AreSame(_b1.gameObject, Selected);

            Press(keyboard.enterKey);
            Assert.AreSame(_b1.gameObject, Selected, "The key press cleared the selection before the UI saw it");
            yield return Frames(2);
            Release(keyboard.enterKey);
            Press(keyboard.downArrowKey);
            Release(keyboard.downArrowKey);
            yield return Frames(2);
            Assert.AreSame(_b1.gameObject, Selected);
        }

        [UnityTest]
        public IEnumerator Selection_MouseDeselect_ThenArrowKey_SelectsLastInteracted() {
            BuildEventSystem();
            GameObject _panelGo = CreatePanel("Panel", true);
            SelectionPanel _panel = _panelGo.GetComponent<SelectionPanel>();
            Button _b1 = CreateSelectable<Button>(_panelGo, "B1", new Vector2(-150f, 0f));
            Button _b2 = CreateSelectable<Button>(_panelGo, "B2", new Vector2(150f, 0f));
            _panel.Initial = _b1;
            yield return Frames(2);

            Press(pad.buttonSouth);
            Release(pad.buttonSouth);
            yield return Frames(2);
            eventSystem.SetSelectedGameObject(_b2.gameObject);
            yield return Frames(2);

            Move(mouse.delta, new Vector2(20f, 0f));
            yield return Frames(2);
            Assert.IsNull(Selected);

            Press(keyboard.downArrowKey);
            Release(keyboard.downArrowKey);
            yield return Frames(2);
            Assert.AreSame(_b2.gameObject, Selected);
            Assert.IsFalse(GameInput.Device.IsGamepad);
        }

        [UnityTest]
        public IEnumerator Selection_TypingInFocusedInputField_KeepsFocus() {
            BuildEventSystem();
            GameObject _panelGo = CreatePanel("Panel", true);
            SelectionPanel _panel = _panelGo.GetComponent<SelectionPanel>();
            Button _b1 = CreateSelectable<Button>(_panelGo, "B1", new Vector2(-150f, 0f));
            InputField _field = CreateSelectable<InputField>(_panelGo, "Field", new Vector2(150f, 0f));
            GameObject _textGo = new GameObject("Text", typeof(RectTransform));
            _textGo.transform.SetParent(_field.transform, false);
            Text _text = _textGo.AddComponent<Text>();
            _text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _field.textComponent = _text;
            _panel.Initial = _b1;
            yield return Frames(2);

            // Focused with the mouse, then the pointer rests over another element
            eventSystem.SetSelectedGameObject(_field.gameObject);
            yield return Frames(2);
            Assert.IsTrue(_field.isFocused, "The input field did not activate");
            Move(mouse.position, ScreenCenter(_b1));
            yield return Frames(2);
            Assert.AreSame(_b1, _panel.LastInteracted);

            Press(keyboard.aKey);
            Release(keyboard.aKey);
            yield return Frames(2);
            Press(keyboard.bKey);
            Release(keyboard.bKey);
            yield return Frames(2);
            Assert.AreSame(_field.gameObject, Selected);
            Assert.IsTrue(_field.isFocused);

            // Nudging the mouse while typing keeps the field too
            Move(mouse.delta, new Vector2(20f, 0f));
            yield return Frames(2);
            Assert.AreSame(_field.gameObject, Selected);
        }

        [UnityTest]
        public IEnumerator Selection_ClickThenHover_GamepadSelectsHovered() {
            BuildEventSystem();
            GameObject _panelGo = CreatePanel("Panel", true);
            SelectionPanel _panel = _panelGo.GetComponent<SelectionPanel>();
            Button _x = CreateSelectable<Button>(_panelGo, "X", new Vector2(-150f, 0f));
            Button _y = CreateSelectable<Button>(_panelGo, "Y", new Vector2(150f, 0f));
            _panel.Initial = _x;
            yield return Frames(2);

            Move(mouse.position, ScreenCenter(_x));
            yield return Frames(2);
            Press(mouse.leftButton);
            yield return null;
            Release(mouse.leftButton);
            yield return Frames(2);
            Assert.AreSame(_x.gameObject, Selected, "The click did not select X");

            Move(mouse.position, ScreenCenter(_y));
            yield return Frames(2);
            Assert.AreSame(_y, _panel.LastInteracted);

            Press(pad.buttonSouth);
            yield return Frames(2);
            Assert.AreSame(_y.gameObject, Selected);
        }

        [UnityTest]
        public IEnumerator Selection_WakingGamepadPress_DoesNotSubmitStaleClickSelection() {
            yield return WakingPress(() => Press(pad.buttonSouth));
        }

        [UnityTest]
        public IEnumerator Selection_WakingEnterPress_DoesNotSubmitStaleClickSelection() {
            yield return WakingPress(() => Press(keyboard.enterKey));
        }

        private IEnumerator WakingPress(Action _wake) {
            BuildEventSystem();
            GameObject _panelGo = CreatePanel("Panel", true);
            SelectionPanel _panel = _panelGo.GetComponent<SelectionPanel>();
            Button _x = CreateSelectable<Button>(_panelGo, "X", new Vector2(-150f, 0f));
            Button _y = CreateSelectable<Button>(_panelGo, "Y", new Vector2(150f, 0f));
            _panel.Initial = _x;
            int _xClicks = 0;
            _x.onClick.AddListener(() => _xClicks++);
            yield return Frames(2);

            Move(mouse.position, ScreenCenter(_x));
            yield return Frames(2);
            Press(mouse.leftButton);
            yield return null;
            Release(mouse.leftButton);
            yield return Frames(2);
            Assert.AreSame(_x.gameObject, Selected, "The click did not select X");
            Assert.AreEqual(1, _xClicks);

            Move(mouse.position, ScreenCenter(_y));
            yield return Frames(2);

            _wake();
            yield return Frames(3);
            Assert.AreEqual(1, _xClicks, "The waking press acted on the stale selection");
            Assert.AreSame(_y.gameObject, Selected);
        }

        [UnityTest]
        public IEnumerator Selection_PopupOpenedByClick_GamepadSelectsPopup() {
            BuildEventSystem();
            GameObject _panelGo = CreatePanel("PanelA", true);
            Button _open = CreateSelectable<Button>(_panelGo, "Open", new Vector2(-150f, 0f));
            _panelGo.GetComponent<SelectionPanel>().Initial = _open;
            GameObject _popupGo = CreatePanel("PopupB", true, false);
            Button _c1 = CreateSelectable<Button>(_popupGo, "C1", new Vector2(0f, -100f));
            _popupGo.GetComponent<SelectionPanel>().Initial = _c1;
            _open.onClick.AddListener(() => _popupGo.SetActive(true));
            yield return Frames(2);

            Move(mouse.position, ScreenCenter(_open));
            yield return Frames(2);
            Press(mouse.leftButton);
            yield return null;
            Release(mouse.leftButton);
            yield return Frames(2);
            Assert.IsTrue(_popupGo.activeSelf, "The click did not open the popup");
            Assert.AreSame(_open.gameObject, Selected);

            Press(pad.buttonSouth);
            yield return Frames(2);
            Assert.AreSame(_c1.gameObject, Selected);
        }
        #endregion
    }
}
