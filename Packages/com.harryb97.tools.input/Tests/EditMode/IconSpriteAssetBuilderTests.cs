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
            Assert.AreEqual("HarryInput_builder_set", _asset.name);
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
