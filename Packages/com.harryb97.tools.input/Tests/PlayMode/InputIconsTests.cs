using System.Collections.Generic;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.DualShock;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.XInput;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace HarryTools.InputTool.Tests {
    public class InputIconsTests : InputTestFixture {
        // ==================== VARIABLES ===================
        #region Private Variables
        private static int counter;
        private static string KbmAsset => "HarryInput_KbmSet" + counter;

        private Keyboard keyboard;
        private InputActionAsset asset;
        private GameInputSettings settings;
        private InputAction jump;
        private InputAction twoSlots;
        private IconSet kbmSet;
        private IconSet xboxSet;
        private Sprite kbmFallback;
        private Sprite space;
        private Sprite keyJ;
        private Sprite keyK;
        private Sprite buttonA;
        private Sprite buttonB;
        private readonly List<Object> created = new List<Object>();
        #endregion

        // ==================== SETUP ====================
        #region Setup
        public override void Setup() {
            base.Setup();
            counter++;
            keyboard = InputSystem.AddDevice<Keyboard>();
            InputSystem.AddDevice<Mouse>();

            asset = ScriptableObject.CreateInstance<InputActionAsset>();
            InputActionMap _gameplay = asset.AddActionMap("Gameplay");
            jump = _gameplay.AddAction("Jump", InputActionType.Button);
            jump.AddBinding("<Keyboard>/space");
            jump.AddBinding("<Gamepad>/buttonSouth");
            twoSlots = _gameplay.AddAction("TwoSlots", InputActionType.Button);
            twoSlots.AddBinding("<Keyboard>/space");
            twoSlots.AddBinding("<Keyboard>/k");
            twoSlots.AddBinding("<Gamepad>/buttonSouth");
            twoSlots.AddBinding("<Gamepad>/buttonEast");
            InputAction _move = _gameplay.AddAction("Move", InputActionType.Value, expectedControlLayout: "Vector2");
            _move.AddCompositeBinding("2DVector")
                .With("up", "<Keyboard>/w")
                .With("down", "<Keyboard>/s")
                .With("left", "<Keyboard>/a")
                .With("right", "<Keyboard>/d");

            kbmFallback = NewSprite("kbm_fallback");
            Sprite _xboxFallback = NewSprite("xbox_fallback");
            space = NewSprite("space");
            keyJ = NewSprite("j");
            keyK = NewSprite("k");
            buttonA = NewSprite("a");
            buttonB = NewSprite("b");

            kbmSet = NewSet("KbmSet", DeviceKind.KeyboardMouse, kbmFallback);
            kbmSet.SetEntry("<Keyboard>/space", space, "Espacio");
            kbmSet.SetEntry("<Keyboard>/j", keyJ, null);
            kbmSet.SetEntry("<Keyboard>/k", keyK, null);
            kbmSet.SetEntry("<Keyboard>/w", NewSprite("w"), null);
            kbmSet.SetEntry("<Keyboard>/s", null, null);
            xboxSet = NewSet("XboxSet", DeviceKind.Xbox, _xboxFallback);
            xboxSet.SetEntry("<Gamepad>/buttonSouth", buttonA, null);
            xboxSet.SetEntry("<Gamepad>/buttonEast", buttonB, null);

            settings = ScriptableObject.CreateInstance<GameInputSettings>();
            settings.Configure(asset, "Gameplay");
            settings.ConfigureIcons(kbmSet, xboxSet);
            GameInputSettings.Use(settings);
            GameInput.SetSaveStore(new FakeSaveStore());
            GameInput.Initialize();
        }

        public override void TearDown() {
            GameInputSettings.Use(null);
            GameInput.SetSaveStore(null);
            Object.DestroyImmediate(settings);
            Object.DestroyImmediate(asset);
            for (int i = 0; i < created.Count; i++) {
                if (created[i] != null) Object.DestroyImmediate(created[i]);
            }
            created.Clear();
            base.TearDown();
        }

        private Sprite NewSprite(string _name) {
            Texture2D _texture = new Texture2D(8, 8);
            Sprite _sprite = Sprite.Create(_texture, new Rect(0, 0, 8, 8), new Vector2(0.5f, 0.5f));
            _sprite.name = _name;
            created.Add(_texture);
            created.Add(_sprite);
            return _sprite;
        }

        private IconSet NewSet(string _name, DeviceKind _kind, Sprite _fallback) {
            IconSet _set = ScriptableObject.CreateInstance<IconSet>();
            _set.name = _name + counter;
            _set.Configure(_kind, _fallback);
            TMP_SpriteAsset _spriteAsset = ScriptableObject.CreateInstance<TMP_SpriteAsset>();
            _spriteAsset.name = "HarryInput_" + _name + counter;
            _spriteAsset.hashCode = TMP_TextUtilities.GetHashCode(_spriteAsset.name);
            _set.SetSpriteAsset(_spriteAsset);
            created.Add(_spriteAsset);
            created.Add(_set);
            return _set;
        }

        private void RebindJumpToJ() {
            GameInput.Bindings.Rebind(jump, BindingSlot.KeyboardPrimary);
            Press(keyboard.jKey);
            currentTime += 0.2;
            InputSystem.Update();
        }

        private void UseXbox() {
            XInputControllerWindows _pad = InputSystem.AddDevice<XInputControllerWindows>();
            Press(_pad.buttonSouth);
        }

        private static string Tag(string _glyph) {
            return "<sprite=\"" + KbmAsset + "\" name=\"" + _glyph + "\">";
        }
        #endregion

        // ==================== TESTS ====================
        #region Sprites
        [Test]
        public void Sprite_KeyboardPrimary() {
            Assert.AreSame(space, GameInput.Icons.GetSprite(jump));
            Assert.AreSame(kbmSet, GameInput.Icons.ActiveSet);
        }

        [Test]
        public void Sprite_XboxUsesGamepadSlot() {
            UseXbox();
            Assert.AreEqual(DeviceKind.Xbox, GameInput.Device.Current);
            Assert.AreSame(xboxSet, GameInput.Icons.ActiveSet);
            Assert.AreSame(buttonA, GameInput.Icons.GetSprite(jump));
        }

        [Test]
        public void Sprite_AfterRebind_Updates() {
            int _changed = 0;
            GameInput.Icons.Changed += () => _changed++;
            RebindJumpToJ();

            Assert.AreSame(keyJ, GameInput.Icons.GetSprite(jump));
            Assert.AreEqual(1, _changed);
        }

        [Test]
        public void Icon_LayoutSpecificGamepadPath_UsesGenericGlyph() {
            asset.Disable();
            InputAction _fire = asset.FindActionMap("Gameplay").AddAction("Fire", InputActionType.Button);
            _fire.AddBinding("<Keyboard>/j");
            _fire.AddBinding("<XInputController>/buttonSouth");
            UseXbox();

            Assert.AreSame(buttonA, GameInput.Icons.GetSprite(_fire));
            Assert.AreEqual("<sprite=\"" + xboxSet.SpriteAsset.name + "\" name=\"Gamepad_buttonSouth\">", GameInput.Icons.GetTmpTag(_fire));
        }

        [Test]
        public void Slot_GamepadWhileOnKeyboard_UsesXboxSet() {
            Assert.AreEqual(DeviceKind.KeyboardMouse, GameInput.Device.Current);
            Assert.AreSame(buttonA, GameInput.Icons.GetSprite(jump, BindingSlot.GamepadPrimary));
            Assert.AreEqual("<sprite=\"" + xboxSet.SpriteAsset.name + "\" name=\"Gamepad_buttonSouth\">", GameInput.Icons.GetTmpTag(jump, BindingSlot.GamepadPrimary));
        }

        [Test]
        public void Slot_PrimaryWhileOnGamepad_UsesKeyboardSet() {
            UseXbox();
            Assert.AreSame(space, GameInput.Icons.GetSprite(jump, BindingSlot.KeyboardPrimary));
            Assert.AreEqual(Tag("Keyboard_space"), GameInput.Icons.GetTmpTag(jump, BindingSlot.KeyboardPrimary));
        }

        [Test]
        public void Slot_SecondaryMissing_UsesFallback() {
            Assert.AreSame(kbmFallback, GameInput.Icons.GetSprite(jump, BindingSlot.KeyboardSecondary));
            Assert.AreEqual(Tag("fallback"), GameInput.Icons.GetTmpTag(jump, BindingSlot.KeyboardSecondary));
        }

        [Test]
        public void Sprite_GenericWithoutSet_UsesXbox() {
            Gamepad _pad = InputSystem.AddDevice<Gamepad>();
            Press(_pad.buttonSouth);
            Assert.AreEqual(DeviceKind.Generic, GameInput.Device.Current);
            Assert.AreSame(xboxSet, GameInput.Icons.ActiveSet);
            Assert.AreSame(buttonA, GameInput.Icons.GetSprite(jump));
        }

        [Test]
        public void Sprite_CompositeWithoutPart_UsesFirstPart() {
            InputAction _move = asset.FindAction("Gameplay/Move");
            Assert.AreEqual(Tag("Keyboard_w"), GameInput.Icons.GetTmpTag(_move));
        }
        #endregion

        #region Tags
        [Test]
        public void Tag_Binding_UsesAssetAndGlyph() {
            Assert.AreEqual(Tag("Keyboard_space"), GameInput.Icons.GetTmpTag(jump));
        }

        [Test]
        public void Tag_ClearedBinding_UsesFallbackGlyph() {
            GameInput.Bindings.Clear(jump, BindingSlot.KeyboardPrimary);
            Assert.AreEqual(Tag("fallback"), GameInput.Icons.GetTmpTag(jump));
            Assert.AreSame(kbmFallback, GameInput.Icons.GetSprite(jump));
        }

        [Test]
        public void Tag_MissingSprite_UsesFallbackGlyph() {
            InputAction _move = asset.FindAction("Gameplay/Move");
            Assert.AreEqual(Tag("fallback"), GameInput.Icons.GetTmpTag(_move, "down"));
            Assert.AreEqual(Tag("fallback"), GameInput.Icons.GetTmpTag(_move, "left"));
        }

        [Test]
        public void Init_RegistersSpriteAssets() {
            Assert.IsTrue(IsRegistered(kbmSet.SpriteAsset));
            Assert.IsTrue(IsRegistered(xboxSet.SpriteAsset));
        }

        private static bool IsRegistered(TMP_SpriteAsset _spriteAsset) {
            return MaterialReferenceManager.TryGetSpriteAsset(_spriteAsset.hashCode, out TMP_SpriteAsset _found) && _found == _spriteAsset;
        }
        #endregion

        #region Names
        [Test]
        public void DisplayName_RowOverride_Wins() {
            Assert.AreEqual("Espacio", GameInput.Icons.GetDisplayName(jump, BindingSlot.KeyboardPrimary));
            RebindJumpToJ();
            Assert.AreEqual("J", GameInput.Icons.GetDisplayName(jump, BindingSlot.KeyboardPrimary));
        }
        #endregion

        #region Missing sets
        private void UseSets(params IconSet[] _sets) {
            settings.ConfigureIcons(_sets);
            GameInputSettings.Use(settings);
            GameInput.SetSaveStore(new FakeSaveStore());
            GameInput.Initialize();
        }

        private void UsePlayStation() {
            DualSenseGamepadHID _pad = InputSystem.AddDevice<DualSenseGamepadHID>();
            ButtonControl _button = _pad.buttonSouth;
            using (StateEvent.From(_pad, out InputEventPtr _event)) {
                _event.time = InputState.currentTime;
                _button.WriteValueIntoEvent(1f, _event);
                InputSystem.QueueEvent(_event);
            }
            InputSystem.Update();
        }

        [Test]
        public void Missing_PlayStationSet_UsesXbox() {
            UseSets(kbmSet, xboxSet);
            UsePlayStation();
            Assert.AreEqual(DeviceKind.PlayStation, GameInput.Device.Current);
            Assert.AreSame(xboxSet, GameInput.Icons.ActiveSet);
            Assert.AreSame(buttonA, GameInput.Icons.GetSprite(jump));
            Assert.AreEqual("<sprite=\"" + xboxSet.SpriteAsset.name + "\" name=\"Gamepad_buttonSouth\">", GameInput.Icons.GetTmpTag(jump));
        }

        [Test]
        public void Missing_KeyboardSet_UsesGamepadSetAndWarnsOnce() {
            UseSets(xboxSet);
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("No Icon Set for KeyboardMouse"));
            Assert.AreSame(xboxSet, GameInput.Icons.ActiveSet);
            GameInput.Icons.GetTmpTag(jump);
            GameInput.Icons.GetSprite(jump);
            Assert.AreEqual("<sprite=\"" + xboxSet.SpriteAsset.name + "\" name=\"fallback\">", GameInput.Icons.GetTmpTag(jump));
        }

        [Test]
        public void Missing_AllSets_FallbackTagNullSpriteImageCleared() {
            UseSets();
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("no Icon Sets"));
            Assert.AreEqual("<sprite name=\"fallback\">", GameInput.Icons.GetTmpTag(jump));
            Assert.IsNull(GameInput.Icons.GetSprite(jump));

            GameObject _go = new GameObject("icon", typeof(Image));
            created.Add(_go);
            _go.SetActive(false);
            InputIconImage _icon = _go.AddComponent<InputIconImage>();
            InputActionReference _reference = InputActionReference.Create(jump);
            created.Add(_reference);
            _icon.action = _reference;
            Image _image = _go.GetComponent<Image>();
            _image.sprite = space;
            _go.SetActive(true);
            Assert.IsNull(_image.sprite);
            Assert.IsFalse(_image.enabled);

            UseSets(kbmSet, xboxSet);
            _icon.Refresh();
            Assert.AreSame(space, _image.sprite);
            Assert.IsTrue(_image.enabled);
        }
        #endregion

        #region Empty Primary
        [Test]
        public void Prompt_PrimaryCleared_UsesSecondary() {
            GameInput.Bindings.Clear(twoSlots, BindingSlot.KeyboardPrimary);
            Assert.AreSame(keyK, GameInput.Icons.GetSprite(twoSlots));
        }

        [Test]
        public void Prompt_GamepadPrimaryCleared_UsesSecondary() {
            UseXbox();
            GameInput.Bindings.Clear(twoSlots, BindingSlot.GamepadPrimary);
            Assert.AreSame(buttonB, GameInput.Icons.GetSprite(twoSlots));
        }

        [Test]
        public void Prompt_BothEmpty_Fallback() {
            GameInput.Bindings.Clear(twoSlots, BindingSlot.KeyboardPrimary);
            GameInput.Bindings.Clear(twoSlots, BindingSlot.KeyboardSecondary);
            Assert.AreSame(kbmFallback, GameInput.Icons.GetSprite(twoSlots));
        }

        [Test]
        public void Tag_PrimaryCleared_UsesSecondary() {
            GameInput.Bindings.Clear(twoSlots, BindingSlot.KeyboardPrimary);
            Assert.AreEqual(Tag("Keyboard_k"), GameInput.Icons.GetTmpTag(twoSlots));
            Assert.AreEqual(Tag("Keyboard_k"), InputTextResolver.Resolve("<input=TwoSlots>"));
        }
        #endregion

        #region Resolver
        [Test]
        public void Resolver_ReplacesAllTags() {
            string _result = InputTextResolver.Resolve("A <input=Jump> B <input=Gameplay/Move:up>");
            Assert.AreEqual("A " + Tag("Keyboard_space") + " B " + Tag("Keyboard_w"), _result);
        }

        [Test]
        public void Resolver_NoParse_Untouched() {
            Assert.AreEqual("<noparse><input=Jump></noparse> " + Tag("Keyboard_space"),
                InputTextResolver.Resolve("<noparse><input=Jump></noparse> <input=Jump>"));
        }

        [Test]
        public void Resolver_InvalidArgument_FallbackGlyph() {
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex(".*"));
            Assert.AreEqual("x " + Tag("fallback"), InputTextResolver.Resolve("x <input=Nope>"));
        }
        #endregion

        #region Components
        [Test]
        public void ImageComponent_RefreshesOnDeviceChange() {
            GameObject _go = new GameObject("icon", typeof(Image));
            created.Add(_go);
            _go.SetActive(false);
            InputIconImage _icon = _go.AddComponent<InputIconImage>();
            InputActionReference _reference = InputActionReference.Create(jump);
            created.Add(_reference);
            _icon.action = _reference;
            _go.SetActive(true);
            Image _image = _go.GetComponent<Image>();
            Assert.AreSame(space, _image.sprite);

            UseXbox();
            Assert.AreSame(buttonA, _image.sprite);
        }

        [Test]
        public void PromptText_RefreshesOnRebind() {
            GameObject _go = new GameObject("prompt", typeof(TextMeshProUGUI));
            created.Add(_go);
            _go.SetActive(false);
            InputPromptText _prompt = _go.AddComponent<InputPromptText>();
            _prompt.SetText("Press <input=Jump>");
            _go.SetActive(true);
            TMP_Text _text = _go.GetComponent<TMP_Text>();
            Assert.AreEqual("Press " + Tag("Keyboard_space"), _text.text);

            RebindJumpToJ();
            Assert.AreEqual("Press " + Tag("Keyboard_j"), _text.text);
        }

        [Test]
        public void ReferenceOverloads_MatchTheAction() {
            InputActionReference _reference = InputActionReference.Create(jump);
            created.Add(_reference);
            InputIcons _icons = GameInput.Icons;
            Assert.AreSame(space, _icons.GetSprite(_reference));
            Assert.AreSame(buttonA, _icons.GetSprite(_reference, BindingSlot.GamepadPrimary));
            Assert.AreEqual(_icons.GetTmpTag(jump), _icons.GetTmpTag(_reference));
            Assert.AreEqual(_icons.GetTmpTag(jump, BindingSlot.GamepadPrimary), _icons.GetTmpTag(_reference, BindingSlot.GamepadPrimary));
            Assert.AreEqual("Espacio", _icons.GetDisplayName(_reference, BindingSlot.KeyboardPrimary));
            Assert.AreEqual(GameInput.Bindings.DisplayName(jump, BindingSlot.KeyboardPrimary), GameInput.Bindings.DisplayName(_reference, BindingSlot.KeyboardPrimary));
            Assert.AreEqual("Espacio", _icons.GetDisplayName(_reference, BindingSlot.KeyboardPrimary, ""), "An empty part is the same as no part");
            Assert.AreEqual("", GameInput.Bindings.DisplayName((InputActionReference)null, BindingSlot.KeyboardPrimary));
        }

        [Test]
        public void Presses_AcceptReferences() {
            InputActionReference _reference = InputActionReference.Create(jump);
            created.Add(_reference);
            Assert.AreSame(jump, new HoldPress(_reference, 1f).Action);
            Assert.AreSame(jump, new MashPress(_reference, 0.1f, 0f).Action);
            Assert.AreSame(jump, new TimedPress(_reference, 1f, 0.1f, 0.2f).Action);
        }
        #endregion
    }
}
