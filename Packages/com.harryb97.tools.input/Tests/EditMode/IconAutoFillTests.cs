using HarryTools.InputTool.Editor;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace HarryTools.InputTool.Tests {
    public class IconAutoFillTests {
        // ==================== VARIABLES ===================
        #region Private Variables
        private List<Sprite> sheet;
        private IconSet set;
        #endregion

        [OneTimeSetUp]
        public void OneTimeSetUp() {
            sheet = IconTestSheet.Create("autofill", "keyboard_space", "keyboard_w", "xbox_button_a", "playstation_button_cross", "mouse_left");
        }

        [OneTimeTearDown]
        public void OneTimeTearDown() {
            IconTestSheet.Cleanup();
        }

        [SetUp]
        public void SetUp() {
            set = ScriptableObject.CreateInstance<IconSet>();
        }

        [TearDown]
        public void TearDown() {
            Object.DestroyImmediate(set);
        }

        // ==================== TESTS ====================
        #region Tests
        [Test]
        public void AutoFill_Kenney_Keyboard() {
            set.Configure(DeviceKind.KeyboardMouse);
            int _filled = IconAutoFill.Fill(set, sheet, IconAutoFill.DefaultPrefixes(DeviceKind.KeyboardMouse));

            Assert.AreEqual(3, _filled);
            Assert.AreEqual("keyboard_space", Get("<Keyboard>/space").name);
            Assert.AreEqual("keyboard_w", Get("<Keyboard>/w").name);
            Assert.AreEqual("mouse_left", Get("<Mouse>/leftButton").name);
            Assert.IsNull(Get("<Mouse>/rightButton"));
        }

        [Test]
        public void AutoFill_Xbox_DisplayName() {
            set.Configure(DeviceKind.Xbox);
            IconAutoFill.Fill(set, sheet, IconAutoFill.DefaultPrefixes(DeviceKind.Xbox));
            Assert.AreEqual("xbox_button_a", Get("<Gamepad>/buttonSouth").name);
        }

        [Test]
        public void AutoFill_PlayStation_DisplayName() {
            set.Configure(DeviceKind.PlayStation);
            IconAutoFill.Fill(set, sheet, IconAutoFill.DefaultPrefixes(DeviceKind.PlayStation));
            Assert.AreEqual("playstation_button_cross", Get("<Gamepad>/buttonSouth").name);
        }

        [Test]
        public void AutoFill_KeepsExisting() {
            set.Configure(DeviceKind.KeyboardMouse);
            Sprite _other = IconTestSheet.Find(sheet, "keyboard_w");
            set.SetEntry("<Keyboard>/space", _other, null);

            IconAutoFill.Fill(set, sheet, IconAutoFill.DefaultPrefixes(DeviceKind.KeyboardMouse));
            Assert.AreSame(_other, Get("<Keyboard>/space"));
        }

        [Test]
        public void AutoFill_LongestPrefixWins() {
            List<Sprite> _two = IconTestSheet.Create("autofill_longest", "a", "xbox_a");
            set.Configure(DeviceKind.Xbox);
            IconAutoFill.Fill(set, _two, new[] { "", "xbox_" });
            Assert.AreEqual("xbox_a", Get("<Gamepad>/buttonSouth").name);
        }
        #endregion

        // ==================== PRIVATE ====================
        #region Private Methods
        private Sprite Get(string _path) {
            set.TryGetSprite(_path, out Sprite _sprite);
            return _sprite;
        }
        #endregion
    }
}
