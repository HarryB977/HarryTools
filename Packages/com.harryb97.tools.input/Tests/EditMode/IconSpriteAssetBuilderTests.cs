using HarryTools.InputTool.Editor;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace HarryTools.InputTool.Tests {
    public class IconSpriteAssetBuilderTests {
        // ==================== VARIABLES ===================
        #region Private Variables
        private const string SetPath = IconTestSheet.Folder + "/builder_set.asset";

        private List<Sprite> sheet;
        private List<Sprite> otherSheet;
        private IconSet set;
        #endregion

        [OneTimeSetUp]
        public void OneTimeSetUp() {
            sheet = IconTestSheet.Create("builder", "keyboard_space", "keyboard_w", "mouse_left", "unknown");
            otherSheet = IconTestSheet.Create("builder_other", "stray");
        }

        [OneTimeTearDown]
        public void OneTimeTearDown() {
            IconTestSheet.Cleanup();
        }

        [SetUp]
        public void SetUp() {
            set = ScriptableObject.CreateInstance<IconSet>();
            set.Configure(DeviceKind.KeyboardMouse, IconTestSheet.Find(sheet, "unknown"));
            set.SetEntry("<Keyboard>/space", IconTestSheet.Find(sheet, "keyboard_space"), null);
            set.SetEntry("<Keyboard>/w", IconTestSheet.Find(sheet, "keyboard_w"), null);
            set.SetEntry("<Keyboard>/a", null, null);
            AssetDatabase.CreateAsset(set, SetPath);
        }

        [TearDown]
        public void TearDown() {
            AssetDatabase.DeleteAsset(SetPath);
        }

        // ==================== TESTS ====================
        #region Tests
        [Test]
        public void Build_CreatesGlyphsAndFallback() {
            Assert.IsTrue(IconSpriteAssetBuilder.Build(set, out string _error), _error);

            TMP_SpriteAsset _asset = set.SpriteAsset;
            Assert.IsNotNull(_asset);
            StringAssert.StartsWith("HarryInput_builder_set_", _asset.name);
            Assert.AreEqual(IconSpriteAssetBuilder.ExpectedName(set), _asset.name);
            string _guid = AssetDatabase.AssetPathToGUID(SetPath);
            StringAssert.EndsWith(_guid.Substring(0, 8), _asset.name);
            Assert.IsTrue(AssetDatabase.IsSubAsset(_asset));
            Assert.IsNotNull(_asset.material);
            Assert.AreEqual("TextMeshPro/Sprite", _asset.material.shader.name);
            Assert.IsTrue(AssetDatabase.IsSubAsset(_asset.material));
            Assert.AreSame(IconTestSheet.Find(sheet, "keyboard_w").texture, _asset.spriteSheet);

            var _names = _asset.spriteCharacterTable.Select(_c => _c.name).ToList();
            CollectionAssert.AreEquivalent(new[] { "Keyboard_space", "Keyboard_w", GlyphNames.Fallback }, _names);
            Assert.GreaterOrEqual(_asset.GetSpriteIndexFromName("Keyboard_space"), 0);
            Assert.GreaterOrEqual(_asset.GetSpriteIndexFromName(GlyphNames.Fallback), 0);
        }

        [Test]
        public void Build_GlyphMetrics_DoNotDependOnThePivot() {
            Assert.IsTrue(IconSpriteAssetBuilder.Build(set, out string _error), _error);

            foreach (TMP_SpriteCharacter _character in set.SpriteAsset.spriteCharacterTable) {
                UnityEngine.TextCore.GlyphMetrics _metrics = _character.glyph.metrics;
                Assert.AreEqual(0f, _metrics.horizontalBearingX, 0.0001f, _character.name);
                Assert.AreEqual(_metrics.height * 0.8f, _metrics.horizontalBearingY, 0.0001f, _character.name);
                Assert.AreEqual(_metrics.width, _metrics.horizontalAdvance, 0.0001f, _character.name);
            }
        }

        [Test]
        public void IsUpToDate_AssetWithOldMetrics_IsFalseUntilRebuilt() {
            Assert.IsTrue(IconSpriteAssetBuilder.Build(set, out string _error), _error);
            TMP_SpriteGlyph _glyph = set.SpriteAsset.spriteGlyphTable[0];
            _glyph.metrics = new UnityEngine.TextCore.GlyphMetrics(_glyph.metrics.width, _glyph.metrics.height, -4f, 4f, _glyph.metrics.width);
            Assert.IsFalse(IconSpriteAssetBuilder.IsUpToDate(set));

            Assert.IsTrue(IconSpriteAssetBuilder.Build(set, out _error), _error);
            Assert.IsTrue(IconSpriteAssetBuilder.IsUpToDate(set));
            Assert.AreEqual(0f, set.SpriteAsset.spriteGlyphTable[0].metrics.horizontalBearingX, 0.0001f);
        }

        private static void Reimport(TextureImporter _importer, string _path) {
            EditorUtility.SetDirty(_importer);
            _importer.SaveAndReimport();
            AssetDatabase.ImportAsset(_path, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
        }

        [Test]
        public void Build_NoFallback_FailsWithMessage() {
            set.Configure(DeviceKind.KeyboardMouse, null);

            Assert.IsFalse(IconSpriteAssetBuilder.Build(set, out string _error));
            StringAssert.Contains("needs a Fallback sprite", _error);
            Assert.IsNull(set.SpriteAsset);
        }

        [Test]
        public void IsUpToDate_AfterReslice_FalseUntilRebuilt() {
            Assert.IsTrue(IconSpriteAssetBuilder.Build(set, out string _error), _error);
            Assert.IsTrue(IconSpriteAssetBuilder.IsUpToDate(set));

            string _path = AssetDatabase.GetAssetPath(IconTestSheet.Find(sheet, "keyboard_w").texture);
            TextureImporter _importer = (TextureImporter)AssetImporter.GetAtPath(_path);
#pragma warning disable 618
            SpriteMetaData[] _meta = _importer.spritesheet;
            SpriteMetaData[] _original = (SpriteMetaData[])_meta.Clone();
            try {
                for (int i = 0; i < _meta.Length; i++) {
                    if (_meta[i].name == "keyboard_w") _meta[i].rect = new Rect(_meta[i].rect.x, 0, 4, 8);
                }
                _importer.spritesheet = _meta;
                Reimport(_importer, _path);
                sheet = IconTestSheet.Load(_path);
                set.SetEntry("<Keyboard>/w", IconTestSheet.Find(sheet, "keyboard_w"), null);
                set.Configure(DeviceKind.KeyboardMouse, IconTestSheet.Find(sheet, "unknown"));
                set.SetEntry("<Keyboard>/space", IconTestSheet.Find(sheet, "keyboard_space"), null);

                Assert.IsFalse(IconSpriteAssetBuilder.IsUpToDate(set));
                Assert.IsTrue(IconSpriteAssetBuilder.Build(set, out _error), _error);
                Assert.IsTrue(IconSpriteAssetBuilder.IsUpToDate(set));
                TMP_SpriteCharacter _glyph = set.SpriteAsset.spriteCharacterTable.First(_c => _c.name == "Keyboard_w");
                Assert.AreEqual(4, _glyph.glyph.glyphRect.width);
            } finally {
                _importer.spritesheet = _original;
                Reimport(_importer, _path);
                sheet = IconTestSheet.Load(_path);
            }
#pragma warning restore 618
        }

        [Test]
        public void Build_MixedTextures_FailsWithNames() {
            set.SetEntry("<Keyboard>/a", IconTestSheet.Find(otherSheet, "stray"), null);

            Assert.IsFalse(IconSpriteAssetBuilder.Build(set, out string _error));
            StringAssert.Contains("stray", _error);
            Assert.IsNull(set.SpriteAsset);
        }

        [Test]
        public void Build_Twice_UpdatesSameSubasset() {
            Assert.IsTrue(IconSpriteAssetBuilder.Build(set, out string _error), _error);
            TMP_SpriteAsset _first = set.SpriteAsset;
            Material _material = _first.material;

            set.SetEntry("<Keyboard>/a", IconTestSheet.Find(sheet, "mouse_left"), null);
            Assert.IsTrue(IconSpriteAssetBuilder.Build(set, out _error), _error);

            Assert.AreSame(_first, set.SpriteAsset);
            Assert.AreSame(_material, set.SpriteAsset.material);
            Assert.AreEqual(4, set.SpriteAsset.spriteCharacterTable.Count);
            Assert.AreEqual(1, AssetDatabase.LoadAllAssetsAtPath(SetPath).OfType<TMP_SpriteAsset>().Count());
            Assert.IsTrue(IconSpriteAssetBuilder.IsUpToDate(set));
        }
        #endregion
    }
}
