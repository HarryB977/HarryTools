#if UNITY_EDITOR
using System.Collections.Generic;
using HarryTools.PrefabLightmaps.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HarryTools.PrefabLightmaps.Tests {
    /// <summary>
    /// Bakes the assets the end-to-end tests need while the Editor is still in Edit mode. A bake cannot start from Play mode,
    /// so this runs before the test run, and uses the same steps and order as <see cref="BakeSession"/>
    /// </summary>
    internal static class E2EFixtures {
        // ==================== VARIABLES ===================
        public const string Root = "Assets/__PrefabLightmapsTests__";
        public const string Folder = Root + "/E2E";
        public const string PrefabPath = Folder + "/Baked.prefab";
        public const string ScenePath = Folder + "/BakedScene.unity";

        private const string SettingsPath = Folder + "/Cheap.lighting";
        private const string TempScenePath = Folder + "/BakeTemp.unity";

        // ==================== METHODS ====================
        public static void Build() {
            Delete();
            if (!AssetDatabase.IsValidFolder(Root)) AssetDatabase.CreateFolder("Assets", "__PrefabLightmapsTests__");
            AssetDatabase.CreateFolder(Root, "E2E");

            LightingSettings _cheap = new LightingSettings {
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
            AssetDatabase.CreateAsset(_cheap, SettingsPath);

            // A bake covers every open scene, so each fixture is baked alone and the open scenes come back afterwards
            AssertNoModifiedScenes();
            SceneSetup[] _setup = EditorSceneManager.GetSceneManagerSetup();
            try {
                MakePrefab();
                BakePrefab(_cheap);
                BakeScene(_cheap);
            } finally {
                BakeRecovery.RestoreSetup(_setup);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
            }
        }

        public static void Delete() {
            if (AssetDatabase.IsValidFolder(Folder)) AssetDatabase.DeleteAsset(Folder);
            if (AssetDatabase.IsValidFolder(Root) && System.IO.Directory.GetFileSystemEntries(Root).Length == 0) AssetDatabase.DeleteAsset(Root);
        }

        // ==================== HELPERS ====================
        private static GameObject AddPrimitive(PrimitiveType _type, Transform _parent, Vector3 _position) {
            GameObject _go = GameObject.CreatePrimitive(_type);
            _go.transform.SetParent(_parent, false);
            _go.transform.localPosition = _position;
            GameObjectUtility.SetStaticEditorFlags(_go, StaticEditorFlags.ContributeGI);
            return _go;
        }

        private static void AddBakedLight(Transform _parent, Vector3 _position) {
            GameObject _lightObject = new GameObject("Light");
            _lightObject.transform.SetParent(_parent, false);
            _lightObject.transform.localPosition = _position;
            Light _light = _lightObject.AddComponent<Light>();
            _light.type = LightType.Point;
            _light.range = 10f;
            _light.intensity = 2f;
            _light.lightmapBakeType = LightmapBakeType.Baked;
        }

        private static void MakePrefab() {
            Scene _preview = EditorSceneManager.NewPreviewScene();
            try {
                GameObject _root = new GameObject("Baked");
                SceneManager.MoveGameObjectToScene(_root, _preview);
                _root.AddComponent<PrefabLightmaps>();
                AddPrimitive(PrimitiveType.Plane, _root.transform, Vector3.zero);
                AddPrimitive(PrimitiveType.Cube, _root.transform, new Vector3(0f, 0.5f, 0f));
                AddBakedLight(_root.transform, new Vector3(1f, 3f, 1f));
                PrefabUtility.SaveAsPrefabAsset(_root, PrefabPath);
            } finally {
                EditorSceneManager.ClosePreviewScene(_preview);
            }
        }

        /// <summary>
        /// Opens a saved scene alone, because an unsaved one has nowhere to write lighting data. Replacing the open scenes
        /// asks nothing: they were checked to have no changes
        /// </summary>
        private static Scene OpenSavedScene(string _path) {
            System.IO.File.WriteAllText(_path, "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n");
            AssetDatabase.ImportAsset(_path, ImportAssetOptions.ForceSynchronousImport);
            AssertNoModifiedScenes();
            return EditorSceneManager.OpenScene(_path, OpenSceneMode.Single);
        }

        private static void AssertNoModifiedScenes() {
            for (int i = 0; i < SceneManager.sceneCount; i++) {
                Scene _scene = SceneManager.GetSceneAt(i);
                if (_scene.isDirty) throw new System.InvalidOperationException($"Scene '{_scene.name}' has unsaved changes. Save it before running the end-to-end tests.");
            }
        }

        private static void BakePrefab(LightingSettings _cheap) {
            Scene _scene = OpenSavedScene(TempScenePath);
            try {
                Lightmapping.lightingDataAsset = null;
                Lightmapping.lightingSettings = _cheap;

                GameObject _prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
                GameObject _instance = (GameObject)PrefabUtility.InstantiatePrefab(_prefab, _scene);
                Assert.IsTrue(EditorSceneManager.SaveScene(_scene, TempScenePath));
                Assert.IsTrue(Lightmapping.Bake(), "The fixture prefab bake failed");

                List<CollectedBake> _bakes = BakeCollector.Collect(_instance.GetComponent<PrefabLightmaps>(), LightmapSettings.lightmaps);
                PrefabBakeWriter.Validate(PrefabPath, _bakes);

                List<LightmapData> _sources = new List<LightmapData>();
                HashSet<Texture2D> _seen = new HashSet<Texture2D>();
                for (int i = 0; i < _bakes.Count; i++) {
                    for (int m = 0; m < _bakes[i].SourceMaps.Count; m++) {
                        LightmapData _map = _bakes[i].SourceMaps[m];
                        if (_seen.Add(_map.lightmapColor)) _sources.Add(_map);
                    }
                }
                Assert.Greater(_sources.Count, 0, "The fixture prefab received no lightmap");

                Hash128 _fingerprint = BakeFingerprint.Compute(PrefabRoot(), _cheap, null);
                Dictionary<Texture2D, BakedLightmap> _written = LightmapFileWriter.Write(PrefabPath, _sources);
                PrefabBakeWriter.Write(PrefabPath, _bakes, _written, _fingerprint);
            } finally {
                CloseScene(_scene);
                AssetDatabase.DeleteAsset(TempScenePath);
                AssetDatabase.DeleteAsset(Folder + "/BakeTemp");
            }
        }

        private static PrefabLightmaps PrefabRoot() => AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath).GetComponent<PrefabLightmaps>();

        /// <summary> A cube and a light in a scene that keeps its own lighting data </summary>
        private static void BakeScene(LightingSettings _cheap) {
            Scene _scene = OpenSavedScene(ScenePath);
            try {
                Lightmapping.lightingDataAsset = null;
                Lightmapping.lightingSettings = _cheap;

                GameObject _root = new GameObject("SceneRoot");
                SceneManager.MoveGameObjectToScene(_root, _scene);
                AddPrimitive(PrimitiveType.Plane, _root.transform, new Vector3(20f, 0f, 0f));
                AddPrimitive(PrimitiveType.Cube, _root.transform, new Vector3(20f, 0.5f, 0f));
                AddBakedLight(_root.transform, new Vector3(21f, 3f, 1f));

                Assert.IsTrue(EditorSceneManager.SaveScene(_scene, ScenePath));
                Assert.IsTrue(Lightmapping.Bake(), "The fixture scene bake failed");
                Assert.IsTrue(EditorSceneManager.SaveScene(_scene, ScenePath));
            } finally {
                CloseScene(_scene);
            }
        }

        /// <summary> The fixture scene is the only one open, so it is replaced by an empty scene. Its changes are not needed </summary>
        private static void CloseScene(Scene _scene) {
            if (!_scene.IsValid() || !_scene.isLoaded) return;
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }
    }
}
#endif
