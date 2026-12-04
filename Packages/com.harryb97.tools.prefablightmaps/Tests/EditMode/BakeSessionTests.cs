using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using HarryTools.PrefabLightmaps.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace HarryTools.PrefabLightmaps.Tests {
    /// <summary> Real bakes in the Editor with cheap lighting settings, driven through <see cref="BakeSession"/> </summary>
    public class BakeSessionTests {
        // ==================== VARIABLES ===================
        private const string LitPath = TestAssets.Root + "/Lit.prefab";
        private const string MixedPath = TestAssets.Root + "/Mixed.prefab";
        private const string BarePath = TestAssets.Root + "/Bare.prefab";
        private const string NoComponentPath = TestAssets.Root + "/NoComponent.prefab";
        private const string UserScenePath = TestAssets.Root + "/User.unity";
        private const string EnvironmentPath = TestAssets.Root + "/Environment.unity";
        private const string OpenScenePath = TestAssets.Root + "/Open.unity";
        private const string SettingsPath = TestAssets.Root + "/Cheap.lighting";
        private const double TimeoutSeconds = 180;

        private LightingSettings cheap;
        private IReadOnlyList<BakeReport> reports;

        // ==================== SETUP ====================
        [SetUp]
        public void SetUp() {
            Assert.IsFalse(BakeSession.IsRunning, "A bake is still running from an earlier test");
            AssertNoDirtyScenes();
            BakeSession.SkipSavePrompt = true;
            reports = null;

            TestAssets.Cleanup();
            TestAssets.EnsureFolders();
            cheap = new LightingSettings {
                bakedGI = true,
                realtimeGI = false,
                lightmapper = LightingSettings.Lightmapper.ProgressiveCPU,
                lightmapResolution = 2,
                lightmapMaxSize = 256,
                directSampleCount = 8,
                indirectSampleCount = 16,
                environmentSampleCount = 8,
                maxBounces = 1,
                mixedBakeMode = MixedLightingMode.Shadowmask
            };
            AssetDatabase.CreateAsset(cheap, SettingsPath);
        }

        [TearDown]
        public void TearDown() {
            if (BakeSession.IsRunning) BakeSession.Cancel();
            BakeSession.SkipSavePrompt = false;
            BakeSession.SaveModifiedScenes = BakeSession.DefaultSaveModifiedScenes;
            BakeRecovery.IsPlayingOrChangingMode = BakeRecovery.DefaultIsPlayingOrChangingMode;
            EditorApplication.playModeStateChanged -= BakeRecovery.OnPlayModeStateChanged;
            ResetScenes();
            if (AssetDatabase.IsValidFolder(BakeSession.TempFolder)) AssetDatabase.DeleteAsset(BakeSession.TempFolder);
            BakeRecovery.ClearSetup();
            TestAssets.Cleanup();
            AssertNoDirtyScenes();
        }

        // ==================== HELPERS ====================
        private static void AssertNoDirtyScenes() {
            for (int i = 0; i < SceneManager.sceneCount; i++) {
                Scene _scene = SceneManager.GetSceneAt(i);
                Assert.IsFalse(_scene.isDirty, $"Scene '{_scene.name}' has unsaved changes");
            }
        }

        /// <summary> Back to one untitled default scene, as the Editor was before the test, without the save prompt </summary>
        private static void ResetScenes() {
            Scene _untitled = default;
            for (int i = 0; i < SceneManager.sceneCount; i++) {
                Scene _scene = SceneManager.GetSceneAt(i);
                if (string.IsNullOrEmpty(_scene.path) && _scene.isLoaded) _untitled = _scene;
            }
            // A new scene cannot be added next to an untitled one, so an untitled scene that is still open is kept
            if (!_untitled.IsValid()) _untitled = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Additive);
            SceneManager.SetActiveScene(_untitled);

            for (int i = SceneManager.sceneCount - 1; i >= 0; i--) {
                Scene _scene = SceneManager.GetSceneAt(i);
                if (_scene == _untitled) continue;
                if (_scene.isDirty && !string.IsNullOrEmpty(_scene.path)) EditorSceneManager.SaveScene(_scene);
                EditorSceneManager.CloseScene(_scene, true);
            }
        }

        private static GameObject AddPrimitive(PrimitiveType _type, Transform _parent, Vector3 _position) {
            GameObject _go = GameObject.CreatePrimitive(_type);
            _go.transform.SetParent(_parent, false);
            _go.transform.localPosition = _position;
            GameObjectUtility.SetStaticEditorFlags(_go, StaticEditorFlags.ContributeGI);
            return _go;
        }

        /// <summary> A plane and a cube that receive lightmaps, and an optional point light </summary>
        private static GameObject MakePrefab(string _path, LightmapBakeType? _lightMode, bool _withComponent = true) {
            Scene _preview = EditorSceneManager.NewPreviewScene();
            try {
                GameObject _root = new GameObject(System.IO.Path.GetFileNameWithoutExtension(_path));
                SceneManager.MoveGameObjectToScene(_root, _preview);
                if (_withComponent) _root.AddComponent<PrefabLightmaps>();
                AddPrimitive(PrimitiveType.Plane, _root.transform, Vector3.zero);
                AddPrimitive(PrimitiveType.Cube, _root.transform, new Vector3(0f, 0.5f, 0f));

                if (_lightMode.HasValue) {
                    GameObject _lightObject = new GameObject("Light");
                    _lightObject.transform.SetParent(_root.transform, false);
                    _lightObject.transform.localPosition = new Vector3(1f, 3f, 1f);
                    Light _light = _lightObject.AddComponent<Light>();
                    _light.type = LightType.Point;
                    _light.range = 10f;
                    _light.intensity = 2f;
                    _light.shadows = LightShadows.Soft;
                    _light.lightmapBakeType = _lightMode.Value;
                }

                return PrefabUtility.SaveAsPrefabAsset(_root, _path);
            } finally {
                EditorSceneManager.ClosePreviewScene(_preview);
            }
        }

        /// <summary>
        /// Saves a scene built by <paramref name="_populate"/> without leaving it open. It starts as an empty scene file,
        /// because a new scene cannot be created additively while an untitled scene is open
        /// </summary>
        private static void MakeScene(string _path, System.Action<Scene> _populate) {
            System.IO.File.WriteAllText(_path, "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n");
            AssetDatabase.ImportAsset(_path, ImportAssetOptions.ForceSynchronousImport);

            Scene _previous = SceneManager.GetActiveScene();
            Scene _scene = EditorSceneManager.OpenScene(_path, OpenSceneMode.Additive);
            SceneManager.SetActiveScene(_scene);
            _populate?.Invoke(_scene);
            Assert.IsTrue(EditorSceneManager.SaveScene(_scene, _path));
            SceneManager.SetActiveScene(_previous);
            EditorSceneManager.CloseScene(_scene, true);
        }

        /// <summary> Environment with a Mixed directional light and no ambient light, so only that light can reach the prefab </summary>
        private static void MakeEnvironment() {
            MakeScene(EnvironmentPath, _scene => {
                GameObject _sun = new GameObject("Sun");
                SceneManager.MoveGameObjectToScene(_sun, _scene);
                _sun.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
                Light _light = _sun.AddComponent<Light>();
                _light.type = LightType.Directional;
                _light.intensity = 1.5f;
                _light.lightmapBakeType = LightmapBakeType.Mixed;

                GameObject _fill = new GameObject("Fill");
                SceneManager.MoveGameObjectToScene(_fill, _scene);
                Light _realtime = _fill.AddComponent<Light>();
                _realtime.type = LightType.Point;
                _realtime.lightmapBakeType = LightmapBakeType.Realtime;

                RenderSettings.skybox = null;
                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
                RenderSettings.ambientLight = Color.black;
            });
        }

        private BakeRequest Request(string _path, SceneAsset _environment = null) {
            return new BakeRequest { PrefabPath = _path, Settings = cheap, Environment = _environment };
        }

        private IEnumerator Bake(params BakeRequest[] _requests) {
            reports = null;
            BakeSession.Start(_requests, _r => reports = _r);
            yield return WaitForBake();
        }

        private IEnumerator WaitForBake() {
            double _deadline = EditorApplication.timeSinceStartup + TimeoutSeconds;
            while (BakeSession.IsRunning) {
                if (EditorApplication.timeSinceStartup > _deadline) {
                    BakeSession.Cancel();
                    Assert.Fail("The bake did not finish in time");
                }
                yield return null;
            }
        }

        private static PrefabLightmaps AssetRoot(string _path) => AssetDatabase.LoadAssetAtPath<GameObject>(_path).GetComponent<PrefabLightmaps>();

        private static string GuidOf(Object _asset) => AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(_asset));

        private static void AssertSucceeded(BakeReport _report) {
            Assert.IsNotNull(_report);
            Assert.IsNull(_report.Error, _report.Error);
            Assert.IsFalse(_report.Cancelled);
            Assert.IsTrue(_report.Succeeded);
        }

        /// <summary> Largest color channel of a lightmap, read back through the GPU because imported lightmaps are not readable </summary>
        private static float MaxColor(Texture2D _texture) {
            RenderTexture _rt = RenderTexture.GetTemporary(_texture.width, _texture.height, 0, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear);
            RenderTexture _previous = RenderTexture.active;
            Texture2D _read = new Texture2D(_texture.width, _texture.height, TextureFormat.RGBAFloat, false, true);
            try {
                Graphics.Blit(_texture, _rt);
                RenderTexture.active = _rt;
                _read.ReadPixels(new Rect(0, 0, _texture.width, _texture.height), 0, 0);
                _read.Apply();
                float _max = 0f;
                Color[] _pixels = _read.GetPixels();
                for (int i = 0; i < _pixels.Length; i++) _max = Mathf.Max(_max, _pixels[i].r, _pixels[i].g, _pixels[i].b);
                return _max;
            } finally {
                RenderTexture.active = _previous;
                RenderTexture.ReleaseTemporary(_rt);
                Object.DestroyImmediate(_read);
            }
        }

        // ==================== TESTS ====================
        [UnityTest]
        public IEnumerator Bake_WritesFolderAndPrefabData() {
            MakePrefab(LitPath, LightmapBakeType.Baked);

            yield return Bake(Request(LitPath));

            Assert.AreEqual(1, reports.Count);
            AssertSucceeded(reports[0]);
            string[] _maps = AssetDatabase.FindAssets("t:Texture2D", new[] { LightmapFileWriter.FolderFor(LitPath) });
            Assert.GreaterOrEqual(_maps.Length, 1);

            PrefabLightmaps _root = AssetRoot(LitPath);
            Assert.IsTrue(_root.HasBakeData);
            Assert.AreEqual(2, _root.Bake.renderers.Length);
            Assert.AreEqual(1, _root.Bake.lights.Length);
            Assert.AreEqual(LightmapBakeType.Baked, _root.Bake.lights[0].bakeType);
            Assert.AreEqual(BakeFingerprint.Compute(_root, cheap, null), _root.Bake.fingerprint, "The fingerprint must be computed with the request's settings on the asset");
            Assert.AreSame(reports[0], BakeReport.LastFor(AssetDatabase.AssetPathToGUID(LitPath)));
        }

        [UnityTest]
        public IEnumerator Bake_RestoresOpenScenes() {
            MakePrefab(LitPath, LightmapBakeType.Baked);
            MakeScene(UserScenePath, null);
            Scene _user = EditorSceneManager.OpenScene(UserScenePath, OpenSceneMode.Additive);
            SceneManager.SetActiveScene(_user);
            AssertNoDirtyScenes();

            yield return Bake(Request(LitPath));

            AssertSucceeded(reports[0]);
            Scene _restored = SceneManager.GetSceneByPath(UserScenePath);
            Assert.IsTrue(_restored.IsValid() && _restored.isLoaded, "The user's scene must be open again");
            Assert.AreEqual(UserScenePath, SceneManager.GetActiveScene().path);
            Assert.IsFalse(SceneManager.GetSceneByPath(BakeSession.TempScenePath).IsValid());
        }

        [UnityTest]
        public IEnumerator Bake_TempFolderRemoved() {
            MakePrefab(LitPath, LightmapBakeType.Baked);

            yield return Bake(Request(LitPath));

            AssertSucceeded(reports[0]);
            Assert.IsFalse(AssetDatabase.IsValidFolder(BakeSession.TempFolder));
            Assert.IsFalse(System.IO.Directory.Exists(BakeSession.TempFolder));
            Assert.IsFalse(BakeRecovery.TryLoadSetup(out _), "The pending scene setup must be cleared");
            Assert.AreEqual(1, SceneManager.sceneCount);
            Assert.IsTrue(string.IsNullOrEmpty(SceneManager.GetSceneAt(0).path), "An untitled setup comes back as a new untitled scene");
        }

        [UnityTest]
        public IEnumerator Bake_Environment_MixedConvertedAndWarned() {
            MakePrefab(BarePath, null);
            MakeEnvironment();
            SceneAsset _environment = AssetDatabase.LoadAssetAtPath<SceneAsset>(EnvironmentPath);
            string _environmentText = System.IO.File.ReadAllText(EnvironmentPath);

            yield return Bake(Request(BarePath, _environment));

            AssertSucceeded(reports[0]);
            List<string> _warnings = reports[0].Warnings;
            Assert.IsTrue(_warnings.Exists(_w => _w.Contains("'Sun'") && _w.Contains("Mixed")), "Missing the Mixed environment light warning: " + string.Join(" | ", _warnings));
            Assert.IsTrue(_warnings.Exists(_w => _w.Contains("'Fill'") && _w.Contains("Realtime")), "Missing the Realtime environment light warning: " + string.Join(" | ", _warnings));

            PrefabLightmaps _root = AssetRoot(BarePath);
            Assert.IsTrue(_root.HasBakeData);
            Assert.AreEqual(0, _root.Bake.lights.Length, "Environment lights never become part of the prefab's bake");
            Assert.Greater(MaxColor(_root.Bake.lightmaps[0].color), 0f, "The environment light must reach the prefab");
            Assert.IsNull(_root.Bake.lightmaps[0].shadowMask, "A converted environment light leaves no shadowmask channel behind");
            Assert.AreEqual(_environmentText, System.IO.File.ReadAllText(EnvironmentPath), "Only the temporary copy of the environment is changed");
        }

        [UnityTest]
        public IEnumerator Bake_OwnMixedLight_KeepsShadowmaskData() {
            MakePrefab(MixedPath, LightmapBakeType.Mixed);

            yield return Bake(Request(MixedPath));

            AssertSucceeded(reports[0]);
            PrefabLightmaps _root = AssetRoot(MixedPath);
            Assert.AreEqual(1, _root.Bake.lights.Length);
            Assert.AreEqual(LightmapBakeType.Mixed, _root.Bake.lights[0].bakeType);
            Assert.AreEqual(MixedLightingMode.Shadowmask, _root.Bake.lights[0].mixedMode);
            Assert.GreaterOrEqual(_root.Bake.lights[0].occlusionMaskChannel, 0);
        }

        [UnityTest]
        public IEnumerator Bake_Cancel_KeepsPreviousBake() {
            MakePrefab(LitPath, LightmapBakeType.Baked);
            yield return Bake(Request(LitPath));
            AssertSucceeded(reports[0]);

            PrefabLightmaps _before = AssetRoot(LitPath);
            string _bakeJson = JsonUtility.ToJson(_before.Bake);
            List<string> _guids = new List<string>();
            foreach (BakedLightmap _map in _before.Bake.lightmaps) _guids.Add(GuidOf(_map.color));

            reports = null;
            BakeSession.Start(new[] { Request(LitPath), Request(LitPath) }, _r => reports = _r);
            Assert.IsTrue(Lightmapping.isRunning, "The second bake must be running when it is cancelled");
            BakeSession.Cancel();
            Assert.IsFalse(BakeSession.IsRunning);
            yield return WaitForBake();
            yield return null;
            Assert.IsFalse(Lightmapping.isRunning);

            Assert.IsNotNull(reports);
            Assert.AreEqual(2, reports.Count);
            Assert.IsTrue(reports[0].Cancelled && !reports[0].Succeeded);
            Assert.IsTrue(reports[1].Cancelled && !reports[1].Succeeded, "The rest of the queue is cancelled too");
            PrefabLightmaps _after = AssetRoot(LitPath);
            Assert.AreEqual(_bakeJson, JsonUtility.ToJson(_after.Bake));
            for (int i = 0; i < _guids.Count; i++) Assert.AreEqual(_guids[i], GuidOf(_after.Bake.lightmaps[i].color));
            Assert.IsFalse(AssetDatabase.IsValidFolder(BakeSession.TempFolder));
            Assert.IsFalse(BakeRecovery.TryLoadSetup(out _));
        }

        [UnityTest]
        public IEnumerator Bake_Queue_TwoPrefabs() {
            MakePrefab(LitPath, LightmapBakeType.Baked);
            MakePrefab(MixedPath, LightmapBakeType.Mixed);

            yield return Bake(Request(LitPath), Request(MixedPath));

            Assert.AreEqual(2, reports.Count);
            AssertSucceeded(reports[0]);
            AssertSucceeded(reports[1]);
            Assert.AreEqual(LitPath, reports[0].PrefabPath);
            Assert.AreEqual(MixedPath, reports[1].PrefabPath);
            Assert.IsTrue(AssetRoot(LitPath).HasBakeData);
            Assert.IsTrue(AssetRoot(MixedPath).HasBakeData);
            Assert.IsFalse(AssetDatabase.IsValidFolder(BakeSession.TempFolder));
        }

        [UnityTest]
        public IEnumerator Bake_RootWithoutComponent_ReportsError() {
            MakePrefab(NoComponentPath, LightmapBakeType.Baked, false);

            yield return Bake(Request(NoComponentPath));

            Assert.AreEqual(1, reports.Count);
            Assert.IsFalse(reports[0].Succeeded);
            StringAssert.Contains("has no PrefabLightmaps component", reports[0].Error);
            Assert.IsFalse(AssetDatabase.IsValidFolder(LightmapFileWriter.FolderFor(NoComponentPath)));
            Assert.IsFalse(AssetDatabase.IsValidFolder(BakeSession.TempFolder));
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void Bake_FailureWithoutCallback_LogsOneWarning() {
            MakePrefab(NoComponentPath, LightmapBakeType.Baked, false);
            LogAssert.Expect(LogType.Warning, new Regex("has no PrefabLightmaps component"));

            BakeSession.Start(new[] { Request(NoComponentPath) }, null);

            Assert.IsFalse(BakeSession.IsRunning);
            Assert.IsNotNull(BakeReport.LastFor(AssetDatabase.AssetPathToGUID(NoComponentPath)).Error);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator Bake_NoLightmapsProduced_KeepsPreviousBake() {
            MakePrefab(LitPath, LightmapBakeType.Baked);
            yield return Bake(Request(LitPath));
            AssertSucceeded(reports[0]);

            PrefabLightmaps _before = AssetRoot(LitPath);
            string _bakeJson = JsonUtility.ToJson(_before.Bake);
            List<string> _guids = new List<string>();
            foreach (BakedLightmap _map in _before.Bake.lightmaps) _guids.Add(GuidOf(_map.color));

            cheap.bakedGI = false;
            yield return Bake(Request(LitPath));

            Assert.IsFalse(reports[0].Succeeded);
            Assert.IsNotNull(reports[0].Error);
            StringAssert.Contains("Contribute GI", reports[0].Error);
            PrefabLightmaps _after = AssetRoot(LitPath);
            Assert.AreEqual(_bakeJson, JsonUtility.ToJson(_after.Bake), "The previous bake data must stay");
            for (int i = 0; i < _guids.Count; i++) {
                Texture2D _color = _after.Bake.lightmaps[i].color;
                Assert.IsNotNull(_color, "The previous lightmap files must stay");
                Assert.AreEqual(_guids[i], GuidOf(_color));
            }
            Assert.IsFalse(AssetDatabase.IsValidFolder(BakeSession.TempFolder));
        }

        [UnityTest]
        public IEnumerator Bake_PrefabEditedDuringBake_FingerprintFromStart() {
            MakePrefab(LitPath, LightmapBakeType.Baked);
            Hash128 _atStart = BakeFingerprint.Compute(AssetRoot(LitPath), cheap, null);

            reports = null;
            BakeSession.Start(new[] { Request(LitPath) }, _r => reports = _r);
            Assert.IsTrue(BakeSession.IsRunning);
            GameObject _contents = PrefabUtility.LoadPrefabContents(LitPath);
            _contents.GetComponentInChildren<Light>().intensity = 5f;
            PrefabUtility.SaveAsPrefabAsset(_contents, LitPath);
            PrefabUtility.UnloadPrefabContents(_contents);
            yield return WaitForBake();

            AssertSucceeded(reports[0]);
            PrefabLightmaps _root = AssetRoot(LitPath);
            Assert.AreEqual(_atStart, _root.Bake.fingerprint, "The fingerprint describes what was baked");
            Assert.AreNotEqual(_root.Bake.fingerprint, BakeFingerprint.Compute(_root, cheap, null), "An edit made during the bake shows as outdated");
        }

        [UnityTest]
        public IEnumerator Bake_ModifiedSceneAtEnd_PromptCancelledKeepsScenes() {
            MakePrefab(LitPath, LightmapBakeType.Baked);
            MakeScene(UserScenePath, null);

            reports = null;
            BakeSession.Start(new[] { Request(LitPath) }, _r => reports = _r);
            Assert.IsTrue(BakeSession.IsRunning);
            Scene _temp = SceneManager.GetSceneByPath(BakeSession.TempScenePath);
            Assert.IsTrue(_temp.isLoaded);
            Assert.IsFalse(_temp.isDirty, "The prepared temporary scene is saved, so leaving the Editor asks nothing about it");

            // A scene opened and changed while the bake runs
            Scene _user = EditorSceneManager.OpenScene(UserScenePath, OpenSceneMode.Additive);
            SceneManager.MoveGameObjectToScene(new GameObject("Unsaved"), _user);
            EditorSceneManager.MarkSceneDirty(_user);
            Assert.IsTrue(_user.isDirty);

            Scene[] _asked = null;
            BakeSession.SkipSavePrompt = false;
            BakeSession.SaveModifiedScenes = _scenes => {
                _asked = _scenes;
                return false;
            };
            LogAssert.Expect(LogType.Warning, new Regex("left open"));
            yield return WaitForBake();

            Assert.IsNotNull(_asked, "The user must be asked to save the modified scene");
            Assert.AreEqual(1, _asked.Length);
            Assert.AreEqual(UserScenePath, _asked[0].path);
            Scene _after = SceneManager.GetSceneByPath(UserScenePath);
            Assert.IsTrue(_after.isLoaded && _after.isDirty, "The modified scene stays open with its changes");
            Assert.IsFalse(BakeSession.IsTempSceneOpen());
            Assert.IsFalse(AssetDatabase.IsValidFolder(BakeSession.TempFolder));
            Assert.IsFalse(BakeRecovery.TryLoadSetup(out _));
        }

        /// <summary> What an interrupted bake leaves behind: the temporary folder and the saved setup of a user scene </summary>
        private static void MakeLeftovers() {
            MakeScene(UserScenePath, null);
            AssetDatabase.CreateFolder("Assets", "__PrefabLightmapsBake__");
            AssetDatabase.CreateAsset(new Material(Shader.Find("Hidden/InternalErrorShader")), BakeSession.TempFolder + "/Leftover.mat");
            BakeRecovery.SaveSetup(new[] { new SceneSetup { path = UserScenePath, isLoaded = true, isActive = true } });
        }

        [UnityTest]
        public IEnumerator Bake_WithCleanPrefabStageOpen_ReopensStageWithBakedData() {
            MakePrefab(LitPath, LightmapBakeType.Baked);
            PrefabStage _stage = PrefabStageUtility.OpenPrefab(LitPath);
            Assert.IsNotNull(_stage);
            Assert.IsFalse(_stage.scene.isDirty);

            bool _finished = false;
            PrefabLightmapsEditor.StartBakes(new[] { Request(LitPath) }, () => _finished = true);
            double _deadline = EditorApplication.timeSinceStartup + TimeoutSeconds;
            while (!_finished && EditorApplication.timeSinceStartup < _deadline) yield return null;
            Assert.IsTrue(_finished, "The bake did not finish in time");

            Assert.IsTrue(AssetRoot(LitPath).HasBakeData);
            PrefabStage _after = PrefabStageUtility.GetCurrentPrefabStage();
            Assert.IsNotNull(_after, "Prefab Mode must be open again after the bake");
            Assert.AreEqual(LitPath, _after.assetPath);
            Assert.IsTrue(_after.prefabContentsRoot.GetComponent<PrefabLightmaps>().HasBakeData, "The reopened stage must hold the baked data");
            Assert.IsFalse(_after.scene.isDirty);
            StageUtility.GoToMainStage();
        }

        [Test]
        public void Recovery_LeftoverFolder_Deleted() {
            MakeLeftovers();
            LogAssert.Expect(LogType.Warning, new Regex("interrupted"));

            BakeRecovery.Run();

            Assert.IsFalse(AssetDatabase.IsValidFolder(BakeSession.TempFolder));
            Assert.IsFalse(BakeRecovery.TryLoadSetup(out _));
            Assert.AreEqual(UserScenePath, SceneManager.GetActiveScene().path, "The saved scene setup must be restored");
        }

        [Test]
        public void Recovery_WhilePlayModeStarts_DeferredToEditMode() {
            MakeLeftovers();
            BakeRecovery.IsPlayingOrChangingMode = () => true;

            BakeRecovery.Run();

            Assert.IsTrue(AssetDatabase.IsValidFolder(BakeSession.TempFolder), "Nothing is touched while Play mode starts");
            Assert.IsTrue(BakeRecovery.TryLoadSetup(out _));
            Assert.IsTrue(string.IsNullOrEmpty(SceneManager.GetActiveScene().path));

            BakeRecovery.IsPlayingOrChangingMode = BakeRecovery.DefaultIsPlayingOrChangingMode;
            LogAssert.Expect(LogType.Warning, new Regex("interrupted"));
            BakeRecovery.OnPlayModeStateChanged(PlayModeStateChange.EnteredEditMode);

            Assert.IsFalse(AssetDatabase.IsValidFolder(BakeSession.TempFolder));
            Assert.IsFalse(BakeRecovery.TryLoadSetup(out _));
            Assert.AreEqual(UserScenePath, SceneManager.GetActiveScene().path);
        }

        [Test]
        public void Stall_NotArmedUntilRunningSeen_StartTimeout() {
            BakeSession.ResetProgress(100.0);

            Assert.IsNull(BakeSession.CheckStall(false, 100.0 + BakeSession.StallSeconds + 1.0), "A bake that has not started yet is not stalled");
            Assert.IsNull(BakeSession.CheckStall(false, 100.0 + BakeSession.StartTimeoutSeconds - 0.5));
            StringAssert.Contains("did not start", BakeSession.CheckStall(false, 100.0 + BakeSession.StartTimeoutSeconds));
        }

        [Test]
        public void Stall_AfterRunning_WaitsStallSeconds() {
            BakeSession.ResetProgress(0.0);

            Assert.IsNull(BakeSession.CheckStall(true, 1.0));
            Assert.IsNull(BakeSession.CheckStall(false, 2.0), "Stopped: the stall clock starts");
            Assert.IsNull(BakeSession.CheckStall(false, 2.0 + BakeSession.StallSeconds - 0.5), "Compressing and importing may take a while");
            Assert.IsNull(BakeSession.CheckStall(true, 2.0 + BakeSession.StallSeconds - 0.25), "Running again resets the clock");
            Assert.IsNull(BakeSession.CheckStall(false, 100.0));
            Assert.IsNull(BakeSession.CheckStall(false, 100.0 + BakeSession.StallSeconds - 0.5));
            StringAssert.Contains("stopped", BakeSession.CheckStall(false, 100.0 + BakeSession.StallSeconds));
            Assert.Greater(BakeSession.StallSeconds, 2.0);
        }

        [UnityTest]
        public IEnumerator Bake_EnteringPlayMode_CancelsAndRestores() {
            MakePrefab(LitPath, LightmapBakeType.Baked);
            MakeScene(UserScenePath, null);
            Scene _user = EditorSceneManager.OpenScene(UserScenePath, OpenSceneMode.Additive);
            SceneManager.SetActiveScene(_user);
            AssertNoDirtyScenes();

            reports = null;
            BakeSession.Start(new[] { Request(LitPath) }, _r => reports = _r);
            Assert.IsTrue(Lightmapping.isRunning);
            Assert.AreEqual(BakeSession.TempScenePath, SceneManager.GetActiveScene().path);

            BakeSession.OnPlayModeStateChanged(PlayModeStateChange.ExitingEditMode);

            Assert.IsFalse(BakeSession.IsRunning);
            Assert.IsNotNull(reports);
            Assert.IsTrue(reports[0].Cancelled);
            Assert.AreEqual(UserScenePath, SceneManager.GetActiveScene().path, "The user's scenes are back before Play starts");
            Assert.IsFalse(AssetDatabase.IsValidFolder(BakeSession.TempFolder));
            Assert.IsFalse(BakeRecovery.TryLoadSetup(out _));
            yield return null;
            Assert.IsFalse(Lightmapping.isRunning);
            Assert.IsFalse(AssetRoot(LitPath).HasBakeData);
        }

        [Test]
        public void FromOpenScenes_StructuralOverrides_Refused() {
            MakePrefab(LitPath, LightmapBakeType.Baked);
            MakeScene(OpenScenePath, _scene => {
                GameObject _go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(LitPath), _scene);
                new GameObject("Added").transform.SetParent(_go.transform, false);
            });
            Scene _open = EditorSceneManager.OpenScene(OpenScenePath, OpenSceneMode.Additive);
            PrefabLightmaps _instance = _open.GetRootGameObjects()[0].GetComponent<PrefabLightmaps>();

            BakeReport _report = null;
            BakeSession.StartFromOpenScenes(_instance, _r => _report = _r);

            Assert.IsFalse(BakeSession.IsRunning);
            Assert.IsFalse(Lightmapping.isRunning, "Nothing is baked");
            Assert.IsNotNull(_report);
            Assert.IsFalse(_report.Succeeded);
            StringAssert.Contains("Apply or revert", _report.Error);
            Assert.IsFalse(AssetRoot(LitPath).HasBakeData);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator FromOpenScenes_WritesSourceAsset() {
            MakePrefab(LitPath, LightmapBakeType.Baked);
            MakeScene(OpenScenePath, _scene => {
                GameObject _go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(LitPath), _scene);
                _go.transform.position = new Vector3(5f, 0f, -3f);
                Lightmapping.lightingSettings = cheap;
            });
            Scene _open = EditorSceneManager.OpenScene(OpenScenePath, OpenSceneMode.Additive);
            SceneManager.SetActiveScene(_open);
            for (int i = SceneManager.sceneCount - 1; i >= 0; i--) {
                Scene _scene = SceneManager.GetSceneAt(i);
                if (_scene != _open) EditorSceneManager.CloseScene(_scene, true);
            }
            PrefabLightmaps _instance = _open.GetRootGameObjects()[0].GetComponent<PrefabLightmaps>();
            AssertNoDirtyScenes();

            BakeReport _report = null;
            BakeSession.StartFromOpenScenes(_instance, _r => _report = _r);
            yield return WaitForBake();

            AssertSucceeded(_report);
            Assert.IsTrue(AssetRoot(LitPath).HasBakeData, "The bake goes to the prefab asset");
            Assert.AreEqual(2, AssetRoot(LitPath).Bake.renderers.Length);
            Assert.AreEqual(1, SceneManager.sceneCount, "The open scenes stay as they were");
            Assert.AreEqual(OpenScenePath, SceneManager.GetActiveScene().path);
            Assert.IsFalse(AssetDatabase.IsValidFolder(BakeSession.TempFolder), "No temporary scene is used");
        }
    }
}
