using System.IO;
using HarryTools.DomainReload;
using UnityEditor;
using UnityEngine;

namespace HarryTools.InputTool.Editor {
    /// <summary> Finds, or creates on demand, the project's <see cref="GameInputSettings"/> asset </summary>
    internal static class GameInputSettingsLocator {
        // ==================== VARIABLES ===================
        #region Private Variables
        private const string AssetFolder = "Assets/HarryTools/Input/Resources";
        private const string AssetPath = AssetFolder + "/" + GameInputSettings.ResourcesName + ".asset";
        #endregion

        /// <summary> When set, <see cref="Find"/> and <see cref="GetOrCreate"/> return it instead of touching the project </summary>
        [ClearOnReload] internal static GameInputSettings OverrideForTests;

        // ==================== METHODS ====================
        #region Methods
        /// <summary> The project's settings, or null when there is none. Never creates anything </summary>
        internal static GameInputSettings Find() {
            if (OverrideForTests != null) return OverrideForTests;

            GameInputSettings _atDefault = AssetDatabase.LoadAssetAtPath<GameInputSettings>(AssetPath);
            if (_atDefault != null) return _atDefault;

            foreach (string _guid in AssetDatabase.FindAssets("t:GameInputSettings")) {
                GameInputSettings _found = AssetDatabase.LoadAssetAtPath<GameInputSettings>(AssetDatabase.GUIDToAssetPath(_guid));
                if (_found != null) return _found;
            }
            return null;
        }

        /// <summary> The project's settings; when missing, creates them at the default path </summary>
        internal static GameInputSettings GetOrCreate() {
            GameInputSettings _existing = Find();
            if (_existing != null) return _existing;

            Directory.CreateDirectory(AssetFolder);
            GameInputSettings _created = ScriptableObject.CreateInstance<GameInputSettings>();
            AssetDatabase.CreateAsset(_created, AssetPath);
            AssetDatabase.SaveAssets();
            return _created;
        }
        #endregion
    }
}
