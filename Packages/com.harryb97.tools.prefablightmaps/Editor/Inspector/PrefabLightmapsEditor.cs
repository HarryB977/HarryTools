using System.Collections.Generic;
using HarryTools.DomainReload;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HarryTools.PrefabLightmaps.Editor {
    /// <summary> Settings, bake buttons, bake status, issues and the last bake report of a <see cref="PrefabLightmaps"/> </summary>
    [CustomEditor(typeof(PrefabLightmaps)), CanEditMultipleObjects]
    internal sealed class PrefabLightmapsEditor : UnityEditor.Editor {
        // ==================== VARIABLES ===================
        #region Private Variables
        private const double IssueRefreshSeconds = 1.0;

        private sealed class CachedIssues {
            public double Time;
            public List<BakeIssue> Issues;
        }

        // Validation hashes the prefab, so each object is checked at most once per second
        [ClearOnReload(AssignNewInstance = true)] private static Dictionary<int, CachedIssues> issueCache = new Dictionary<int, CachedIssues>();

        private SerializedProperty lightingSettings;
        private SerializedProperty bakeEnvironment;
        private SerializedProperty applyOnEnable;
        #endregion

        // ==================== UNITY CALLBACKS ====================
        private void OnEnable() {
            lightingSettings = serializedObject.FindProperty("lightingSettings");
            bakeEnvironment = serializedObject.FindProperty("bakeEnvironment");
            applyOnEnable = serializedObject.FindProperty("applyOnEnable");
        }

        public override bool RequiresConstantRepaint() => BakeSession.IsRunning;

        public override void OnInspectorGUI() {
            serializedObject.Update();
            EditorGUILayout.PropertyField(lightingSettings);
            EditorGUILayout.PropertyField(bakeEnvironment);
            EditorGUILayout.PropertyField(applyOnEnable);
            serializedObject.ApplyModifiedProperties();

            EditorGUILayout.Space();
            DrawBake();
            EditorGUILayout.Space();
            DrawStatus();
        }

        // ==================== METHODS ====================
        #region Bake
        private void DrawBake() {
            EditorGUILayout.LabelField("Bake", EditorStyles.boldLabel);

            if (BakeSession.IsRunning) {
                EditorGUILayout.LabelField("Baking...");
                if (GUILayout.Button("Cancel")) BakeSession.Cancel();
                return;
            }

            string _blocked = GetBlockedReason();
            if (_blocked != null) EditorGUILayout.HelpBox(_blocked, MessageType.Info);

            using (new EditorGUI.DisabledScope(_blocked != null)) {
                if (GUILayout.Button("Bake")) StartBake();
            }

            if (CanBakeFromOpenScenes()) {
                if (GUILayout.Button(new GUIContent("Bake From Open Scenes", "Bakes the open scenes as they are and writes the result into the prefab asset"))) {
                    StartBakeFromOpenScenes();
                }
            }
        }

        /// <summary> The prefab asset a component belongs to: the asset itself, the prefab being edited, or the instance's source. Null when none </summary>
        internal static string GetTargetAssetPath(PrefabLightmaps _component) {
            GameObject _go = _component.gameObject;
            if (EditorUtility.IsPersistent(_go)) return AssetDatabase.GetAssetPath(_go);

            PrefabStage _stage = PrefabStageUtility.GetPrefabStage(_go);
            if (_stage != null) return _stage.assetPath;

            return PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(_go);
        }

        private static PrefabLightmaps LoadAssetRoot(string _path) {
            GameObject _asset = AssetDatabase.LoadAssetAtPath<GameObject>(_path);
            return _asset != null ? _asset.GetComponent<PrefabLightmaps>() : null;
        }

        private string GetBlockedReason() {
            for (int i = 0; i < targets.Length; i++) {
                PrefabLightmaps _component = (PrefabLightmaps)targets[i];
                string _path = GetTargetAssetPath(_component);
                if (string.IsNullOrEmpty(_path)) return "Baking needs a prefab. This object is not part of one.";
                if (LoadAssetRoot(_path) == null) return $"The root of '{_path}' has no PrefabLightmaps component. Add one to the prefab root to bake it.";
            }
            return null;
        }

        private bool CanBakeFromOpenScenes() {
            if (targets.Length != 1) return false;
            GameObject _go = ((PrefabLightmaps)target).gameObject;
            return !EditorUtility.IsPersistent(_go) && PrefabStageUtility.GetPrefabStage(_go) == null && PrefabUtility.IsPartOfPrefabInstance(_go);
        }

        private void StartBake() {
            List<BakeRequest> _requests = new List<BakeRequest>(targets.Length);
            HashSet<string> _paths = new HashSet<string>();
            PrefabStage _unsavedStage = null;

            for (int i = 0; i < targets.Length; i++) {
                PrefabLightmaps _component = (PrefabLightmaps)targets[i];
                string _path = GetTargetAssetPath(_component);
                if (string.IsNullOrEmpty(_path) || !_paths.Add(_path)) continue;

                PrefabStage _stage = PrefabStageUtility.GetPrefabStage(_component.gameObject);
                if (_stage != null && _stage.scene.isDirty) _unsavedStage = _stage;

                SerializedObject _options = new SerializedObject(LoadAssetRoot(_path));
                _requests.Add(new BakeRequest {
                    PrefabPath = _path,
                    Settings = _options.FindProperty("lightingSettings").objectReferenceValue as LightingSettings,
                    Environment = _options.FindProperty("bakeEnvironment").objectReferenceValue as SceneAsset
                });
                _options.Dispose();
            }
            if (_requests.Count == 0) return;

            // The bake reads the saved asset, so unsaved Prefab Mode edits are saved first, after asking
            if (_unsavedStage != null) {
                if (!EditorUtility.DisplayDialog("Prefab Lightmaps", $"'{_unsavedStage.assetPath}' has unsaved changes. Save them before baking?", "Save and Bake", "Cancel")) return;
                PrefabUtility.SaveAsPrefabAsset(_unsavedStage.prefabContentsRoot, _unsavedStage.assetPath);
            }

            BakeSession.Start(_requests, OnBakesDone);
        }

        private void StartBakeFromOpenScenes() {
            BakeSession.StartFromOpenScenes((PrefabLightmaps)target, _report => OnBakesDone(new[] { _report }));
        }

        private static void OnBakesDone(IReadOnlyList<BakeReport> _reports) {
            issueCache.Clear();
            for (int i = 0; i < _reports.Count; i++) {
                BakeReport _report = _reports[i];
                if (_report.Error != null) Debug.Log($"Prefab Lightmaps: baking '{_report.PrefabPath}' failed. {_report.Error}");
                for (int w = 0; w < _report.Warnings.Count; w++) Debug.Log($"Prefab Lightmaps: '{_report.PrefabPath}': {_report.Warnings[w]}");
            }
            foreach (UnityEditor.Editor _editor in ActiveEditorTracker.sharedTracker.activeEditors) {
                if (_editor is PrefabLightmapsEditor) _editor.Repaint();
            }
        }
        #endregion

        #region Status
        private void DrawStatus() {
            EditorGUILayout.LabelField("Status", EditorStyles.boldLabel);
            for (int i = 0; i < targets.Length; i++) {
                PrefabLightmaps _component = (PrefabLightmaps)targets[i];
                if (targets.Length > 1) EditorGUILayout.LabelField(_component.name, EditorStyles.miniBoldLabel);

                PrefabLightmapsBake _bake = _component.Bake;
                if (_component.HasBakeData) {
                    EditorGUILayout.LabelField("Lightmaps", _bake.lightmaps.Length.ToString());
                    EditorGUILayout.LabelField("Renderers", _bake.renderers.Length.ToString());
                    EditorGUILayout.LabelField("Lights", _bake.lights.Length.ToString());
                    EditorGUILayout.LabelField("Mode", _bake.mode.ToString());
                }

                DrawIssues(GetIssues(_component));
                DrawReport(_component);
            }
        }

        private static List<BakeIssue> GetIssues(PrefabLightmaps _component) {
            int _id = _component.GetInstanceID();
            double _now = EditorApplication.timeSinceStartup;
            if (!issueCache.TryGetValue(_id, out CachedIssues _cached)) {
                _cached = new CachedIssues { Time = double.NegativeInfinity };
                issueCache[_id] = _cached;
            }
            if (_now - _cached.Time >= IssueRefreshSeconds) {
                _cached.Issues = BakeValidator.Validate(_component);
                _cached.Time = _now;
            }
            return _cached.Issues;
        }

        private static void DrawIssues(List<BakeIssue> _issues) {
            for (int i = 0; i < _issues.Count; i++) {
                BakeIssue _issue = _issues[i];
                EditorGUILayout.HelpBox(_issue.Message, _issue.Kind == BakeIssueKind.NoBake ? MessageType.Info : MessageType.Warning);
                if (_issue.Context != null) {
                    Rect _row = GUILayoutUtility.GetLastRect();
                    Rect _button = new Rect(_row.xMax - 60f, _row.yMax - 20f, 56f, 16f);
                    if (GUI.Button(_button, "Select", EditorStyles.miniButton)) EditorGUIUtility.PingObject(_issue.Context);
                }
            }
        }

        private static void DrawReport(PrefabLightmaps _component) {
            string _path = GetTargetAssetPath(_component);
            if (string.IsNullOrEmpty(_path)) return;

            BakeReport _report = BakeReport.LastFor(AssetDatabase.AssetPathToGUID(_path));
            if (_report == null) return;

            string _outcome = _report.Cancelled ? "Cancelled" : _report.Succeeded ? "Succeeded" : "Failed";
            EditorGUILayout.LabelField("Last Bake", _outcome);
            if (!string.IsNullOrEmpty(_report.Error)) EditorGUILayout.HelpBox(_report.Error, MessageType.Error);
            for (int i = 0; i < _report.Warnings.Count; i++) EditorGUILayout.HelpBox(_report.Warnings[i], MessageType.Warning);
        }
        #endregion
    }
}
