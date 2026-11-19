using NUnit.Framework;
using UnityEngine;

namespace HarryTools.InputTool.Tests {
    public class InputSettingsTests {
        // ==================== VARIABLES ===================
        #region Private Variables
        private InputSettings settings;
        #endregion

        [SetUp]
        public void SetUp() {
            settings = ScriptableObject.CreateInstance<InputSettings>();
        }

        [TearDown]
        public void TearDown() {
            InputSettings.Use(null);
            Object.DestroyImmediate(settings);
        }

        // ==================== TESTS ====================
        #region Tests
        [Test]
        public void Defaults_MatchSpec() {
            Assert.AreEqual("<Keyboard>/escape", settings.CancelRebindPath);
            Assert.AreEqual(10f, settings.MouseSwitchThreshold);
            Assert.AreEqual(0.3f, settings.StickDeadzone);
            Assert.IsTrue(settings.ManageSelection);
            Assert.IsNull(settings.Actions);
            Assert.AreEqual(0, settings.AlwaysActiveMaps.Count);
            Assert.AreEqual(0, settings.CursorModes.Count);
            Assert.AreEqual(0, settings.LookActions.Count);
        }

        [Test]
        public void Use_OverridesCurrent_AndNullGoesBack() {
            InputSettings.Use(settings);
            Assert.AreSame(settings, InputSettings.Current);
            InputSettings.Use(null);
            Assert.AreNotSame(settings, InputSettings.Current);
        }

        [Test]
        public void ResourcesName_IsInputSettings() {
            Assert.AreEqual("InputSettings", InputSettings.ResourcesName);
        }

        [Test]
        public void MapCursorMode_HoldsMapAndMode() {
            MapCursorMode _entry = new MapCursorMode { map = "UI", mode = CursorMode.Confined };
            Assert.AreEqual("UI", _entry.map);
            Assert.AreEqual(CursorMode.Confined, _entry.mode);
        }
        #endregion
    }
}
