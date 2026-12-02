using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace HarryTools.InputTool.Editor {
    /// <summary> Inspector of an icon set: the controls table, the fallback sprite, Auto-fill and Rebuild </summary>
    [CustomEditor(typeof(IconSet))]
    internal sealed class IconSetEditor : UnityEditor.Editor {
        // ==================== VARIABLES ===================
        #region Private Variables
        private Texture2D sheet;
        private string filter = string.Empty;
        private bool showPrefixes;
        private string message;
        private MessageType messageType = MessageType.None;
        private List<string> prefixes;
        private DeviceKind prefixesKind;
        private SerializedProperty kindProperty;
        private SerializedProperty fallbackProperty;
        private SerializedProperty entriesProperty;
        private SerializedProperty spriteAssetProperty;
        #endregion

        // ==================== UNITY ====================
        #region Unity
        private void OnEnable() {
            kindProperty = serializedObject.FindProperty("kind");
            fallbackProperty = serializedObject.FindProperty("fallback");
            entriesProperty = serializedObject.FindProperty("entries");
            spriteAssetProperty = serializedObject.FindProperty("spriteAsset");
            EnsureRows();
        }

        public override void OnInspectorGUI() {
            serializedObject.Update();
            IconSet _set = (IconSet)target;

            EditorGUI.BeginChangeCheck();
            EditorGUI.BeginChangeCheck();
            EditorGUILayout.PropertyField(kindProperty);
            EditorGUILayout.PropertyField(fallbackProperty);
            if (fallbackProperty.objectReferenceValue == null) {
                EditorGUILayout.HelpBox("Icon Set '" + _set.name + "' needs a Fallback sprite", MessageType.Error);
            }
            bool _kindChanged = EditorGUI.EndChangeCheck();
            using (new EditorGUI.DisabledScope(true)) EditorGUILayout.PropertyField(spriteAssetProperty);
            serializedObject.ApplyModifiedProperties();
            if (_kindChanged) EnsureRows();

            EditorGUILayout.Space();
            sheet = (Texture2D)EditorGUILayout.ObjectField(new GUIContent("Sprite Sheet", "Sliced sprite sheet read by Auto-fill. It is not stored in the icon set"), sheet, typeof(Texture2D), false);
            DrawPrefixes(_set);

            using (new EditorGUILayout.HorizontalScope()) {
                using (new EditorGUI.DisabledScope(sheet == null)) {
                    if (GUILayout.Button("Auto-fill")) AutoFill(_set);
                }
                if (GUILayout.Button("Rebuild")) Rebuild(_set);
            }
            if (!string.IsNullOrEmpty(message)) EditorGUILayout.HelpBox(message, messageType);

            EditorGUILayout.Space();
            DrawTable();
            bool _edited = EditorGUI.EndChangeCheck();
            serializedObject.ApplyModifiedProperties();
            // The sprite asset follows the inspector, so Play mode does not depend on saving the set first
            if (_edited) RebuildIfStale(_set);
        }
        #endregion

        // ==================== PRIVATE ====================
        #region Private Methods
        private void EnsureRows() {
            IconSet _set = (IconSet)target;
            IReadOnlyList<string> _controls = IconSetControls.For(_set.Kind);
            bool _missing = false;
            foreach (string _path in _controls) {
                if (!_set.TryFind(_path, out _)) {
                    _missing = true;
                    break;
                }
            }
            if (!_missing) return;

            Undo.RecordObject(_set, "Add Icon Set Rows");
            _set.EnsureRows(_controls);
            EditorUtility.SetDirty(_set);
            serializedObject.Update();
        }

        private void DrawPrefixes(IconSet _set) {
            showPrefixes = EditorGUILayout.Foldout(showPrefixes, "Auto-fill prefixes", true);
            if (!showPrefixes) return;

            if (prefixes == null || prefixesKind != _set.Kind) {
                prefixes = IconAutoFill.GetPrefixes(_set.Kind);
                prefixesKind = _set.Kind;
            }

            EditorGUI.indentLevel++;
            bool _changed = false;
            for (int i = 0; i < prefixes.Count; i++) {
                using (new EditorGUILayout.HorizontalScope()) {
                    string _value = EditorGUILayout.TextField(prefixes[i]);
                    if (_value != prefixes[i]) {
                        prefixes[i] = _value;
                        _changed = true;
                    }
                    if (GUILayout.Button("-", GUILayout.Width(24))) {
                        prefixes.RemoveAt(i);
                        _changed = true;
                        break;
                    }
                }
            }
            using (new EditorGUILayout.HorizontalScope()) {
                if (GUILayout.Button("Add prefix")) {
                    prefixes.Add(string.Empty);
                    _changed = true;
                }
                if (GUILayout.Button("Defaults")) {
                    IconAutoFill.ResetPrefixes(_set.Kind);
                    prefixes = IconAutoFill.GetPrefixes(_set.Kind);
                }
            }
            EditorGUI.indentLevel--;
            if (_changed) IconAutoFill.SetPrefixes(_set.Kind, prefixes);
        }

        private void AutoFill(IconSet _set) {
            List<Sprite> _sprites = AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(sheet)).OfType<Sprite>().ToList();
            if (_sprites.Count == 0) {
                message = "The texture has no sprites. Slice it in the Sprite Editor first.";
                messageType = MessageType.Warning;
                return;
            }

            int _filled = IconAutoFill.Fill(_set, _sprites, IconAutoFill.GetPrefixes(_set.Kind));
            RebuildIfStale(_set);
            serializedObject.Update();
            message = _filled + " row(s) filled.";
            messageType = MessageType.Info;
        }

        /// <summary> Rebuilds the sprite asset when the entries no longer match it. Silent: errors such as a missing fallback show on the manual Rebuild </summary>
        private void RebuildIfStale(IconSet _set) {
            if (!AssetDatabase.Contains(_set) || IconSpriteAssetBuilder.IsUpToDate(_set)) return;
            if (IconSpriteAssetBuilder.Textures(_set).Count == 0) return;
            IconSpriteAssetBuilder.Build(_set, out _);
            serializedObject.Update();
        }

        private void Rebuild(IconSet _set) {
            if (IconSpriteAssetBuilder.Build(_set, out string _error)) {
                message = "Sprite asset rebuilt.";
                messageType = MessageType.Info;
            } else {
                message = _error;
                messageType = MessageType.Error;
            }
            serializedObject.Update();
        }

        private void DrawTable() {
            EditorGUILayout.LabelField("Controls", EditorStyles.boldLabel);
            filter = EditorGUILayout.TextField("Filter", filter);

            using (new EditorGUILayout.HorizontalScope()) {
                EditorGUILayout.LabelField("Control", EditorStyles.miniBoldLabel, GUILayout.MinWidth(80));
                EditorGUILayout.LabelField("Sprite", EditorStyles.miniBoldLabel, GUILayout.Width(90));
                EditorGUILayout.LabelField("Display Name", EditorStyles.miniBoldLabel, GUILayout.MinWidth(60));
            }

            for (int i = 0; i < entriesProperty.arraySize; i++) {
                SerializedProperty _entry = entriesProperty.GetArrayElementAtIndex(i);
                string _path = _entry.FindPropertyRelative("controlPath").stringValue;
                if (filter.Length > 0 && _path.IndexOf(filter, System.StringComparison.OrdinalIgnoreCase) < 0) continue;

                using (new EditorGUILayout.HorizontalScope()) {
                    EditorGUILayout.LabelField(_path, GUILayout.MinWidth(80));
                    EditorGUILayout.PropertyField(_entry.FindPropertyRelative("sprite"), GUIContent.none, GUILayout.Width(90));
                    EditorGUILayout.PropertyField(_entry.FindPropertyRelative("displayName"), GUIContent.none, GUILayout.MinWidth(60));
                }
            }
        }
        #endregion
    }
}
