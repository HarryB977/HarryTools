using HarryTools.Audio.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HarryTools.Audio.Tests {
    public class AudioSettingsLocationTests {
        // ==================== VARIABLES ===================
        private const string Folder = "Assets/HarryToolsAudioTests_Temp";
        private const string CurrentName = "AudioSettingsLocationTest";
        private const string LegacyName = "Legacy/AudioSettingsLocationTest";
        private const string CurrentPath = Folder + "/Current/Resources/" + CurrentName + ".asset";
        private const string LegacyPath = Folder + "/Resources/" + LegacyName + ".asset";

        // ==================== SETUP ===================
        [SetUp]
        public void SetUp() {
            DeleteFolder();
            AssetDatabase.CreateFolder("Assets", "HarryToolsAudioTests_Temp");
            AssetDatabase.CreateFolder(Folder, "Resources");
            AssetDatabase.CreateFolder(Folder + "/Resources", "Legacy");
        }

        [TearDown]
        public void TearDown() => DeleteFolder();

        private static void DeleteFolder() {
            if (AssetDatabase.IsValidFolder(Folder)) AssetDatabase.DeleteAsset(Folder);
            AssetDatabase.Refresh();
        }

        private static void Create(string _path, int _maxVoices) {
            var _settings = ScriptableObject.CreateInstance<AudioProjectSettings>();
            _settings.MaxVoices = _maxVoices;
            AssetDatabase.CreateAsset(_settings, _path);
        }

        private static void CreateCurrent(int _maxVoices) {
            AssetDatabase.CreateFolder(Folder, "Current");
            AssetDatabase.CreateFolder(Folder + "/Current", "Resources");
            Create(CurrentPath, _maxVoices);
        }

        // ==================== TESTS ===================
        [Test]
        public void SettingsPath_IsLoadableByResourcesName() {
            StringAssert.EndsWith("/Resources/" + AudioProjectSettings.ResourcesName + ".asset", AudioSettingsProvider.SettingsPath);
            StringAssert.EndsWith("/Resources/" + AudioProjectSettings.LegacyResourcesName + ".asset", AudioSettingsProvider.LegacySettingsPath);
        }

        [Test]
        public void Load_FallsBackToLegacy() {
            Create(LegacyPath, 7);
            Assert.AreEqual(7, AudioProjectSettings.Load(CurrentName, LegacyName).MaxVoices);
        }

        [Test]
        public void Load_PrefersCurrent() {
            Create(LegacyPath, 7);
            CreateCurrent(9);
            Assert.AreEqual(9, AudioProjectSettings.Load(CurrentName, LegacyName).MaxVoices);
        }

        [Test]
        public void Move_KeepsGuidAndValues() {
            Create(LegacyPath, 7);
            string _guid = AssetDatabase.AssetPathToGUID(LegacyPath);
            Assert.IsTrue(AudioSettingsProvider.MoveSettings(LegacyPath, CurrentPath));
            Assert.AreEqual(_guid, AssetDatabase.AssetPathToGUID(CurrentPath));
            Assert.IsNull(AssetDatabase.LoadAssetAtPath<AudioProjectSettings>(LegacyPath));
            Assert.AreEqual(7, AudioProjectSettings.Load(CurrentName, LegacyName).MaxVoices);
        }

        [Test]
        public void Move_DoesNotOverwriteDestination() {
            Create(LegacyPath, 7);
            CreateCurrent(9);
            Assert.IsFalse(AudioSettingsProvider.MoveSettings(LegacyPath, CurrentPath));
            Assert.AreEqual(9, AssetDatabase.LoadAssetAtPath<AudioProjectSettings>(CurrentPath).MaxVoices);
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<AudioProjectSettings>(LegacyPath));
        }

        [Test]
        public void Move_WithoutAsset_DoesNothing() {
            Assert.IsFalse(AudioSettingsProvider.MoveSettings(LegacyPath, CurrentPath));
            Assert.IsFalse(AssetDatabase.IsValidFolder(Folder + "/Current"));
        }
    }
}
