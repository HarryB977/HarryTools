using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace HarryTools.InputTool.Editor {
    /// <summary> Rebuilds the sprite asset of an icon set when the set or the texture of its sprites is imported </summary>
    internal sealed class IconSetPostprocessor : AssetPostprocessor {
        // ==================== VARIABLES ===================
        #region Private Variables
        private static bool scheduled;
        private static readonly HashSet<string> pendingPaths = new HashSet<string>();
        #endregion

        // ==================== POSTPROCESSOR ====================
        #region Postprocessor
        private static void OnPostprocessAllAssets(string[] _imported, string[] _deleted, string[] _moved, string[] _movedFrom) {
            foreach (string _path in _imported) {
                if (_path.EndsWith(".meta") || _path.StartsWith("ProjectSettings/")) continue;
                pendingPaths.Add(_path);
            }
            if (pendingPaths.Count == 0 || scheduled) return;

            scheduled = true;
            EditorApplication.delayCall += Process;
        }
        #endregion

        // ==================== PRIVATE ====================
        #region Private Methods
        private static void Process() {
            scheduled = false;
            List<string> _paths = new List<string>(pendingPaths);
            pendingPaths.Clear();
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) {
                foreach (string _path in _paths) pendingPaths.Add(_path);
                scheduled = true;
                EditorApplication.delayCall += Process;
                return;
            }

            string[] _guids = AssetDatabase.FindAssets("t:IconSet");
            if (_guids.Length == 0) return;

            foreach (string _guid in _guids) {
                string _setPath = AssetDatabase.GUIDToAssetPath(_guid);
                IconSet _set = AssetDatabase.LoadAssetAtPath<IconSet>(_setPath);
                if (_set == null || !IsAffected(_set, _setPath, _paths)) continue;
                if (IconSpriteAssetBuilder.IsUpToDate(_set)) continue;
                if (IconSpriteAssetBuilder.Textures(_set).Count == 0) continue;

                if (!IconSpriteAssetBuilder.Build(_set, out string _error)) {
                    Debug.LogWarning("Could not rebuild the sprite asset of '" + _set.name + "'. " + _error, _set);
                }
            }
        }

        private static bool IsAffected(IconSet _set, string _setPath, List<string> _importedPaths) {
            if (_importedPaths.Contains(_setPath)) return true;
            foreach (Texture _texture in IconSpriteAssetBuilder.Textures(_set)) {
                if (_texture != null && _importedPaths.Contains(AssetDatabase.GetAssetPath(_texture))) return true;
            }
            return false;
        }
        #endregion
    }
}
