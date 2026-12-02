#if HARRYTOOLS_INPUT_TEXTEFFECTS
using System.Collections.Generic;
using System.Reflection;
using HarryTools.TextEffects;
using HarryTools.TextEffects.Editor;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HarryTools.InputTool.Tests {
    public class TextEffectsValidatorTests {
        // ==================== VARIABLES ===================
        #region Private Variables
        private InputActionAsset asset;
        private GameInputSettings settings;
        private TextEffectsSettings textSettings;
        private InputTextSubstitution substitution;
        #endregion

        // ==================== SETUP ====================
        #region Setup
        [SetUp]
        public void SetUp() {
            textSettings = ScriptableObject.CreateInstance<TextEffectsSettings>();
            textSettings.hideFlags = HideFlags.HideAndDontSave;
            typeof(TextEffectsSettings).GetMethod("UseForTests", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, new object[] { textSettings });

            asset = ScriptableObject.CreateInstance<InputActionAsset>();
            asset.AddActionMap("Gameplay").AddAction("Jump", InputActionType.Button).AddBinding("<Keyboard>/space");
            settings = ScriptableObject.CreateInstance<GameInputSettings>();
            settings.Configure(asset, "Gameplay");
            GameInputSettings.Use(settings);
            // The shared instance, so the tag stays registered for the editor after the test
            substitution = InputTextSubstitution.Instance;
            TextSubstitutions.Register(substitution);
        }

        [TearDown]
        public void TearDown() {
            GameInputSettings.Use(null);
            Object.DestroyImmediate(settings);
            Object.DestroyImmediate(asset);
            typeof(TextEffectsSettings).GetMethod("ClearForTests", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, null);
            Object.DestroyImmediate(textSettings);
        }
        #endregion

        // ==================== TESTS ====================
        #region Tests
        [Test]
        public void Validator_UnknownAction_Warns() {
            List<TextIssue> _issues = new List<TextIssue>();
            TextValidator.ValidateText("a<input=Nope>b", textSettings, null, _issues);
            Assert.AreEqual(1, _issues.Count);
            Assert.AreEqual(IssueSeverity.Warning, _issues[0].Severity);
        }

        [Test]
        public void Validator_KnownAction_NoIssue() {
            List<TextIssue> _issues = new List<TextIssue>();
            TextValidator.ValidateText("a<input=Jump>b <input=Gameplay/Jump>", textSettings, null, _issues);
            Assert.AreEqual(0, _issues.Count);
        }
        #endregion
    }
}
#endif
