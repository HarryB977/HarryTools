using HarryTools.InputTool.Editor;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace HarryTools.InputTool.Tests {
    public class IconSetTests {
        // ==================== TESTS ====================
        #region Glyph Names
        [Test]
        public void GlyphName_Keyboard() {
            Assert.AreEqual("Keyboard_space", GlyphNames.For("<Keyboard>/space"));
            Assert.AreEqual("fallback", GlyphNames.Fallback);
        }

        [Test]
        public void GlyphName_GamepadDpadUp() {
            Assert.AreEqual("Gamepad_dpad_up", GlyphNames.For("<Gamepad>/dpad/up"));
        }
        #endregion

        #region Controls
        [Test]
        public void Controls_Keyboard_ContainsSpaceAndMouse() {
            var _controls = IconSetControls.For(DeviceKind.KeyboardMouse);
            CollectionAssert.Contains(_controls, "<Keyboard>/space");
            CollectionAssert.Contains(_controls, "<Keyboard>/w");
            CollectionAssert.Contains(_controls, "<Mouse>/leftButton");
            CollectionAssert.Contains(_controls, "<Mouse>/delta");
            Assert.AreEqual(_controls.Count, _controls.Distinct().Count());
        }

        [Test]
        public void Controls_Gamepad_EqualsGenericList() {
            var _expected = GamepadControls.Generic.Select(_c => "<Gamepad>/" + _c).ToList();
            foreach (DeviceKind _kind in new[] { DeviceKind.Xbox, DeviceKind.PlayStation, DeviceKind.Generic }) {
                CollectionAssert.AreEqual(_expected, IconSetControls.For(_kind).ToList());
            }
        }
        #endregion

        #region Lookups
        [Test]
        public void Lookups_ReturnSpriteAndDisplayName() {
            IconSet _set = ScriptableObject.CreateInstance<IconSet>();
            Texture2D _texture = new Texture2D(4, 4);
            Sprite _sprite = Sprite.Create(_texture, new Rect(0, 0, 4, 4), Vector2.one * 0.5f);
            try {
                _set.SetEntry("<Keyboard>/space", _sprite, "Space Bar");
                _set.SetEntry("<Keyboard>/w", null, null);

                Assert.IsTrue(_set.TryGetSprite("<Keyboard>/space", out Sprite _found));
                Assert.AreSame(_sprite, _found);
                Assert.IsTrue(_set.HasGlyph("<Keyboard>/space"));
                Assert.AreEqual("Space Bar", _set.GetDisplayName("<Keyboard>/space"));

                Assert.IsFalse(_set.TryGetSprite("<Keyboard>/w", out _));
                Assert.IsFalse(_set.HasGlyph("<Keyboard>/w"));
                Assert.IsNull(_set.GetDisplayName("<Keyboard>/w"));
                Assert.IsFalse(_set.HasGlyph("<Keyboard>/missing"));
            } finally {
                Object.DestroyImmediate(_sprite);
                Object.DestroyImmediate(_texture);
                Object.DestroyImmediate(_set);
            }
        }
        #endregion
    }
}
