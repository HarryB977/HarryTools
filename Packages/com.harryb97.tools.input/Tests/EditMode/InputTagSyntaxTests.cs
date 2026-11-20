using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HarryTools.InputTool.Tests {
    public class InputTagSyntaxTests {
        // ==================== VARIABLES ===================
        #region Private Variables
        private InputActionAsset asset;
        #endregion

        [SetUp]
        public void SetUp() {
            asset = ScriptableObject.CreateInstance<InputActionAsset>();
            InputActionMap _gameplay = asset.AddActionMap("Gameplay");
            _gameplay.AddAction("Jump", InputActionType.Button);
            _gameplay.AddAction("Shared", InputActionType.Button);
            InputActionMap _ui = asset.AddActionMap("UI");
            _ui.AddAction("Shared", InputActionType.Button);
        }

        [TearDown]
        public void TearDown() {
            Object.DestroyImmediate(asset);
        }

        // ==================== TESTS ====================
        #region Parse
        [Test]
        public void Syntax_ActionOnly() {
            Assert.IsTrue(InputTagSyntax.TryParse("Jump", out string _map, out string _action, out string _part));
            Assert.IsNull(_map);
            Assert.AreEqual("Jump", _action);
            Assert.IsNull(_part);
        }

        [Test]
        public void Syntax_MapAction() {
            Assert.IsTrue(InputTagSyntax.TryParse("Gameplay/Jump", out string _map, out string _action, out string _part));
            Assert.AreEqual("Gameplay", _map);
            Assert.AreEqual("Jump", _action);
            Assert.IsNull(_part);
        }

        [Test]
        public void Syntax_WithPart() {
            Assert.IsTrue(InputTagSyntax.TryParse("Gameplay/Move:up", out string _map, out string _action, out string _part));
            Assert.AreEqual("Gameplay", _map);
            Assert.AreEqual("Move", _action);
            Assert.AreEqual("up", _part);
        }

        [TestCase("")]
        [TestCase("a/b/c")]
        [TestCase("a:")]
        [TestCase(null)]
        public void Syntax_Invalid(string _argument) {
            Assert.IsFalse(InputTagSyntax.TryParse(_argument, out _, out _, out _));
        }
        #endregion

        #region Find
        [Test]
        public void Find_ByActionAndMapAction() {
            Assert.IsTrue(InputTagSyntax.TryFind(asset, "Jump", out InputAction _a, out _, out string _warning));
            Assert.AreEqual("Jump", _a.name);
            Assert.IsNull(_warning);
            Assert.IsTrue(InputTagSyntax.TryFind(asset, "UI/Shared", out InputAction _b, out _, out _));
            Assert.AreEqual("UI", _b.actionMap.name);
        }

        [Test]
        public void Find_Ambiguous_FirstAndWarning() {
            Assert.IsTrue(InputTagSyntax.TryFind(asset, "Shared", out InputAction _action, out _, out string _warning));
            Assert.AreEqual("Gameplay", _action.actionMap.name);
            Assert.IsNotEmpty(_warning);
        }

        [Test]
        public void Find_Missing_False() {
            Assert.IsFalse(InputTagSyntax.TryFind(asset, "Nope", out InputAction _action, out _, out string _warning));
            Assert.IsNull(_action);
            Assert.IsNotEmpty(_warning);
        }
        #endregion
    }
}
