#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;

namespace HarryTools.PrefabLightmaps.Tests {
    /// <summary> Instances of a really baked prefab, with the fixtures produced in Edit mode by <see cref="E2EFixtures"/> </summary>
    public class EndToEndTests : IPrebuildSetup, IPostBuildCleanup {
        // ==================== VARIABLES ===================
        private const int InstanceCount = 20;
        private const int BudgetRenderers = 200;
        private const double BudgetMilliseconds = 1.0;
        private const int BudgetRuns = 5;

        private readonly List<Object> created = new List<Object>();
        private GameObject prefab;
        private PrefabLightmapsBake bake;

        // ==================== SETUP ====================
        public void Setup() {
            E2EFixtures.Build();
        }

        public void Cleanup() {
            E2EFixtures.Delete();
        }

        [SetUp]
        public void SetUp() {
            LightmapRegistry.Reset();
            LightmapSettings.lightmaps = new LightmapData[0];
            prefab = AssetDatabase.LoadAssetAtPath<GameObject>(E2EFixtures.PrefabPath);
            Assert.IsNotNull(prefab, "The baked prefab fixture is missing");
            bake = prefab.GetComponent<PrefabLightmaps>().Bake;
            Assert.IsNotNull(bake);
            Assert.IsFalse(bake.IsEmpty, "The fixture prefab holds no bake data");
        }

        [UnityTearDown]
        public IEnumerator TearDown() {
            for (int i = 0; i < created.Count; i++) {
                if (created[i] != null) Object.DestroyImmediate(created[i]);
            }
            created.Clear();

            Scene _scene = SceneManager.GetSceneByPath(E2EFixtures.ScenePath);
            if (_scene.isLoaded) yield return SceneManager.UnloadSceneAsync(_scene);
            yield return null;

            LightmapSettings.lightmaps = new LightmapData[0];
            LightmapRegistry.Reset();
        }

        // ==================== HELPERS ====================
        private GameObject Spawn() {
            GameObject _instance = Object.Instantiate(prefab);
            created.Add(_instance);
            return _instance;
        }

        private static int CountEntries(Texture2D _color) {
            LightmapData[] _data = LightmapSettings.lightmaps;
            int _count = 0;
            for (int i = 0; i < _data.Length; i++) {
                if (_data[i].lightmapColor == _color) _count++;
            }
            return _count;
        }

        /// <summary> Every baked renderer of the instance points at the entry that holds the texture its bake data names </summary>
        private void AssertPointsAtOwnTextures(GameObject _instance) {
            PrefabLightmaps _component = _instance.GetComponent<PrefabLightmaps>();
            Assert.IsTrue(_component.IsApplied);

            BakedRenderer[] _renderers = _component.Bake.renderers;
            Assert.Greater(_renderers.Length, 0);
            LightmapData[] _data = LightmapSettings.lightmaps;
            for (int i = 0; i < _renderers.Length; i++) {
                int _index = _renderers[i].renderer.lightmapIndex;
                Assert.GreaterOrEqual(_index, 0);
                Assert.Less(_index, _data.Length);
                Assert.AreEqual(_component.Bake.lightmaps[_renderers[i].lightmap].color, _data[_index].lightmapColor);
            }
        }

        // ==================== TESTS ====================
        [UnityTest]
        public IEnumerator E2E_InstantiateMany_SameEntries() {
            Texture2D _color = bake.lightmaps[0].color;
            GameObject[] _instances = new GameObject[InstanceCount];
            for (int i = 0; i < InstanceCount; i++) _instances[i] = Spawn();
            yield return null;

            Assert.AreEqual(1, CountEntries(_color), "Twenty instances share one entry");
            Assert.AreEqual(bake.lightmaps.Length, LightmapSettings.lightmaps.Length);
            for (int i = 0; i < InstanceCount; i++) AssertPointsAtOwnTextures(_instances[i]);
        }

        [UnityTest]
        public IEnumerator E2E_DestroyAll_TexturesUnreferenced() {
            GameObject[] _instances = new GameObject[InstanceCount];
            for (int i = 0; i < InstanceCount; i++) _instances[i] = Spawn();
            yield return null;
            Assert.AreEqual(1, CountEntries(bake.lightmaps[0].color));

            for (int i = 0; i < InstanceCount; i++) Object.Destroy(_instances[i]);
            yield return null;

            for (int i = 0; i < bake.lightmaps.Length; i++) {
                Assert.AreEqual(0, CountEntries(bake.lightmaps[i].color), $"Lightmap {i} is still referenced");
            }
        }

        [UnityTest]
        public IEnumerator E2E_AdditiveBakedScene_BothCorrect() {
            GameObject _instance = Spawn();
            yield return null;
            AssertPointsAtOwnTextures(_instance);

            AsyncOperation _load = EditorSceneManager.LoadSceneAsyncInPlayMode(E2EFixtures.ScenePath, new LoadSceneParameters(LoadSceneMode.Additive));
            yield return _load;
            yield return null;

            Scene _scene = SceneManager.GetSceneByPath(E2EFixtures.ScenePath);
            Assert.IsTrue(_scene.isLoaded);
            Renderer _sceneRenderer = null;
            foreach (GameObject _root in _scene.GetRootGameObjects()) {
                _sceneRenderer = _root.GetComponentInChildren<MeshRenderer>();
                if (_sceneRenderer != null) break;
            }
            Assert.IsNotNull(_sceneRenderer);

            LightmapData[] _data = LightmapSettings.lightmaps;
            Assert.GreaterOrEqual(_sceneRenderer.lightmapIndex, 0, "The scene renderer lost its lightmap");
            Assert.Less(_sceneRenderer.lightmapIndex, _data.Length);
            Texture2D _sceneColor = _data[_sceneRenderer.lightmapIndex].lightmapColor;
            Assert.IsNotNull(_sceneColor);
            Assert.AreNotEqual(bake.lightmaps[0].color, _sceneColor, "The scene renderer points at the prefab lightmap");
            AssertPointsAtOwnTextures(_instance);

            yield return SceneManager.UnloadSceneAsync(_scene);
            yield return null;

            AssertPointsAtOwnTextures(_instance);
            Assert.AreEqual(1, CountEntries(bake.lightmaps[0].color));
        }

        [UnityTest]
        public IEnumerator E2E_ApplyCost_UnderBudget() {
            Texture2D _warmTexture = new Texture2D(4, 4);
            Texture2D _texture = new Texture2D(4, 4);
            created.Add(_warmTexture);
            created.Add(_texture);
            // The bake's mode matches the scene's, so no mismatch warning is logged inside the timed region
            LightmapsMode _previousMode = LightmapSettings.lightmapsMode;
            LightmapSettings.lightmapsMode = LightmapsMode.NonDirectional;

            try {
                // The first Apply pays for code paths that load once, which is not what the budget is about
                PrefabLightmaps _warm = BuildHeavy(1, _warmTexture);
                _warm.Apply();
                _warm.Release();

                PrefabLightmaps _heavy = BuildHeavy(BudgetRenderers, _texture);
                double[] _runs = new double[BudgetRuns];
                for (int i = 0; i < BudgetRuns; i++) {
                    Stopwatch _watch = Stopwatch.StartNew();
                    _heavy.Apply();
                    _watch.Stop();
                    _runs[i] = _watch.Elapsed.TotalMilliseconds;

                    Assert.IsTrue(_heavy.IsApplied);
                    // The root was never active, so Unity would not call OnDestroy and the lightmaps would stay applied
                    _heavy.Release();
                }

                LogAssert.NoUnexpectedReceived();
                Assert.AreEqual(0, LightmapSettings.lightmaps.Length);

                System.Array.Sort(_runs);
                double _median = _runs[BudgetRuns / 2];
                Debug.Log($"[PrefabLightmaps] Apply of {BudgetRenderers} renderers: median {_median:F3} ms of {BudgetRuns} runs (min {_runs[0]:F3}, max {_runs[BudgetRuns - 1]:F3})");
                Assert.Less(_median, BudgetMilliseconds, $"Apply took {_median:F3} ms");
            } finally {
                LightmapSettings.lightmapsMode = _previousMode;
            }
            yield return null;
        }

        private PrefabLightmaps BuildHeavy(int _count, Texture2D _texture) {
            GameObject _root = new GameObject("Heavy");
            created.Add(_root);
            _root.SetActive(false);

            BakedRenderer[] _renderers = new BakedRenderer[_count];
            for (int i = 0; i < _count; i++) {
                GameObject _cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                _cube.transform.SetParent(_root.transform, false);
                _renderers[i] = new BakedRenderer { renderer = _cube.GetComponent<Renderer>(), lightmap = 0, scaleOffset = new Vector4(1f, 1f, 0f, 0f) };
            }

            PrefabLightmaps _component = _root.AddComponent<PrefabLightmaps>();
            _component.Bake = new PrefabLightmapsBake {
                lightmaps = new[] { new BakedLightmap { color = _texture } },
                renderers = _renderers,
                mode = LightmapsMode.NonDirectional
            };
            return _component;
        }
    }
}
#endif
