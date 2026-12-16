using System.Collections.Generic;
using HarryTools.InputTool.Editor;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HarryTools.InputTool.Tests {
    public class MapNameDrawerTests {
        // ==================== VARIABLES ===================
        private InputActionAsset asset;
        private readonly List<string> values = new List<string>();
        private readonly List<string> names = new List<string>();

        [SetUp]
        public void SetUp() {
            values.Clear();
            names.Clear();
            asset = ScriptableObject.CreateInstance<InputActionAsset>();
            asset.AddActionMap("First");
            asset.AddActionMap("Second");
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(asset);

        // ==================== TESTS ====================
        [Test]
        public void Options_SelectTheCurrentMap() {
            MapNameDrawer.BuildOptions(asset, null, "Second", values, names, out int _index);
            CollectionAssert.AreEqual(new[] { "First", "Second" }, names);
            Assert.AreEqual(1, _index);
        }

        [Test]
        public void EmptyLabel_AddsAnEmptyEntry() {
            MapNameDrawer.BuildOptions(asset, "Default", "", values, names, out int _index);
            CollectionAssert.AreEqual(new[] { "Default", "First", "Second" }, names);
            Assert.AreEqual(0, _index);
            Assert.AreEqual("", values[0]);
        }

        [Test]
        public void UnknownMap_IsShownAsMissing_AndKeepsTheValue() {
            MapNameDrawer.BuildOptions(asset, null, "Gone", values, names, out int _index);
            Assert.AreEqual("Gone (missing)", names[_index]);
            Assert.IsNull(values[_index]);
        }
    }
}
