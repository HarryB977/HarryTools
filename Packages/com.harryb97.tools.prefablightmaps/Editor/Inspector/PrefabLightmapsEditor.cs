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

        /// <summary> Everything the inspector derives from a component through asset lookups and hashing </summary>
        private sealed class CachedInfo {
            public double Time;
            public List<BakeIssue> Issues;
            public string AssetPath;
            public string Guid;
            /// <summary> Why Bake is unavailable for this component, or null </summary>
            public string BlockedReason;
        }

        // Validation hashes the prefab and the lookups hit the AssetDatabase, so each object is refreshed at most once per second
        [ClearOnReload(AssignNewInstance = true)] private static Dictionary<int, CachedInfo> infoCache = new Dictionary<int, CachedInfo>();

        private SerializedProperty lightingSettings;
        private SerializedProperty bakeEnvironment;
        private SerializedProperty applyOnEnable;
        #endregion

        // ==================== UNITY CALLBACKS ====================
        private void OnEnable() {
            lightingSettings = serializedObject.FindProperty("lightingSettings");
            bakeEnvironment = serializedObject.FindProperty("bakeEnvironment");
            applyOnEnable = serializedObject.FindProperty("applyOnEnable");
            for (int i = 0; i < targets.Length; i++) infoCache.Remove(targets[i].GetInstanceID());
        }

        public override bool RequiresConstantRepaint() => BakeSession.IsRunning;

        public override void OnInspectorGUI() {
            // A bake replaces the open scenes, so a scene instance being inspected can be destroyed before the inspector rebuilds
            for (int i = 0; i < targets.Length; i++) {
                if (targets[i] == null) return;
            }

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

            string _blocked = GetBlockedReason(false);
            if (_blocked != null) EditorGUILayout.HelpBox(_blocked, MessageType.Info);

            using (new EditorGUI.DisabledScope(_blocked != null)) {
                if (GUILayout.Button("Bake")) {
                    StartBake();
                    // The bake may have replaced the open scenes and destroyed the inspected object: stop this GUI pass
                    GUIUtility.ExitGUI();
                }
            }

            if (CanBakeFromOpenScenes()) {
                using (new EditorGUI.DisabledScope(_blocked != null)) {
                    if (GUILayout.Button(new GUIContent("Bake From Open Scenes", "Bakes the open scenes as they are and writes the result into the prefab asset"))) {
                        StartBakeFromOpenScenes();
                        GUIUtility.ExitGUI();
                    }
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

        /// <summary> The first reason any selected component cannot be baked, or null. Cached unless <paramref name="_fresh"/> </summary>
        private string GetBlockedReason(bool _fresh) {
            for (int i = 0; i < targets.Length; i++) {
                string _reason = GetInfo((PrefabLightmaps)targets[i], _fresh).BlockedReason;
                if (_reason != null) return _reason;
            }
            return null;
        }

        internal static string ComputeBlockedReason(string _path) {
            if (BakeRecovery.IsPlayingOrChangingMode()) return "Exit Play mode to bake.";
            if (string.IsNullOrEmpty(_path)) return "Baking needs a prefab. This object is not part of one.";
            if (LoadAssetRoot(_path) == null) return $"The root of '{_path}' has no PrefabLightmaps component. Add one to the prefab root to bake it.";

            // The bake reads the saved asset and closes the open stage, which would otherwise lose its unsaved changes
            PrefabStage _stage = PrefabStageUtility.GetCurrentPrefabStage();
            if (_stage != null && _stage.scene.isDirty) return "Save the prefab before baking.";
            return null;
        }

        private bool CanBakeFromOpenScenes() {
            if (targets.Length != 1) return false;
            GameObject _go = ((PrefabLightmaps)target).gameObject;
            return !EditorUtility.IsPersistent(_go) && PrefabStageUtility.GetPrefabStage(_go) == null && PrefabUtility.IsPartOfPrefabInstance(_go);
        }

        private void StartBake() {
            // The cached reason may be up to a second old, so check again right before baking
            if (GetBlockedReason(true) != null) return;

            List<BakeRequest> _requests = new List<BakeRequest>(targets.Length);
            HashSet<string> _paths = new HashSet<string>();

            for (int i = 0; i < targets.Length; i++) {
                PrefabLightmaps _component = (PrefabLightmaps)targets[i];
                string _path = GetTargetAssetPath(_component);
                if (string.IsNullOrEmpty(_path) || !_paths.Add(_path)) continue;

                SerializedObject _options = new SerializedObject(LoadAssetRoot(_path));
                _requests.Add(new BakeRequest {
                    PrefabPath = _path,
                    Settings = _options.FindProperty("lightingSettings").objectReferenceValue as LightingSettings,
                    Environment = _options.FindProperty("bakeEnvironment").objectReferenceValue as SceneAsset
                });
                _options.Dispose();
            }
            if (_requests.Count == 0) return;

            StartBakes(_requests, null);
        }

        /// <summary>
        /// Starts the queue. The bake opens its own scene, which closes Prefab Mode, so the stage that was open
        /// is opened again afterwards and shows the baked asset
        /// </summary>
        internal static void StartBakes(IReadOnlyList<BakeRequest> _requests, System.Action _onFinished) {
            PrefabStage _stage = PrefabStageUtility.GetCurrentPrefabStage();
            string _stagePath = _stage != null ? _stage.assetPath : null;
            BakeSession.Start(_requests, _reports => {
                OnBakesDone(_reports);
                if (!string.IsNullOrEmpty(_stagePath) && PrefabStageUtility.GetCurrentPrefabStage() == null) PrefabStageUtility.OpenPrefab(_stagePath);
                _onFinished?.Invoke();
            });
        }

        private void StartBakeFromOpenScenes() {
            BakeSession.StartFromOpenScenes((PrefabLightmaps)target, _report => OnBakesDone(new[] { _report }));
        }

        private static void OnBakesDone(IReadOnlyList<BakeReport> _reports) {
            infoCache.Clear();
            for (int i = 0; i < _reports.Count; i++) {
                BakeReport _report = _reports[i];
                if (_report.Error == null) continue;

                Object _asset = AssetDatabase.LoadAssetAtPath<GameObject>(_report.PrefabPath);
                Debug.LogWarning($"Prefab Lightmaps: baking '{_report.PrefabPath}' failed. {_report.Error} ({_report.Warnings.Count} warning(s))", _asset);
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

                CachedInfo _info = GetInfo(_component, false);
                DrawIssues(_info.Issues);
                DrawReport(_info.Guid);
            }
        }

        private static CachedInfo GetInfo(PrefabLightmaps _component, bool _fresh) {
            int _id = _component.GetInstanceID();
            double _now = EditorApplication.timeSinceStartup;
            if (!infoCache.TryGetValue(_id, out CachedInfo _info)) {
                _info = new CachedInfo { Time = double.NegativeInfinity };
                infoCache[_id] = _info;
            }
            if (_fresh || _now - _info.Time >= IssueRefreshSeconds) {
                _info.Issues = BakeValidator.Validate(_component);
                _info.AssetPath = GetTargetAssetPath(_component);
                _info.Guid = string.IsNullOrEmpty(_info.AssetPath) ? null : AssetDatabase.AssetPathToGUID(_info.AssetPath);
                _info.BlockedReason = ComputeBlockedReason(_info.AssetPath);
                _info.Time = _now;
            }
            return _info;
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

        private static void DrawReport(string _guid) {
            BakeReport _report = BakeReport.LastFor(_guid);
            if (_report == null) return;

            string _outcome = _report.Cancelled ? "Cancelled" : _report.Succeeded ? "Succeeded" : "Failed";
            EditorGUILayout.LabelField("Last Bake", _outcome);
            if (!string.IsNullOrEmpty(_report.Error)) EditorGUILayout.HelpBox(_report.Error, MessageType.Error);
            for (int i = 0; i < _report.Warnings.Count; i++) EditorGUILayout.HelpBox(_report.Warnings[i], MessageType.Warning);
        }
        #endregion
    }
}
