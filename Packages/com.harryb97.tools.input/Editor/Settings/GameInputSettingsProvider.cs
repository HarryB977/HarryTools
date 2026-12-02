using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace HarryTools.InputTool.Editor {
    /// <summary> Project Settings page for the input settings. Creates the settings asset on first open </summary>
    internal static class GameInputSettingsProvider {
        // ==================== VARIABLES ===================
        #region Private Variables
        private const string SettingsPath = "Project/HarryTools/Input";

        private static UnityEditor.Editor cachedEditor;
        #endregion

        // ==================== PROVIDER ====================
        #region Provider
        [SettingsProvider]
        private static SettingsProvider Create() {
            return new SettingsProvider(SettingsPath, SettingsScope.Project) {
                label = "Input",
                keywords = new HashSet<string> { "input", "action", "map", "rebind", "device", "gamepad", "cursor" },
                guiHandler = _ => Draw(),
                deactivateHandler = () => {
                    if (cachedEditor != null) Object.DestroyImmediate(cachedEditor);
                    cachedEditor = null;
                }
            };
        }

        [MenuItem("Tools/HarryTools/Input/Open Settings")]
        private static void OpenSettings() {
            SettingsService.OpenProjectSettings(SettingsPath);
        }
        #endregion

        // ==================== PRIVATE ====================
        #region Private Methods
        private static void Draw() {
            if (EditorApplication.isPlayingOrWillChangePlaymode && GameInputSettingsLocator.Find() == null) {
                EditorGUILayout.HelpBox("The settings asset is created when this page is opened outside Play mode.", MessageType.Info);
                return;
            }

            GameInputSettings _settings = GameInputSettingsLocator.GetOrCreate();
            UnityEditor.Editor.CreateCachedEditor(_settings, null, ref cachedEditor);
            cachedEditor.OnInspectorGUI();
        }
        #endregion
    }
}
