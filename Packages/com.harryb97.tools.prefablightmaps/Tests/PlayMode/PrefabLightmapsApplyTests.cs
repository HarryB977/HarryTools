using System.Collections;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

namespace HarryTools.PrefabLightmaps.Tests {
    public class PrefabLightmapsApplyTests
#if UNITY_EDITOR
        : IPrebuildSetup, IPostBuildCleanup
#endif
    {
        // ==================== VARIABLES ===================
        private const string TempFolder = "Assets/__PrefabLightmapsTests__";
        private const string EmptyScenePath = TempFolder + "/Empty.unity";

        private readonly System.Collections.Generic.List<Object> created = new System.Collections.Generic.List<Object>();
        private Texture2D texA;
        private Texture2D texB;
        private LightmapsMode previousMode;

        // ==================== SETUP ====================
#if UNITY_EDITOR
        public void Setup() {
            if (!AssetDatabase.IsValidFolder(TempFolder)) AssetDatabase.CreateFolder("Assets", "__PrefabLightmapsTests__");
            Scene _scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            EditorSceneManager.SaveScene(_scene, EmptyScenePath);
            EditorSceneManager.CloseScene(_scene, true);
            AssetDatabase.Refresh();
        }

        public void Cleanup() {
            AssetDatabase.DeleteAsset(TempFolder);
        }
#endif

        [SetUp]
        public void SetUp() {
            LightmapRegistry.Reset();
            previousMode = LightmapSettings.lightmapsMode;
            LightmapSettings.lightmaps = new LightmapData[0];
            texA = Track(new Texture2D(4, 4));
            texB = Track(new Texture2D(4, 4));
        }

        [TearDown]
        public void TearDown() {
            for (int i = 0; i < created.Count; i++) {
                if (created[i] != null) Object.DestroyImmediate(created[i]);
            }
            created.Clear();
            LightmapSettings.lightmaps = new LightmapData[0];
            LightmapSettings.lightmapsMode = previousMode;
            LightmapRegistry.Reset();
        }

        // ==================== HELPERS ====================
        private T Track<T>(T _object) where T : Object {
            created.Add(_object);
            return _object;
        }

        // Inactive root with two cubes, one light and a bake assigned by hand
        private GameObject Build(out PrefabLightmaps _component, bool _applyOnEnable = true) {
            GameObject _root = Track(new GameObject("Root"));
            _root.SetActive(false);

            Renderer _r0 = Cube(_root, "A");
            Renderer _r1 = Cube(_root, "B");
            GameObject _lightObject = new GameObject("Light");
            _lightObject.transform.SetParent(_root.transform, false);
            Light _light = _lightObject.AddComponent<Light>();

            _component = _root.AddComponent<PrefabLightmaps>();
            if (!_applyOnEnable) {
                typeof(PrefabLightmaps).GetField("applyOnEnable", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(_component, false);
            }

            _component.Bake = new PrefabLightmapsBake {
                lightmaps = new[] {
                    new BakedLightmap { color = texA },
                    new BakedLightmap { color = texB }
                },
                renderers = new[] {
                    new BakedRenderer { renderer = _r0, lightmap = 0, scaleOffset = new Vector4(0.5f, 0.5f, 0.25f, 0.75f) },
                    new BakedRenderer { renderer = _r1, lightmap = 1, scaleOffset = new Vector4(1f, 1f, 0f, 0f) }
                },
                lights = new[] {
                    new BakedLight {
                        light = _light,
                        bakeType = LightmapBakeType.Mixed,
                        mixedMode = MixedLightingMode.Shadowmask,
                        occlusionMaskChannel = 2,
                        probeOcclusionLightIndex = 1
                    }
                },
                mode = LightmapsMode.NonDirectional
            };
            return _root;
        }

        private Renderer Cube(GameObject _parent, string _name) {
            GameObject _cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _cube.name = _name;
            _cube.transform.SetParent(_parent.transform, false);
            return _cube.GetComponent<Renderer>();
        }

        private static Renderer RendererOf(GameObject _root, string _name) => _root.transform.Find(_name).GetComponent<Renderer>();

        private static bool SettingsReference(Texture2D _texture) {
            LightmapData[] _data = LightmapSettings.lightmaps;
            for (int i = 0; i < _data.Length; i++) {
                if (_data[i].lightmapColor == _texture) return true;
            }
            return false;
        }

        // ==================== TESTS ====================
        [Test]
        public void Apply_AssignsIndicesAndOffsets() {
            GameObject _root = Build(out PrefabLightmaps _component);
            _root.SetActive(true);

            Renderer _a = RendererOf(_root, "A");
            Renderer _b = RendererOf(_root, "B");
            LightmapData[] _data = LightmapSettings.lightmaps;
            Assert.AreEqual(2, _data.Length);
            Assert.AreSame(texA, _data[_a.lightmapIndex].lightmapColor);
            Assert.AreSame(texB, _data[_b.lightmapIndex].lightmapColor);
            Assert.AreEqual(new Vector4(0.5f, 0.5f, 0.25f, 0.75f), _a.lightmapScaleOffset);
            Assert.AreEqual(new Vector4(1f, 1f, 0f, 0f), _b.lightmapScaleOffset);
            Assert.IsTrue(_component.IsApplied);
        }

        [Test]
        public void Apply_SetsLightBakingOutput() {
            GameObject _root = Build(out _);
            _root.SetActive(true);

            LightBakingOutput _output = _root.GetComponentInChildren<Light>().bakingOutput;
            Assert.IsTrue(_output.isBaked);
            Assert.AreEqual(LightmapBakeType.Mixed, _output.lightmapBakeType);
            Assert.AreEqual(MixedLightingMode.Shadowmask, _output.mixedLightingMode);
            Assert.AreEqual(2, _output.occlusionMaskChannel);
            Assert.AreEqual(1, _output.probeOcclusionLightIndex);
        }

        [Test]
        public void Apply_Twice_CountsOnce() {
            GameObject _root = Build(out PrefabLightmaps _component);
            _root.SetActive(true);
            Assert.AreEqual(1, LightmapRegistry.RefCount(texA));

            _root.SetActive(false);
            _root.SetActive(true);
            _component.Apply();

            Assert.AreEqual(1, LightmapRegistry.RefCount(texA));
            Assert.AreEqual(1, LightmapRegistry.RefCount(texB));
        }

        [UnityTest]
        public IEnumerator Destroy_ReleasesTexture() {
            GameObject _root = Build(out _);
            _root.SetActive(true);
            Assert.AreEqual(1, LightmapRegistry.RefCount(texA));

            Object.Destroy(_root);
            yield return null;

            Assert.AreEqual(0, LightmapRegistry.RefCount(texA));
            Assert.AreEqual(0, LightmapRegistry.RefCount(texB));
            Assert.IsFalse(SettingsReference(texA));
            Assert.IsFalse(SettingsReference(texB));
        }

        [UnityTest]
        public IEnumerator TwoInstances_ShareEntries() {
            GameObject _template = Build(out _);
            GameObject _first = Object.Instantiate(_template);
            GameObject _second = Object.Instantiate(_template);
            Track(_first);
            Track(_second);
            _first.SetActive(true);
            _second.SetActive(true);

            Assert.AreEqual(2, LightmapRegistry.RefCount(texA));
            Assert.AreEqual(2, LightmapSettings.lightmaps.Length);
            Assert.AreEqual(RendererOf(_first, "A").lightmapIndex, RendererOf(_second, "A").lightmapIndex);

            Object.Destroy(_first);
            yield return null;

            Assert.AreEqual(1, LightmapRegistry.RefCount(texA));
            Assert.IsTrue(SettingsReference(texA));
        }

        [Test]
        public void Apply_IntoEmptyArray_SetsBakeMode() {
            LightmapSettings.lightmapsMode = LightmapsMode.CombinedDirectional;
            GameObject _root = Build(out PrefabLightmaps _component, false);

            _component.Apply();

            Assert.IsTrue(_component.IsApplied);
            Assert.AreEqual(LightmapsMode.NonDirectional, LightmapSettings.lightmapsMode);
            LogAssert.NoUnexpectedReceived();
            // The root was never active, so Unity would not call OnDestroy and the instance would stay registered
            _component.Release();
        }

        [UnityTest]
        public IEnumerator Apply_TwoInstancesMismatchingMode_WarnsOnce() {
            LightmapSettings.lightmaps = new[] { new LightmapData { lightmapColor = Track(new Texture2D(4, 4)) } };
            LightmapSettings.lightmapsMode = LightmapsMode.CombinedDirectional;
            GameObject _template = Build(out _);
            GameObject _first = Track(Object.Instantiate(_template));
            GameObject _second = Track(Object.Instantiate(_template));

            LogAssert.Expect(LogType.Warning, new Regex("mismatch.*NonDirectional.*CombinedDirectional"));
            _first.SetActive(true);
            _second.SetActive(true);
            yield return null;

            Assert.IsTrue(_first.GetComponent<PrefabLightmaps>().IsApplied);
            Assert.IsTrue(_second.GetComponent<PrefabLightmaps>().IsApplied);
            Assert.AreEqual(LightmapsMode.CombinedDirectional, LightmapSettings.lightmapsMode, "The scene's lightmaps keep their mode");
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator Release_TexturesDestroyedFirst_FreesEntries() {
            GameObject _root = Build(out PrefabLightmaps _component);
            _root.SetActive(true);
            Assert.AreEqual(2, LightmapSettings.lightmaps.Length);

            Object.DestroyImmediate(texA);
            Object.DestroyImmediate(texB);
            Object.Destroy(_root);
            yield return null;

            Assert.IsFalse(LightmapRegistry.IsOwned(texA), "The entry of a destroyed texture must be freed");
            Assert.IsFalse(LightmapRegistry.IsOwned(texB));
            Assert.AreEqual(0, LightmapRegistry.RefCount(texA));
            Assert.AreEqual(0, LightmapSettings.lightmaps.Length, "The freed slots at the end must be trimmed");
        }

        [Test]
        public void Apply_MissingTexture_WarnsAndLeavesSettingsUntouched() {
            GameObject _root = Build(out PrefabLightmaps _component);
            Object.DestroyImmediate(texB);
            LightmapData[] _before = LightmapSettings.lightmaps;

            LogAssert.Expect(LogType.Warning, new Regex("PrefabLightmaps"));
            _root.SetActive(true);
            _component.Apply();

            Assert.IsFalse(_component.IsApplied);
            Assert.AreEqual(_before.Length, LightmapSettings.lightmaps.Length);
            Assert.IsFalse(SettingsReference(texA));
            Assert.AreEqual(0, LightmapRegistry.RefCount(texA));
        }

        [Test]
        public void Apply_DestroyedRenderer_SkipsIt() {
            GameObject _root = Build(out PrefabLightmaps _component);
            Object.DestroyImmediate(RendererOf(_root, "A").gameObject);

            Assert.DoesNotThrow(() => _root.SetActive(true));

            Assert.IsTrue(_component.IsApplied);
            LightmapData[] _data = LightmapSettings.lightmaps;
            Assert.AreSame(texB, _data[RendererOf(_root, "B").lightmapIndex].lightmapColor);
        }

        [UnityTest]
        public IEnumerator ApplyOnEnableFalse_NotApplied_ReleaseNoOp() {
            GameObject _root = Build(out PrefabLightmaps _component, false);
            _root.SetActive(true);

            Assert.IsFalse(_component.IsApplied);
            Assert.AreEqual(0, LightmapSettings.lightmaps.Length);

            Object.Destroy(_root);
            yield return null;

            Assert.AreEqual(0, LightmapSettings.lightmaps.Length);
            Assert.AreEqual(0, LightmapRegistry.RefCount(texA));
        }

        [Test]
        public void SceneOwnedLightmap_PrefabWins() {
            LightmapSettings.lightmaps = new[] { new LightmapData { lightmapColor = Track(new Texture2D(4, 4)) } };
            GameObject _root = Build(out _);
            Renderer _a = RendererOf(_root, "A");
            _a.lightmapIndex = 0;

            _root.SetActive(true);

            Assert.AreSame(texA, LightmapSettings.lightmaps[_a.lightmapIndex].lightmapColor);
            Assert.AreEqual(1, _a.lightmapIndex);
        }

        [Test]
        public void ExternalArrayReplaced_Revalidate_ReapplesRenderers() {
            GameObject _root = Build(out _);
            _root.SetActive(true);
            Texture2D _foreign = Track(new Texture2D(4, 4));

            LightmapSettings.lightmaps = new[] { new LightmapData { lightmapColor = _foreign } };
            LightmapRegistry.Revalidate();

            LightmapData[] _data = LightmapSettings.lightmaps;
            Assert.AreSame(_foreign, _data[0].lightmapColor);
            Assert.AreSame(texA, _data[RendererOf(_root, "A").lightmapIndex].lightmapColor);
            Assert.AreSame(texB, _data[RendererOf(_root, "B").lightmapIndex].lightmapColor);
            Assert.AreEqual(1, LightmapRegistry.RefCount(texA));
            Assert.AreEqual(1, LightmapRegistry.RefCount(texB));
        }

#if UNITY_EDITOR
        [UnityTest]
        public IEnumerator LoadEmptySceneSingle_InstanceReapplied() {
            GameObject _root = Build(out PrefabLightmaps _component);
            Object.DontDestroyOnLoad(_root);
            _root.SetActive(true);
            Assert.IsTrue(_component.IsApplied);

            int _invalidated = 0;
            System.Action _handler = () => _invalidated++;
            LightmapRegistry.Invalidated += _handler;
            try {
                AsyncOperation _load = EditorSceneManager.LoadSceneAsyncInPlayMode(EmptyScenePath, new LoadSceneParameters(LoadSceneMode.Single));
                while (!_load.isDone) yield return null;
                yield return null;
            } finally {
                LightmapRegistry.Invalidated -= _handler;
            }

            Assert.GreaterOrEqual(_invalidated, 1, "The scene load did not replace the array, so Reapply never ran");
            Assert.IsTrue(_component.IsApplied);
            LightmapData[] _data = LightmapSettings.lightmaps;
            int _a = RendererOf(_root, "A").lightmapIndex;
            int _b = RendererOf(_root, "B").lightmapIndex;
            Assert.Less(_a, _data.Length);
            Assert.Less(_b, _data.Length);
            Assert.AreSame(texA, _data[_a].lightmapColor);
            Assert.AreSame(texB, _data[_b].lightmapColor);
        }
#endif
    }
}
