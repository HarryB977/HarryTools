using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using HarryTools.TextEffects.Editor;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HarryTools.TextEffects.Tests {
    public class TextSubstitutionTests {
        // ==================== VARIABLES ===================
        #region Private Variables
        private const string BadMessage = "Fake argument 'bad' is not valid.";

        private sealed class FakeSubstitution : ITextSubstitution {
            public string Name = "fake";
            public string TagName => Name;

            public bool TryResolve(string _argument, out string _tmpMarkup) {
                if (_argument == "bad") {
                    _tmpMarkup = null;
                    return false;
                }
                _tmpMarkup = "<sprite name=\"" + _argument + "\">";
                return true;
            }

            public bool Validate(string _argument, out string _message) {
                _message = _argument == "bad" ? BadMessage : null;
                return _argument != "bad";
            }
        }

        private FakeSubstitution fake;
        private TextEffectsSettings settings;
        #endregion

        // ==================== SETUP ===================
        [SetUp]
        public void SetUp() {
            settings = ScriptableObject.CreateInstance<TextEffectsSettings>();
            settings.hideFlags = HideFlags.HideAndDontSave;
            TextEffectsSettings.UseForTests(settings);
            fake = new FakeSubstitution();
            TextSubstitutions.Register(fake);
        }

        [TearDown]
        public void TearDown() {
            TextSubstitutions.Unregister(fake);
            TextEffectsSettings.ClearForTests();
            UnityEngine.Object.DestroyImmediate(settings);
        }

        // ==================== TESTS ===================
        #region Parser
        [Test]
        public void Peek_WithoutSettings_ReturnsNullAndDoesNotWarn() {
            TextEffectsSettings.ClearForTests();
            TextEffectsSettings _peeked = TextEffectsSettings.Peek(() => null);
            Assert.IsNull(_peeked);
            // Peek must not have installed the empty fallback either
            Assert.IsNull(TextEffectsSettings.Peek(() => null));
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void Register_WithoutSettingsInUse_DoesNotWarnAboutMissingSettings() {
            TextEffectsSettings.ClearForTests();
            FakeSubstitution _other = new FakeSubstitution { Name = "peekfake" };
            TextSubstitutions.Register(_other);
            TextSubstitutions.Unregister(_other);
            // The project may have a settings asset; what matters is that no "No TextEffectsSettings" warning was logged by Register
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void Substitution_ReplacedInTmpText() {
            ParsedText result = TextParser.Parse("a<fake=x>b", settings);
            Assert.AreEqual("a<sprite name=\"x\">b", result.TmpText);
            Assert.AreEqual("a<fake=x>b", result.Source);
            CollectionAssert.AreEqual(new[] { "fake" }, result.SubstitutionTags);
            Assert.AreEqual(0, result.Issues.Count);
        }

        [Test]
        public void Substitution_Unresolved_WarningRemoved() {
            ParsedText result = TextParser.Parse("a<fake=bad>b", settings);
            Assert.AreEqual("ab", result.TmpText);
            Assert.AreEqual(1, result.Issues.Count);
            Assert.AreEqual(IssueSeverity.Warning, result.Issues[0].Severity);
            Assert.AreEqual(1, result.Issues[0].Position);
            CollectionAssert.AreEqual(new[] { "fake" }, result.SubstitutionTags);
        }

        [Test]
        public void Substitution_InsideNoParse_Untouched() {
            ParsedText result = TextParser.Parse("<noparse><fake=x></noparse>", settings);
            Assert.AreEqual("<noparse><fake=x></noparse>", result.TmpText);
            Assert.AreEqual(0, result.SubstitutionTags.Count);
        }

        [Test]
        public void Substitution_CommandsAfterKeepOrder() {
            ParsedText result = TextParser.Parse("<fake=x><pause=1>a", settings);
            string markup = "<sprite name=\"x\">";
            Assert.AreEqual(markup + "a", result.TmpText);
            Assert.AreEqual(1, result.Commands.Count);
            Assert.AreEqual(TextCommandType.Pause, result.Commands[0].Type);
            Assert.AreEqual(markup.Length, result.Commands[0].SourceIndex);
        }

        [Test]
        public void Substitution_TagNameIgnoresCase_ListedOnce() {
            ParsedText result = TextParser.Parse("<FAKE=x>a<fake=y>", settings);
            Assert.AreEqual("<sprite name=\"x\">a<sprite name=\"y\">", result.TmpText);
            Assert.AreEqual(1, result.SubstitutionTags.Count);
        }

        [Test]
        public void Substitution_Unregistered_LeftForTmp() {
            TextSubstitutions.Unregister(fake);
            ParsedText result = TextParser.Parse("a<fake=x>b", settings);
            Assert.AreEqual("a<fake=x>b", result.TmpText);
            Assert.AreEqual(0, result.SubstitutionTags.Count);
        }
        #endregion

        #region Registry
        [Test]
        public void Register_ReservedName_Warns() {
            FakeSubstitution reserved = new FakeSubstitution { Name = "pause" };
            LogAssert.Expect(LogType.Warning, new Regex("pause"));
            TextSubstitutions.Register(reserved);
            Assert.IsFalse(TextSubstitutions.TryGet("pause", out _));
            ParsedText result = TextParser.Parse("<pause=1>a", settings);
            Assert.AreEqual(1, result.Commands.Count);
        }

        [Test]
        public void TryGet_IgnoresCase() {
            Assert.IsTrue(TextSubstitutions.TryGet("FaKe", out ITextSubstitution found));
            Assert.AreSame(fake, found);
        }

        [Test]
        public void ClearRegistry_KeepsIgnoringCase() {
            TextSubstitutions.ClearRegistry();
            Assert.IsFalse(TextSubstitutions.TryGet("fake", out _));
            TextSubstitutions.Register(fake);
            Assert.IsTrue(TextSubstitutions.TryGet("FaKe", out ITextSubstitution found));
            Assert.AreSame(fake, found);
        }

        [Test]
        public void NotifyChanged_RaisesChanged() {
            List<string> received = new List<string>();
            Action<string> handler = _tag => received.Add(_tag);
            TextSubstitutions.Changed += handler;
            try {
                TextSubstitutions.NotifyChanged("fake");
            } finally {
                TextSubstitutions.Changed -= handler;
            }
            CollectionAssert.AreEqual(new[] { "fake" }, received);
        }
        #endregion

        #region Typewriter
        [Test]
        public void TypewriterReload_KeepsProgress() {
            ParsedText parsed = TextParser.Parse("a<event=one>b<event=two>cd", settings);
            Typewriter typewriter = new Typewriter { CharactersPerSecond = 10f };
            typewriter.Load(parsed, new[] { 0, 1, 2, 3 }, 4);
            typewriter.Start();
            // 0.25 s at 10 characters per second shows three characters and leaves 0.05 s pending
            typewriter.Tick(0.25f, null);
            Assert.AreEqual(3, typewriter.VisibleCount);
            Assert.AreEqual(2, typewriter.NextEventOrdinal);

            // Same characters and commands at other TextMeshPro positions, as after a longer substitution markup
            typewriter.Reload(parsed, new[] { 10, 11, 12, 13 }, 4);
            Assert.AreEqual(3, typewriter.VisibleCount);
            Assert.AreEqual(TypewriterStatus.Typing, typewriter.Status);
            Assert.AreEqual(2, typewriter.NextEventOrdinal);

            typewriter.Tick(0.05f, null);
            Assert.AreEqual(4, typewriter.VisibleCount);
            Assert.AreEqual(2, typewriter.NextEventOrdinal);
        }
        #endregion

        #region Validator
        [Test]
        public void Validator_UsesValidate() {
            List<TextIssue> issues = new List<TextIssue>();
            TextValidator.ValidateText("a<fake=bad>b", settings, null, issues);
            Assert.AreEqual(1, issues.Count);
            Assert.AreEqual(IssueSeverity.Warning, issues[0].Severity);
            StringAssert.Contains(BadMessage, issues[0].Message);
        }

        [Test]
        public void Validator_ValidArgument_NoIssue() {
            List<TextIssue> issues = new List<TextIssue>();
            TextValidator.ValidateText("a<fake=x>b", settings, null, issues);
            Assert.AreEqual(0, issues.Count);
        }
        #endregion
    }
}
