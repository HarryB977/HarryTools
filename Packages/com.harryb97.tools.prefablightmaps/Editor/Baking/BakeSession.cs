using System;
using System.Collections.Generic;
using HarryTools.DomainReload;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace HarryTools.PrefabLightmaps.Editor {
    /// <summary>
    /// Bakes prefabs one after another, each in its own temporary scene, and writes the results into the prefab assets.
    /// The user's scenes are restored and the temporary folder removed whether the bake succeeds, fails or is cancelled
    /// </summary>
    internal static class BakeSession {
        // ==================== VARIABLES ===================
        #region Constants
        internal const string TempFolder = "Assets/__PrefabLightmapsBake__";
        internal const string TempScenePath = TempFolder + "/Bake.unity";

        /// <summary> How long a bake may take to report that it runs before it counts as never started </summary>
        internal const double StartTimeoutSeconds = 60.0;
        /// <summary>
        /// How long the lightmapper may stay stopped without raising an event, once it was seen running, before the bake
        /// counts as failed. Long enough for compressing and importing the lightmaps after the native job ends
        /// </summary>
        internal const double StallSeconds = 30.0;
        #endregion

        #region Private Variables
        /// <summary> Skips the prompt to save modified scenes. Only for tests, which must leave no scene modified </summary>
        [ClearOnReload] internal static bool SkipSavePrompt;
        /// <summary> Asks to save the given modified scenes. False when the user cancelled. Tests replace it to answer the prompt </summary>
        internal static Func<Scene[], bool> SaveModifiedScenes = DefaultSaveModifiedScenes;

        // A session never outlives entering Play mode: it is cancelled while still in Edit mode
        [ClearOnReload] private static bool isRunning;
        [ClearOnReload] private static List<BakeRequest> queue;
        [ClearOnReload] private static List<BakeReport> reports;
        [ClearOnReload] private static Action<IReadOnlyList<BakeReport>> onDone;
        [ClearOnReload(-1)] private static int current = -1;
        [ClearOnReload] private static bool usesTempScene;
        [ClearOnReload] private static bool scenesChanged;
        // The user cancelled saving modified scenes at the end of a step, so the open scenes are left alone from then on
        [ClearOnReload] private static bool scenesKept;
        [ClearOnReload] private static SceneSetup[] savedSetup;

        // The request being baked
        [ClearOnReload] private static PrefabLightmaps bakeRoot;
        [ClearOnReload] private static string targetPath;
        // Computed when the bake starts, so an edit made while it runs shows as outdated afterwards
        [ClearOnReload] private static Hash128 bakeFingerprint;
        [ClearOnReload] private static LightingSettings ownedSettings;
        [ClearOnReload] private static bool waiting;
        [ClearOnReload] private static bool completed;
        [ClearOnReload] private static bool cancelledByUnity;
        [ClearOnReload] private static bool seenRunning;
        [ClearOnReload] private static double startedAt;
        [ClearOnReload(-1.0)] private static double stoppedSince = -1.0;
        #endregion

        // ==================== PROPERTIES ===================
        /// <summary> True from <see cref="Start"/> until its callback is called </summary>
        public static bool IsRunning {
            get => isRunning;
            private set => isRunning = value;
        }

        // ==================== METHODS ====================
        #region Public API
        /// <summary>
        /// Bakes every request in order, each in a temporary scene, then restores the open scenes and calls
        /// <paramref name="_onDone"/> with one report per request
        /// </summary>
        public static void Start(IReadOnlyList<BakeRequest> _queue, Action<IReadOnlyList<BakeReport>> _onDone) {
            if (_queue == null) throw new ArgumentNullException(nameof(_queue));
            Begin(_queue, _onDone, true);

            if (!CanBake(out string _reason)) {
                for (int i = 0; i < reports.Count; i++) Fail(reports[i], _reason);
                FinishQueue();
                return;
            }

            if (!SkipSavePrompt && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) {
                for (int i = 0; i < reports.Count; i++) reports[i].Cancelled = true;
                FinishQueue();
                return;
            }

            // Read after the prompt, so scenes saved in it come back from their new path
            savedSetup = EditorSceneManager.GetSceneManagerSetup();
            BakeRecovery.SaveSetup(savedSetup);
            Next();
        }

        /// <summary>
        /// Bakes the open scenes as they are and writes the result into the prefab asset of <paramref name="_sceneInstance"/>.
        /// No temporary scene is used and nothing is restored
        /// </summary>
        public static void StartFromOpenScenes(PrefabLightmaps _sceneInstance, Action<BakeReport> _onDone) {
            if (_sceneInstance == null) throw new ArgumentNullException(nameof(_sceneInstance));
            string _path = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(_sceneInstance.gameObject);
            Begin(new[] { new BakeRequest { PrefabPath = _path } }, _onDone == null ? null : _r => _onDone(_r[0]), false);

            current = 0;
            try {
                if (!CanBake(out string _reason)) throw new InvalidOperationException(_reason);
                if (string.IsNullOrEmpty(_path) || PrefabUtility.GetNearestPrefabInstanceRoot(_sceneInstance) != _sceneInstance.gameObject) {
                    throw new InvalidOperationException($"'{_sceneInstance.name}' is not the root of a prefab instance.");
                }

                RefuseStructuralOverrides(_sceneInstance.gameObject);

                PrefabLightmaps _assetRoot = LoadRoot(_path);
                // The inspector checks the stored fingerprint against the component's own settings and environment
                SerializedObject _options = new SerializedObject(_assetRoot);
                LightingSettings _settings = _options.FindProperty("lightingSettings").objectReferenceValue as LightingSettings;
                SceneAsset _environment = _options.FindProperty("bakeEnvironment").objectReferenceValue as SceneAsset;
                _options.Dispose();

                BeginBake(_sceneInstance, _path, _settings, _environment);
            } catch (Exception _e) {
                Fail(reports[0], _e);
                EndRequest();
                FinishQueue();
            }
        }

        /// <summary> Stops the running bake. The current and the remaining requests are reported as cancelled </summary>
        public static void Cancel() {
            if (!IsRunning) return;
            if (waiting && Lightmapping.isRunning) Lightmapping.Cancel();
            CancelRemaining();
            EndRequest();
            FinishQueue();
        }
        #endregion

        #region Play Mode
        /// <summary>
        /// Entering Play mode cancels the session while still in Edit mode, so the temporary scene is left and the user's
        /// scenes are restored before Play starts
        /// </summary>
        internal static void OnPlayModeStateChanged(PlayModeStateChange _state) {
            if (_state == PlayModeStateChange.ExitingEditMode && IsRunning) Cancel();
        }

        /// <summary> Drops every handler of a session the reload cleared </summary>
        [ExecuteOnReload]
        private static void RemoveHandlers() {
            Lightmapping.bakeStarted -= OnBakeStarted;
            Lightmapping.bakeCompleted -= OnBakeCompleted;
            Lightmapping.bakeCancelled -= OnBakeCancelled;
            EditorApplication.update -= OnUpdate;
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
        }
        #endregion

        #region Queue
        private static void Begin(IReadOnlyList<BakeRequest> _queue, Action<IReadOnlyList<BakeReport>> _onDone, bool _usesTempScene) {
            if (IsRunning) throw new InvalidOperationException("A prefab lightmap bake is already running.");

            IsRunning = true;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
            queue = new List<BakeRequest>(_queue);
            reports = new List<BakeReport>(queue.Count);
            for (int i = 0; i < queue.Count; i++) reports.Add(new BakeReport { PrefabPath = queue[i]?.PrefabPath });
            onDone = _onDone;
            current = -1;
            usesTempScene = _usesTempScene;
            scenesChanged = false;
            scenesKept = false;
            savedSetup = null;
        }

        private static void Next() {
            while (++current < queue.Count) {
                // Baking the next request would replace the scenes the user chose to keep open
                if (scenesKept) {
                    reports[current].Cancelled = true;
                    continue;
                }
                if (BeginRequest()) return;
            }
            FinishQueue();
        }

        /// <summary> Opens the temporary scene and starts the bake. False when the request failed before baking </summary>
        private static bool BeginRequest() {
            BakeRequest _request = queue[current];
            try {
                if (_request == null) throw new InvalidOperationException("The bake request is empty.");
                LoadRoot(_request.PrefabPath);
                if (Lightmapping.isRunning) throw new InvalidOperationException("Another lightmap bake is running.");

                scenesChanged = true;
                Scene _scene = OpenTempScene(_request.Environment);
                PrepareEnvironmentLights(_scene, _request.Environment, reports[current]);

                // Loaded again: a reference taken before the scene change can come back destroyed
                GameObject _instance = (GameObject)PrefabUtility.InstantiatePrefab(LoadRoot(_request.PrefabPath).gameObject, _scene);
                _instance.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                _instance.transform.localScale = Vector3.one;

                // A destroyed asset compares equal to null and must not be mistaken for "no settings"
                if (!ReferenceEquals(_request.Settings, null) && _request.Settings == null) throw new InvalidOperationException("The lighting settings of the bake no longer exist.");
                if (ReferenceEquals(_request.Settings, null)) ownedSettings = DefaultLightingSettings.Create();
                Lightmapping.lightingSettings = _request.Settings != null ? _request.Settings : ownedSettings;

                // Saved once prepared, so quitting or opening a scene while the bake runs asks nothing about it
                if (!EditorSceneManager.SaveScene(_scene)) throw new InvalidOperationException($"Could not save the temporary scene '{TempScenePath}'.");

                // The fingerprint uses the request's own settings, so a bake with the defaults stays comparable
                BeginBake(_instance.GetComponent<PrefabLightmaps>(), _request.PrefabPath, _request.Settings, _request.Environment);
                return true;
            } catch (Exception _e) {
                Fail(reports[current], _e);
                EndRequest();
                return false;
            }
        }

        /// <summary>
        /// Leaves and deletes the temporary scene and releases what the request created. Modified scenes other than the
        /// temporary one are offered for saving first. Never throws
        /// </summary>
        private static void EndRequest() {
            StopWaiting();
            bakeRoot = null;
            targetPath = null;
            bakeFingerprint = default;

            if (usesTempScene && scenesChanged) {
                try {
                    if (IsTempSceneOpen()) {
                        if (ConfirmLeavingScenes()) EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                        else KeepOpenScenes();
                    }
                } catch (Exception _e) {
                    Debug.LogException(_e);
                }
                RemoveTempFolder();
            }

            if (ownedSettings != null) {
                Object.DestroyImmediate(ownedSettings);
                ownedSettings = null;
            }
        }

        /// <summary> Restores the user's scenes, stores the reports and calls back. Never throws before the callback </summary>
        private static void FinishQueue() {
            if (usesTempScene) {
                try {
                    if (scenesChanged && !scenesKept) {
                        if (ConfirmLeavingScenes()) BakeRecovery.RestoreSetup(savedSetup);
                        else KeepOpenScenes();
                    }
                } catch (Exception _e) {
                    Debug.LogException(_e);
                } finally {
                    RemoveTempFolder();
                    BakeRecovery.ClearSetup();
                }
            }

            List<BakeReport> _reports = reports;
            Action<IReadOnlyList<BakeReport>> _callback = onDone;
            for (int i = 0; i < _reports.Count; i++) BakeReport.Store(_reports[i]);

            queue = null;
            reports = null;
            onDone = null;
            savedSetup = null;
            current = -1;
            scenesChanged = false;
            scenesKept = false;
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
            IsRunning = false;

            _callback?.Invoke(_reports);
        }

        private static void CancelRemaining() {
            for (int i = Mathf.Max(current, 0); i < reports.Count; i++) {
                if (!reports[i].Succeeded && reports[i].Error == null) reports[i].Cancelled = true;
            }
        }
        #endregion

        #region Baking
        private static void BeginBake(PrefabLightmaps _root, string _prefabPath, LightingSettings _settings, SceneAsset _environment) {
            bakeRoot = _root;
            targetPath = _prefabPath;
            // On the asset with the request's own settings, so a bake with the defaults stays comparable
            bakeFingerprint = BakeFingerprint.Compute(LoadRoot(_prefabPath), _settings, _environment);
            completed = false;
            cancelledByUnity = false;
            ResetProgress(EditorApplication.timeSinceStartup);

            Lightmapping.bakeStarted += OnBakeStarted;
            Lightmapping.bakeCompleted += OnBakeCompleted;
            Lightmapping.bakeCancelled += OnBakeCancelled;
            EditorApplication.update += OnUpdate;
            waiting = true;

            if (!Lightmapping.BakeAsync()) throw new InvalidOperationException("The lightmap bake could not be started.");
        }

        private static void StopWaiting() {
            if (!waiting) return;
            waiting = false;
            Lightmapping.bakeStarted -= OnBakeStarted;
            Lightmapping.bakeCompleted -= OnBakeCompleted;
            Lightmapping.bakeCancelled -= OnBakeCancelled;
            EditorApplication.update -= OnUpdate;
        }

        private static void OnBakeStarted() {
            seenRunning = true;
        }

        private static void OnBakeCompleted() {
            completed = true;
        }

        private static void OnBakeCancelled() {
            cancelledByUnity = true;
        }

        /// <summary> Handles the end of the bake outside the lightmapper's callbacks </summary>
        private static void OnUpdate() {
            if (!waiting) return;

            if (completed) {
                CompleteRequest();
                return;
            }

            if (cancelledByUnity) {
                Cancel();
                return;
            }

            string _stall = CheckStall(Lightmapping.isRunning, EditorApplication.timeSinceStartup);
            if (_stall == null) return;

            Fail(reports[current], _stall);
            EndRequest();
            Next();
        }

        internal static void ResetProgress(double _now) {
            seenRunning = false;
            startedAt = _now;
            stoppedSince = -1.0;
        }

        /// <summary>
        /// Null while the bake looks alive, or why it failed. The stall check only starts once the bake was seen running,
        /// so a slow start is judged by <see cref="StartTimeoutSeconds"/> alone
        /// </summary>
        internal static string CheckStall(bool _isRunning, double _now) {
            if (_isRunning) {
                seenRunning = true;
                stoppedSince = -1.0;
                return null;
            }

            if (!seenRunning) {
                return _now - startedAt >= StartTimeoutSeconds ? "The lightmap bake did not start." : null;
            }

            if (stoppedSince < 0.0) {
                stoppedSince = _now;
                return null;
            }
            return _now - stoppedSince >= StallSeconds ? "The lightmap bake stopped without completing." : null;
        }

        private static void CompleteRequest() {
            BakeReport _report = reports[current];
            try {
                WriteResults();
                _report.Succeeded = true;
            } catch (Exception _e) {
                Fail(_report, _e);
            } finally {
                EndRequest();
            }
            Next();
        }

        /// <summary> Collect, check every path, write the textures once, then the prefab data </summary>
        private static void WriteResults() {
            if (bakeRoot == null) throw new InvalidOperationException("The baked prefab instance no longer exists.");

            List<CollectedBake> _bakes = BakeCollector.Collect(bakeRoot, LightmapSettings.lightmaps);
            // A path that does not resolve must fail before any texture of the previous bake is overwritten
            PrefabBakeWriter.Validate(targetPath, _bakes);

            List<LightmapData> _sources = UnionOfSources(_bakes);
            // Writing an empty result would delete the previous lightmaps, so it fails like any other bake
            if (_sources.Count == 0) {
                throw new InvalidOperationException("No renderer received a lightmap, so the previous bake was kept. Check that the renderers have Contribute GI and lightmap UVs, and that the lighting settings have Baked Global Illumination enabled.");
            }

            Dictionary<Texture2D, BakedLightmap> _written = LightmapFileWriter.Write(targetPath, _sources);
            PrefabBakeWriter.Write(targetPath, _bakes, _written, bakeFingerprint);
        }

        /// <summary> Every owner's source lightmaps once, so an atlas shared by several owners is written once </summary>
        private static List<LightmapData> UnionOfSources(List<CollectedBake> _bakes) {
            List<LightmapData> _sources = new List<LightmapData>();
            HashSet<Texture2D> _seen = new HashSet<Texture2D>();
            for (int i = 0; i < _bakes.Count; i++) {
                List<LightmapData> _maps = _bakes[i].SourceMaps;
                for (int m = 0; m < _maps.Count; m++) {
                    Texture2D _color = _maps[m].lightmapColor;
                    if (_color == null) throw new InvalidOperationException("A baked lightmap has no color texture.");
                    if (_seen.Add(_color)) _sources.Add(_maps[m]);
                }
            }
            return _sources;
        }
        #endregion

        #region Scenes
        private static Scene OpenTempScene(SceneAsset _environment) {
            DeleteTempFolder();
            AssetDatabase.CreateFolder("Assets", TempFolder.Substring("Assets/".Length));

            if (_environment != null) {
                string _source = AssetDatabase.GetAssetPath(_environment);
                if (!AssetDatabase.CopyAsset(_source, TempScenePath)) throw new InvalidOperationException($"Could not copy the bake environment '{_source}'.");
                Scene _copy = EditorSceneManager.OpenScene(TempScenePath, OpenSceneMode.Single);
                // The copy still points at the environment's lighting data, which the bake must not overwrite
                Lightmapping.lightingDataAsset = null;
                return _copy;
            }

            // Saved on disk, so the bake has somewhere to write its lighting data
            Scene _empty = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            if (!EditorSceneManager.SaveScene(_empty, TempScenePath)) throw new InvalidOperationException($"Could not save the temporary scene '{TempScenePath}'.");
            return _empty;
        }

        /// <summary> Environment lights do not exist at runtime: Mixed ones are baked as Baked, and Realtime ones add nothing </summary>
        private static void PrepareEnvironmentLights(Scene _scene, SceneAsset _environment, BakeReport _report) {
            if (_environment == null) return;

            GameObject[] _roots = _scene.GetRootGameObjects();
            for (int r = 0; r < _roots.Length; r++) {
                Light[] _lights = _roots[r].GetComponentsInChildren<Light>(true);
                for (int i = 0; i < _lights.Length; i++) {
                    Light _light = _lights[i];
                    if (_light.lightmapBakeType == LightmapBakeType.Mixed) {
                        _light.lightmapBakeType = LightmapBakeType.Baked;
                        Warn(_report, $"Environment light '{_light.name}' in '{_environment.name}' is Mixed. It was baked as Baked, because environment lights do not exist at runtime.", _environment);
                    } else if (_light.lightmapBakeType == LightmapBakeType.Realtime) {
                        Warn(_report, $"Environment light '{_light.name}' in '{_environment.name}' is Realtime and adds nothing to the bake.", _environment);
                    }
                }
            }
        }

        internal static bool DefaultSaveModifiedScenes(Scene[] _scenes) => EditorSceneManager.SaveModifiedScenesIfUserWantsTo(_scenes);

        /// <summary>
        /// Offers to save the modified scenes other than the temporary one before the open scenes are replaced. False when
        /// the user cancelled
        /// </summary>
        private static bool ConfirmLeavingScenes() {
            List<Scene> _modified = null;
            for (int i = 0; i < SceneManager.sceneCount; i++) {
                Scene _scene = SceneManager.GetSceneAt(i);
                if (!_scene.isDirty || IsTempScene(_scene)) continue;
                _modified ??= new List<Scene>();
                _modified.Add(_scene);
            }

            if (_modified == null || SkipSavePrompt) return true;
            return SaveModifiedScenes(_modified.ToArray());
        }

        /// <summary>
        /// Leaves the open scenes as the user kept them and closes the temporary one, which is possible because a modified
        /// scene is still loaded next to it
        /// </summary>
        private static void KeepOpenScenes() {
            if (!scenesKept) {
                Debug.LogWarning("Saving the modified scenes was cancelled, so the scenes from before the prefab lightmap bake were not restored and the open scenes were left open as they are.");
            }
            scenesKept = true;

            for (int i = SceneManager.sceneCount - 1; i >= 0; i--) {
                Scene _scene = SceneManager.GetSceneAt(i);
                if (!IsTempScene(_scene)) continue;
                if (SceneManager.GetActiveScene() == _scene) ActivateOtherScene(_scene);
                EditorSceneManager.CloseScene(_scene, true);
            }
        }

        private static void ActivateOtherScene(Scene _leaving) {
            for (int i = 0; i < SceneManager.sceneCount; i++) {
                Scene _scene = SceneManager.GetSceneAt(i);
                if (_scene == _leaving || !_scene.isLoaded) continue;
                SceneManager.SetActiveScene(_scene);
                return;
            }
        }

        private static bool IsTempScene(Scene _scene) => _scene.path.StartsWith(TempFolder + "/", StringComparison.Ordinal);

        internal static bool IsTempSceneOpen() {
            for (int i = 0; i < SceneManager.sceneCount; i++) {
                if (IsTempScene(SceneManager.GetSceneAt(i))) return true;
            }
            return false;
        }

        /// <summary> Deletes the temporary folder unless its scene is still open, which must never be deleted under the user </summary>
        private static void RemoveTempFolder() {
            if (IsTempSceneOpen()) {
                Debug.LogWarning($"The temporary scene of the prefab lightmap bake is still open, so '{TempFolder}' was not deleted.");
                return;
            }
            DeleteTempFolder();
        }

        internal static void DeleteTempFolder() {
            try {
                if (AssetDatabase.IsValidFolder(TempFolder)) AssetDatabase.DeleteAsset(TempFolder);
            } catch (Exception _e) {
                Debug.LogException(_e);
            }
        }
        #endregion

        #region Helpers
        private static bool CanBake(out string _reason) {
            if (EditorApplication.isPlayingOrWillChangePlaymode) {
                _reason = "Lightmaps cannot be baked in Play mode.";
                return false;
            }
            if (Lightmapping.isRunning) {
                _reason = "Another lightmap bake is running.";
                return false;
            }
            _reason = null;
            return true;
        }

        /// <summary>
        /// Bake data is mapped by sibling index, so an instance whose hierarchy differs from the asset would put lightmaps
        /// on the wrong objects without any error
        /// </summary>
        private static void RefuseStructuralOverrides(GameObject _instance) {
            GameObject _root = PrefabUtility.GetOutermostPrefabInstanceRoot(_instance);
            if (_root == null) return;

            if (PrefabUtility.GetAddedGameObjects(_root).Count > 0 || PrefabUtility.GetRemovedGameObjects(_root).Count > 0 ||
                PrefabUtility.GetAddedComponents(_root).Count > 0 || PrefabUtility.GetRemovedComponents(_root).Count > 0) {
                throw new InvalidOperationException($"'{_root.name}' has added or removed GameObjects or components. Apply or revert these structural overrides before baking from the open scenes.");
            }
        }

        private static PrefabLightmaps LoadRoot(string _prefabPath) {
            GameObject _asset = string.IsNullOrEmpty(_prefabPath) ? null : AssetDatabase.LoadAssetAtPath<GameObject>(_prefabPath);
            if (_asset == null) throw new InvalidOperationException($"'{_prefabPath}' is not a prefab.");
            PrefabLightmaps _root = _asset.GetComponent<PrefabLightmaps>();
            if (_root == null) throw new InvalidOperationException($"The root of '{_prefabPath}' has no PrefabLightmaps component.");
            return _root;
        }

        private static void Warn(BakeReport _report, string _message, Object _context) {
            _report.Warnings.Add(_message);
            Debug.LogWarning(_message, _context);
        }

        private static void Fail(BakeReport _report, Exception _exception) {
            if (!(_exception is InvalidOperationException)) Debug.LogException(_exception);
            Fail(_report, _exception.Message);
        }

        /// <summary> Logged only when nobody receives the reports: a caller with a callback decides how to show the failure </summary>
        private static void Fail(BakeReport _report, string _message) {
            _report.Error = _message;
            if (onDone != null) return;

            Object _context = string.IsNullOrEmpty(_report.PrefabPath) ? null : AssetDatabase.LoadAssetAtPath<GameObject>(_report.PrefabPath);
            Debug.LogWarning($"Could not bake the lightmaps of '{_report.PrefabPath}': {_message}", _context);
        }
        #endregion
    }
}
