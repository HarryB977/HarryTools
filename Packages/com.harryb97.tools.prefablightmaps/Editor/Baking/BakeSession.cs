using System;
using System.Collections.Generic;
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

        /// <summary> How long the lightmapper may stay stopped without raising an event before the bake counts as failed </summary>
        private const double StallSeconds = 2.0;
        #endregion

        #region Private Variables
        /// <summary> Skips the prompt to save modified scenes. Only for tests, which must leave no scene modified </summary>
        internal static bool SkipSavePrompt;

        private static List<BakeRequest> queue;
        private static List<BakeReport> reports;
        private static Action<IReadOnlyList<BakeReport>> onDone;
        private static int current;
        private static bool usesTempScene;
        private static bool scenesChanged;
        private static SceneSetup[] savedSetup;

        // The request being baked
        private static PrefabLightmaps bakeRoot;
        private static string targetPath;
        private static LightingSettings fingerprintSettings;
        private static SceneAsset fingerprintEnvironment;
        private static LightingSettings ownedSettings;
        private static bool waiting;
        private static bool completed;
        private static bool cancelledByUnity;
        private static double stoppedSince;
        #endregion

        // ==================== PROPERTIES ===================
        /// <summary> True from <see cref="Start"/> until its callback is called </summary>
        public static bool IsRunning { get; private set; }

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
            Begin(new[] { new BakeRequest { PrefabPath = _path } }, _r => _onDone?.Invoke(_r[0]), false);

            current = 0;
            try {
                if (!CanBake(out string _reason)) throw new InvalidOperationException(_reason);
                if (string.IsNullOrEmpty(_path) || PrefabUtility.GetNearestPrefabInstanceRoot(_sceneInstance) != _sceneInstance.gameObject) {
                    throw new InvalidOperationException($"'{_sceneInstance.name}' is not the root of a prefab instance.");
                }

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

        #region Queue
        private static void Begin(IReadOnlyList<BakeRequest> _queue, Action<IReadOnlyList<BakeReport>> _onDone, bool _usesTempScene) {
            if (IsRunning) throw new InvalidOperationException("A prefab lightmap bake is already running.");

            IsRunning = true;
            queue = new List<BakeRequest>(_queue);
            reports = new List<BakeReport>(queue.Count);
            for (int i = 0; i < queue.Count; i++) reports.Add(new BakeReport { PrefabPath = queue[i]?.PrefabPath });
            onDone = _onDone;
            current = -1;
            usesTempScene = _usesTempScene;
            scenesChanged = false;
            savedSetup = null;
        }

        private static void Next() {
            while (++current < queue.Count) {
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

                // The fingerprint uses the request's own settings, so a bake with the defaults stays comparable
                BeginBake(_instance.GetComponent<PrefabLightmaps>(), _request.PrefabPath, _request.Settings, _request.Environment);
                return true;
            } catch (Exception _e) {
                Fail(reports[current], _e);
                EndRequest();
                return false;
            }
        }

        /// <summary> Leaves and deletes the temporary scene and releases what the request created. Never throws </summary>
        private static void EndRequest() {
            StopWaiting();
            bakeRoot = null;
            targetPath = null;
            fingerprintSettings = null;
            fingerprintEnvironment = null;

            if (usesTempScene && scenesChanged) {
                try {
                    if (IsTempSceneOpen()) EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                } catch (Exception _e) {
                    Debug.LogException(_e);
                }
                DeleteTempFolder();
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
                    if (scenesChanged) BakeRecovery.RestoreSetup(savedSetup);
                } catch (Exception _e) {
                    Debug.LogException(_e);
                } finally {
                    DeleteTempFolder();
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
            fingerprintSettings = _settings;
            fingerprintEnvironment = _environment;
            completed = false;
            cancelledByUnity = false;
            stoppedSince = -1.0;

            Lightmapping.bakeCompleted += OnBakeCompleted;
            Lightmapping.bakeCancelled += OnBakeCancelled;
            EditorApplication.update += OnUpdate;
            waiting = true;

            if (!Lightmapping.BakeAsync()) throw new InvalidOperationException("The lightmap bake could not be started.");
        }

        private static void StopWaiting() {
            if (!waiting) return;
            waiting = false;
            Lightmapping.bakeCompleted -= OnBakeCompleted;
            Lightmapping.bakeCancelled -= OnBakeCancelled;
            EditorApplication.update -= OnUpdate;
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

            if (Lightmapping.isRunning) {
                stoppedSince = -1.0;
                return;
            }

            double _now = EditorApplication.timeSinceStartup;
            if (stoppedSince < 0.0) {
                stoppedSince = _now;
                return;
            }
            if (_now - stoppedSince < StallSeconds) return;

            Fail(reports[current], "The lightmap bake stopped without completing.");
            EndRequest();
            Next();
        }

        private static void CompleteRequest() {
            BakeReport _report = reports[current];
            try {
                WriteResults(_report);
                _report.Succeeded = true;
            } catch (Exception _e) {
                Fail(_report, _e);
            } finally {
                EndRequest();
            }
            Next();
        }

        /// <summary> Collect, check every path, write the textures once, then the prefab data </summary>
        private static void WriteResults(BakeReport _report) {
            if (bakeRoot == null) throw new InvalidOperationException("The baked prefab instance no longer exists.");

            List<CollectedBake> _bakes = BakeCollector.Collect(bakeRoot, LightmapSettings.lightmaps);
            // A path that does not resolve must fail before any texture of the previous bake is overwritten
            PrefabBakeWriter.Validate(targetPath, _bakes);

            List<LightmapData> _sources = UnionOfSources(_bakes);
            if (_sources.Count == 0) {
                Warn(_report, $"No renderer of '{targetPath}' received a lightmap. Renderers need Contribute GI and lightmap UVs.", AssetDatabase.LoadAssetAtPath<GameObject>(targetPath));
            }

            Hash128 _fingerprint = BakeFingerprint.Compute(LoadRoot(targetPath), fingerprintSettings, fingerprintEnvironment);
            Dictionary<Texture2D, BakedLightmap> _written = LightmapFileWriter.Write(targetPath, _sources);
            PrefabBakeWriter.Write(targetPath, _bakes, _written, _fingerprint);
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

        internal static bool IsTempSceneOpen() {
            for (int i = 0; i < SceneManager.sceneCount; i++) {
                if (SceneManager.GetSceneAt(i).path.StartsWith(TempFolder + "/", StringComparison.Ordinal)) return true;
            }
            return false;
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

        private static void Fail(BakeReport _report, string _message) {
            _report.Error = _message;
            Object _context = string.IsNullOrEmpty(_report.PrefabPath) ? null : AssetDatabase.LoadAssetAtPath<GameObject>(_report.PrefabPath);
            Debug.LogError($"Could not bake the lightmaps of '{_report.PrefabPath}': {_message}", _context);
        }
        #endregion
    }
}
