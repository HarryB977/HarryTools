#if HARRYTOOLS_INPUT_TEXTEFFECTS
using System.Collections.Generic;
using System.Reflection;
using HarryTools.TextEffects;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XInput;
using UnityEngine.TestTools;
using UnityEngine.TextCore;
using Object = UnityEngine.Object;

namespace HarryTools.InputTool.Tests {
    public class TextEffectsBridgeTests : InputTestFixture {
        // ==================== VARIABLES ===================
        #region Private Variables
        private static int counter;

        private Keyboard keyboard;
        private InputActionAsset asset;
        private GameInputSettings settings;
        private TextEffectsSettings textSettings;
        private InputAction jump;
        private GameObject canvasObject;
        private float savedTimeScale;
        private readonly List<Object> created = new List<Object>();
        #endregion

        // ==================== SETUP ====================
        #region Setup
        public override void Setup() {
            base.Setup();
            counter++;
            savedTimeScale = Time.timeScale;
            // Update ticks with scaled time, so only the manual ticks of each test advance the text
            Time.timeScale = 0f;

            textSettings = ScriptableObject.CreateInstance<TextEffectsSettings>();
            textSettings.hideFlags = HideFlags.HideAndDontSave;
            typeof(TextEffectsSettings).GetMethod("UseForTests", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, new object[] { textSettings });

            keyboard = InputSystem.AddDevice<Keyboard>();
            InputSystem.AddDevice<Mouse>();

            asset = ScriptableObject.CreateInstance<InputActionAsset>();
            InputActionMap _gameplay = asset.AddActionMap("Gameplay");
            jump = _gameplay.AddAction("Jump", InputActionType.Button);
            jump.AddBinding("<Keyboard>/space");
            jump.AddBinding("<Gamepad>/buttonSouth");
            InputAction _twoSlots = _gameplay.AddAction("TwoSlots", InputActionType.Button);
            _twoSlots.AddBinding("<Keyboard>/space");
            _twoSlots.AddBinding("<Keyboard>/k");

            IconSet _kbmSet = NewSet("Kbm", DeviceKind.KeyboardMouse, "fallback", "Keyboard_space", "Keyboard_j", "Keyboard_k");
            _kbmSet.SetEntry("<Keyboard>/space", NewSprite("space"), null);
            _kbmSet.SetEntry("<Keyboard>/j", NewSprite("j"), null);
            _kbmSet.SetEntry("<Keyboard>/k", NewSprite("k"), null);
            IconSet _xboxSet = NewSet("Xbox", DeviceKind.Xbox, "fallback", "Gamepad_buttonSouth");
            _xboxSet.SetEntry("<Gamepad>/buttonSouth", NewSprite("a"), null);

            settings = ScriptableObject.CreateInstance<GameInputSettings>();
            settings.Configure(asset, "Gameplay");
            settings.ConfigureIcons(_kbmSet, _xboxSet);
            GameInputSettings.Use(settings);
            GameInput.SetSaveStore(new FakeSaveStore());
            GameInput.Initialize();

            canvasObject = new GameObject("InputBridgeCanvas", typeof(Canvas));
        }

        public override void TearDown() {
            Time.timeScale = savedTimeScale;
            if (canvasObject != null) Object.DestroyImmediate(canvasObject);
            GameInputSettings.Use(null);
            GameInput.SetSaveStore(null);
            Object.DestroyImmediate(settings);
            Object.DestroyImmediate(asset);
            for (int i = 0; i < created.Count; i++) {
                if (created[i] != null) Object.DestroyImmediate(created[i]);
            }
            created.Clear();
            typeof(TextEffectsSettings).GetMethod("ClearForTests", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, null);
            Object.DestroyImmediate(textSettings);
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

        private IconSet NewSet(string _name, DeviceKind _kind, params string[] _glyphs) {
            IconSet _set = ScriptableObject.CreateInstance<IconSet>();
            _set.name = _name + counter;
            _set.Configure(_kind, NewSprite(_name + "_fallback"));
            _set.SetSpriteAsset(BuildSpriteAsset("HarryInput_" + _name + counter, _glyphs));
            created.Add(_set);
            return _set;
        }

        private TMP_SpriteAsset BuildSpriteAsset(string _assetName, string[] _names) {
            Texture2D _texture = new Texture2D(32 * _names.Length, 32) { hideFlags = HideFlags.HideAndDontSave };
            created.Add(_texture);

            TMP_SpriteAsset _asset = ScriptableObject.CreateInstance<TMP_SpriteAsset>();
            _asset.name = _assetName;
            _asset.hashCode = TMP_TextUtilities.GetHashCode(_assetName);
            _asset.hideFlags = HideFlags.HideAndDontSave;
            created.Add(_asset);
            // A current version skips the legacy upgrade TextMeshPro runs on assets without one
            typeof(TMP_Asset).GetField("m_Version", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(_asset, "1.1.0");
            _asset.spriteSheet = _texture;
            _asset.faceInfo = new FaceInfo { pointSize = 32, scale = 1f, lineHeight = 32f, ascentLine = 32f, baseline = 0f, descentLine = 0f };

            for (int _i = 0; _i < _names.Length; _i++) {
                TMP_SpriteGlyph _glyph = new TMP_SpriteGlyph((uint)_i, new GlyphMetrics(32f, 32f, 0f, 32f, 32f), new GlyphRect(_i * 32, 0, 32, 32), 1f, 0);
                _asset.spriteGlyphTable.Add(_glyph);
                _asset.spriteCharacterTable.Add(new TMP_SpriteCharacter(0xFFFE, _glyph) { name = _names[_i] });
            }

            Material _material = new Material(Shader.Find("TextMeshPro/Sprite")) { hideFlags = HideFlags.HideAndDontSave };
            _material.mainTexture = _texture;
            created.Add(_material);
            _asset.material = _material;
            _asset.UpdateLookupTables();
            return _asset;
        }

        private EffectText Build(string _text) {
            GameObject _go = new GameObject("Text");
            _go.SetActive(false);
            _go.transform.SetParent(canvasObject.transform, false);
            _go.AddComponent<TextMeshProUGUI>();
            EffectText _effect = _go.AddComponent<EffectText>();
            SetInternal(_effect, "PlainText", _text);
            SetInternal(_effect, "CharactersPerSecond", 10f);
            _effect.TimeMode = TimeMode.Scaled;
            _go.SetActive(true);
            _go.GetComponent<TMP_Text>().ForceMeshUpdate();
            return _effect;
        }

        private static void SetInternal(EffectText _effect, string _property, object _value) {
            typeof(EffectText).GetProperty(_property, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(_effect, _value);
        }

        private static void Tick(EffectText _effect, float _dt) {
            typeof(EffectText).GetMethod("Tick", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(_effect, new object[] { _dt });
        }

        private static int VisibleCount(EffectText _effect) {
            return (int)typeof(EffectText).GetProperty("VisibleCount", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(_effect);
        }

        private static string SpriteName(EffectText _effect, int _index) {
            TMP_CharacterInfo _info = _effect.GetComponent<TMP_Text>().textInfo.characterInfo[_index];
            return _info.elementType == TMP_TextElementType.Sprite ? ((TMP_SpriteCharacter)_info.textElement).name : null;
        }
        #endregion

        // ==================== TESTS ====================
        #region Tests
        [Test]
        public void EffectText_InputTag_ShowsSprite() {
            EffectText _effect = Build("<input=Jump> salta");

            StringAssert.Contains("name=\"Keyboard_space\"", _effect.GetComponent<TMP_Text>().text);
            Assert.AreEqual("Keyboard_space", SpriteName(_effect, 0));
        }

        [Test]
        public void InputTag_PrimaryCleared_ShowsSecondary() {
            GameInput.Bindings.Clear(asset.FindAction("Gameplay/TwoSlots"), BindingSlot.KeyboardPrimary);
            EffectText _effect = Build("<input=TwoSlots> salta");

            Assert.AreEqual("Keyboard_k", SpriteName(_effect, 0));
        }

        [Test]
        public void InputTag_DeviceChange_MidTyping_KeepsVisibleCount() {
            EffectText _effect = Build("<input=Jump> hola");
            Tick(_effect, 0.25f);
            Assert.AreEqual(3, VisibleCount(_effect));

            XInputControllerWindows _pad = InputSystem.AddDevice<XInputControllerWindows>();
            Press(_pad.buttonSouth);

            Assert.AreEqual(3, VisibleCount(_effect));
            Assert.AreEqual(EffectTextState.Typing, _effect.State);
            Assert.AreEqual("Gamepad_buttonSouth", SpriteName(_effect, 0));
            StringAssert.Contains("name=\"Gamepad_buttonSouth\"", _effect.GetComponent<TMP_Text>().text);
        }

        [Test]
        public void InputTag_Rebind_Refreshes() {
            EffectText _effect = Build("<input=Jump> hola");
            Assert.AreEqual("Keyboard_space", SpriteName(_effect, 0));

            GameInput.Bindings.Rebind(jump, BindingSlot.KeyboardPrimary);
            Press(keyboard.jKey);
            currentTime += 0.2;
            InputSystem.Update();

            Assert.AreEqual("Keyboard_j", SpriteName(_effect, 0));
        }

        [Test]
        public void InputTag_InvalidArgument_KeepsOneCharacter() {
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex(".*"));
            EffectText _effect = Build("<input=Nope> hola");

            Assert.AreEqual("fallback", SpriteName(_effect, 0));
        }

        [Test]
        public void Substitution_RegisteredOnce_AndSurvivesReset() {
            Assert.IsTrue(TextSubstitutions.TryGet("input", out ITextSubstitution _first));
            GameInput.Initialize();
            Assert.IsTrue(TextSubstitutions.TryGet("input", out ITextSubstitution _second));
            Assert.AreSame(_first, _second);

            GameInput.ResetState();
            Assert.IsTrue(TextSubstitutions.TryGet("input", out ITextSubstitution _third), "The tag does not depend on the package having started");
            Assert.AreSame(_first, _third);
        }

        [Test]
        public void TryResolve_BeforeReady_DoesNotInitialize() {
            GameInput.ResetState();
            Assert.IsFalse(GameInput.IsReady);

            Assert.IsTrue(InputTextSubstitution.Instance.TryResolve("Jump", out string _markup));

            Assert.IsFalse(GameInput.IsReady, "Resolving in the middle of a parse must not start the package");
            StringAssert.Contains("name=\"Keyboard_space\"", _markup);
        }

        [Test]
        public void EffectText_ParsedBeforeReady_ResolvesWhenThePackageStarts() {
            GameInput.ResetState();
            EffectText _effect = Build("<input=Jump> hola");
            Assert.IsFalse(GameInput.IsReady);
            Assert.AreEqual("Keyboard_space", SpriteName(_effect, 0));

            int _notified = 0;
            System.Action<string> _handler = _name => { if (_name == "input") _notified++; };
            TextSubstitutions.Changed += _handler;
            GameInput.Initialize();
            TextSubstitutions.Changed -= _handler;

            Assert.IsTrue(GameInput.IsReady);
            Assert.GreaterOrEqual(_notified, 1, "Texts parsed before the package was ready must be told to resolve again");
            Assert.AreEqual("Keyboard_space", SpriteName(_effect, 0));
        }
        #endregion
    }
}
#endif
