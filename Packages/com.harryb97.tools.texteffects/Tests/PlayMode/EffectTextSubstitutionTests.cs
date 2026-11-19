using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.TextCore;

namespace HarryTools.TextEffects.Tests {
    public class EffectTextSubstitutionTests {
        // ==================== VARIABLES ===================
        #region Private Variables
        /// <summary> Replaces the tag with the markup currently set, whatever the argument </summary>
        private sealed class MutableSubstitution : ITextSubstitution {
            public string Markup = "<sprite name=\"x\">";
            public int Resolves;
            public string TagName => "fake";

            public bool TryResolve(string _argument, out string _tmpMarkup) {
                Resolves++;
                _tmpMarkup = Markup;
                return true;
            }

            public bool Validate(string _argument, out string _message) {
                _message = null;
                return true;
            }
        }

        private GameObject canvasObject;
        private TextEffectsSettings settings;
        private TMP_SpriteAsset spriteAsset;
        private MutableSubstitution substitution;
        private float savedTimeScale;
        private readonly List<UnityEngine.Object> created = new List<UnityEngine.Object>();
        #endregion

        // ==================== SETUP ===================
        #region Setup
        [SetUp]
        public void SetUp() {
            savedTimeScale = Time.timeScale;
            // Update ticks with scaled time, so only the manual ticks of each test advance the text
            Time.timeScale = 0f;
            settings = ScriptableObject.CreateInstance<TextEffectsSettings>();
            settings.hideFlags = HideFlags.HideAndDontSave;
            TextEffectsSettings.UseForTests(settings);
            spriteAsset = BuildSpriteAsset("x", "y");
            substitution = new MutableSubstitution();
            TextSubstitutions.Register(substitution);
            canvasObject = new GameObject("TextEffectsSubstitutionCanvas", typeof(Canvas));
        }

        [TearDown]
        public void TearDown() {
            Time.timeScale = savedTimeScale;
            TextSubstitutions.Unregister(substitution);
            if (canvasObject != null) UnityEngine.Object.DestroyImmediate(canvasObject);
            for (int _i = 0; _i < created.Count; _i++) {
                if (created[_i] != null) UnityEngine.Object.DestroyImmediate(created[_i]);
            }
            created.Clear();
            TextEffectsSettings.ClearForTests();
            UnityEngine.Object.DestroyImmediate(settings);
        }

        private TMP_SpriteAsset BuildSpriteAsset(params string[] _names) {
            Texture2D _texture = new Texture2D(32 * _names.Length, 32) { hideFlags = HideFlags.HideAndDontSave };
            created.Add(_texture);

            TMP_SpriteAsset _asset = ScriptableObject.CreateInstance<TMP_SpriteAsset>();
            _asset.name = "SubstitutionTestSprites";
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
            TextMeshProUGUI _tmp = _go.AddComponent<TextMeshProUGUI>();
            _tmp.spriteAsset = spriteAsset;
            EffectText _effect = _go.AddComponent<EffectText>();
            _effect.PlainText = _text;
            _effect.CharactersPerSecond = 10f;
            _effect.TimeMode = TimeMode.Scaled;
            _go.SetActive(true);
            return _effect;
        }

        private static string SpriteName(EffectText _effect, int _index) {
            TMP_CharacterInfo _info = _effect.GetComponent<TMP_Text>().textInfo.characterInfo[_index];
            return _info.elementType == TMP_TextElementType.Sprite ? ((TMP_SpriteCharacter)_info.textElement).name : null;
        }

        private static byte Alpha(EffectText _effect, int _index) {
            TMP_TextInfo _info = _effect.GetComponent<TMP_Text>().textInfo;
            TMP_CharacterInfo _char = _info.characterInfo[_index];
            return _info.meshInfo[_char.materialReferenceIndex].colors32[_char.vertexIndex].a;
        }
        #endregion

        // ==================== TESTS ===================
        [UnityTest]
        public IEnumerator Refresh_MidTyping_KeepsProgress() {
            EffectText _effect = Build("<fake=x> hola");
            yield return null;
            Assert.AreEqual("x", SpriteName(_effect, 0));

            // 10 characters per second: 0.25 s shows three characters
            _effect.Tick(0.25f);
            Assert.AreEqual(3, _effect.VisibleCount);

            List<int> _shown = new List<int>();
            _effect.CharacterShown += _args => _shown.Add(_args.Index);
            substitution.Markup = "<sprite name=\"y\">";
            TextSubstitutions.NotifyChanged("fake");

            Assert.AreEqual(3, _effect.VisibleCount);
            Assert.AreEqual(EffectTextState.Typing, _effect.State);
            Assert.AreEqual("y", SpriteName(_effect, 0));
            Assert.AreEqual("<fake=x> hola", _effect.Text);
            Assert.AreEqual(255, Alpha(_effect, 2), "A character shown before the refresh stays visible");
            Assert.AreEqual(0, Alpha(_effect, 4), "A character not shown yet stays hidden");

            _effect.Tick(0.1f);
            CollectionAssert.AreEqual(new[] { 3 }, _shown, "Typing continues from where it was");
        }

        [UnityTest]
        public IEnumerator Refresh_KeepsPendingCommands() {
            EffectText _effect = Build("<fake=x>a<event=go>bcd");
            int _events = 0;
            _effect.EventReached += _name => _events++;
            yield return null;

            _effect.Tick(0.25f);
            Assert.AreEqual(3, _effect.VisibleCount);
            Assert.AreEqual(1, _events);

            substitution.Markup = "<sprite name=\"y\">";
            TextSubstitutions.NotifyChanged("fake");
            _effect.Tick(1f);

            Assert.AreEqual(EffectTextState.Complete, _effect.State);
            Assert.AreEqual(1, _events, "An event already reached is not repeated");
        }

        [UnityTest]
        public IEnumerator Refresh_CharacterCountChanges_Restarts() {
            EffectText _effect = Build("<fake=x> hola");
            yield return null;
            _effect.Tick(0.25f);
            Assert.AreEqual(3, _effect.VisibleCount);

            substitution.Markup = "abc";
            LogAssert.Expect(LogType.Warning, new Regex("restarts"));
            TextSubstitutions.NotifyChanged("fake");

            Assert.AreEqual("abc hola", _effect.GetComponent<TMP_Text>().text);
            Assert.AreEqual(0, _effect.VisibleCount);
            Assert.AreEqual(EffectTextState.Typing, _effect.State);
            Assert.AreEqual("<fake=x> hola", _effect.Text);
        }

        [UnityTest]
        public IEnumerator Changed_OtherTag_NoRefresh() {
            EffectText _effect = Build("<fake=x> hola");
            yield return null;
            _effect.Tick(0.25f);
            int _resolves = substitution.Resolves;

            substitution.Markup = "<sprite name=\"y\">";
            TextSubstitutions.NotifyChanged("other");

            Assert.AreEqual(_resolves, substitution.Resolves);
            Assert.AreEqual("x", SpriteName(_effect, 0));
            Assert.AreEqual(3, _effect.VisibleCount);
        }

        [UnityTest]
        public IEnumerator Changed_WhileDisabled_NoRefresh() {
            EffectText _effect = Build("<fake=x> hola");
            yield return null;
            _effect.enabled = false;
            int _resolves = substitution.Resolves;

            TextSubstitutions.NotifyChanged("fake");

            Assert.AreEqual(_resolves, substitution.Resolves);
        }
    }
}
