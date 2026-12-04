using System.Collections.Generic;
using HarryTools.PrefabLightmaps.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HarryTools.PrefabLightmaps.Tests {
    public class BakeCollectorTests {
        // ==================== VARIABLES ===================
        private Scene scene;
        private LightmapData[] previousLightmaps;
        private readonly List<Texture2D> textures = new List<Texture2D>();

        // ==================== SETUP ====================
        [SetUp]
        public void SetUp() {
            previousLightmaps = LightmapSettings.lightmaps;
            scene = EditorSceneManager.NewPreviewScene();
        }

        [TearDown]
        public void TearDown() {
            EditorSceneManager.ClosePreviewScene(scene);
            LightmapSettings.lightmaps = previousLightmaps;
            for (int i = 0; i < textures.Count; i++) Object.DestroyImmediate(textures[i]);
            textures.Clear();
        }

        // ==================== HELPERS ====================
        private GameObject Make(string _name, Transform _parent = null) {
            GameObject _go = new GameObject(_name);
            SceneManager.MoveGameObjectToScene(_go, scene);
            if (_parent != null) _go.transform.SetParent(_parent, false);
            return _go;
        }

        private MeshRenderer MakeRenderer(string _name, Transform _parent, int _lightmap) {
            GameObject _go = Make(_name, _parent);
            _go.AddComponent<MeshFilter>();
            MeshRenderer _r = _go.AddComponent<MeshRenderer>();
            _r.lightmapIndex = _lightmap;
            _r.lightmapScaleOffset = new Vector4(1f, 1f, 0.25f, 0.5f);
            return _r;
        }

        private LightmapData[] SceneMaps(int _count) {
            LightmapData[] _maps = new LightmapData[_count];
            for (int i = 0; i < _count; i++) {
                Texture2D _t = new Texture2D(4, 4) { name = "map" + i };
                textures.Add(_t);
                _maps[i] = new LightmapData { lightmapColor = _t };
            }
            LightmapSettings.lightmaps = _maps;
            return LightmapSettings.lightmaps;
        }

        // ==================== TESTS ====================
        [Test]
        public void Path_RoundTrip_SameHierarchyCopy() {
            GameObject _a = Make("A");
            MeshRenderer _r = MakeRenderer("Child", _a.transform, 0);
            MakeRenderer("Other", _a.transform, 0);
            GameObject _copy = Object.Instantiate(_a);
            SceneManager.MoveGameObjectToScene(_copy, scene);

            HierarchyPath _path = HierarchyPath.Of(_a.transform, _r);
            Component _resolved = _path.Resolve(_copy.transform, typeof(MeshRenderer));

            Assert.IsNotNull(_resolved);
            Assert.AreEqual(_copy.transform.GetChild(0), _resolved.transform);
            Assert.IsInstanceOf<MeshRenderer>(_resolved);
            Assert.IsNull(new HierarchyPath().Resolve(_copy.transform, typeof(Light)));
        }

        [Test]
        public void Path_DuplicateNames_Distinguished() {
            GameObject _a = Make("A");
            MeshRenderer _first = MakeRenderer("Cube", _a.transform, 0);
            MeshRenderer _second = MakeRenderer("Cube", _a.transform, 0);

            HierarchyPath _p1 = HierarchyPath.Of(_a.transform, _first);
            HierarchyPath _p2 = HierarchyPath.Of(_a.transform, _second);

            Assert.AreNotEqual(_p1, _p2);
            Assert.AreEqual(_p1, HierarchyPath.Of(_a.transform, _first));
            Assert.AreEqual(_p1.GetHashCode(), HierarchyPath.Of(_a.transform, _first).GetHashCode());
            Assert.AreSame(_second, _p2.Resolve(_a.transform, typeof(MeshRenderer)));
        }

        [Test]
        public void Collect_SkipsUnlightmapped() {
            LightmapData[] _maps = SceneMaps(1);
            GameObject _a = Make("A");
            PrefabLightmaps _pl = _a.AddComponent<PrefabLightmaps>();
            MakeRenderer("Good", _a.transform, 0);
            MakeRenderer("None", _a.transform, -1);
            MakeRenderer("Atlas", _a.transform, 0xFFFE);
            MeshRenderer _zero = MakeRenderer("ZeroOffset", _a.transform, 0);
            _zero.lightmapScaleOffset = Vector4.zero;

            List<CollectedBake> _result = BakeCollector.Collect(_pl, _maps);

            Assert.AreEqual(1, _result.Count);
            Assert.AreEqual(1, _result[0].Renderers.Count);
        }

        [Test]
        public void Collect_NestedOwner_SplitsData() {
            LightmapData[] _maps = SceneMaps(2);
            GameObject _a = Make("A");
            PrefabLightmaps _outer = _a.AddComponent<PrefabLightmaps>();
            MakeRenderer("OuterR", _a.transform, 0);
            GameObject _child = Make("Nested", _a.transform);
            PrefabLightmaps _inner = _child.AddComponent<PrefabLightmaps>();
            MakeRenderer("InnerR", _child.transform, 1);

            Assert.AreSame(_inner, BakeCollector.FindOwner(_child.transform.GetChild(0)));
            Assert.AreSame(_inner, BakeCollector.FindOwner(_inner));

            List<CollectedBake> _result = BakeCollector.Collect(_outer, _maps);

            Assert.AreEqual(2, _result.Count);
            foreach (CollectedBake _bake in _result) {
                Assert.AreEqual(1, _bake.Renderers.Count);
                Assert.AreEqual(1, _bake.SourceMaps.Count);
                Assert.AreEqual(0, _bake.Renderers[0].lightmap);
            }
            CollectedBake _outerBake = _result.Find(_b => _b.OwnerPath.Equals(HierarchyPath.Of(_a.transform, _outer)));
            Assert.AreSame(_maps[0].lightmapColor, _outerBake.SourceMaps[0].lightmapColor);
        }

        [Test]
        public void Collect_DedupesMapsPerOwner() {
            LightmapData[] _maps = SceneMaps(3);
            GameObject _a = Make("A");
            PrefabLightmaps _pl = _a.AddComponent<PrefabLightmaps>();
            MakeRenderer("R1", _a.transform, 2);
            MakeRenderer("R2", _a.transform, 0);
            MakeRenderer("R3", _a.transform, 2);

            CollectedBake _bake = BakeCollector.Collect(_pl, _maps)[0];

            Assert.AreEqual(3, _bake.Renderers.Count);
            Assert.AreEqual(2, _bake.SourceMaps.Count);
            Assert.AreEqual(0, _bake.Renderers[0].lightmap);
            Assert.AreEqual(1, _bake.Renderers[1].lightmap);
            Assert.AreEqual(0, _bake.Renderers[2].lightmap);
            Assert.AreSame(_maps[2].lightmapColor, _bake.SourceMaps[0].lightmapColor);
            Assert.AreSame(_maps[0].lightmapColor, _bake.SourceMaps[1].lightmapColor);
        }

        [Test]
        public void Collect_LightBakingOutputCopied() {
            LightmapData[] _maps = SceneMaps(1);
            GameObject _a = Make("A");
            PrefabLightmaps _pl = _a.AddComponent<PrefabLightmaps>();
            GameObject _l = Make("Light", _a.transform);
            Light _light = _l.AddComponent<Light>();
            _light.bakingOutput = new LightBakingOutput {
                isBaked = true,
                lightmapBakeType = LightmapBakeType.Mixed,
                mixedLightingMode = MixedLightingMode.Shadowmask,
                occlusionMaskChannel = 2,
                probeOcclusionLightIndex = 3
            };
            Light _unbaked = Make("Unbaked", _a.transform).AddComponent<Light>();
            _unbaked.bakingOutput = new LightBakingOutput { isBaked = false };

            CollectedBake _bake = BakeCollector.Collect(_pl, _maps)[0];

            Assert.AreEqual(1, _bake.Lights.Count);
            Assert.AreEqual(2, _bake.Lights[0].output.occlusionMaskChannel);
            Assert.AreEqual(MixedLightingMode.Shadowmask, _bake.Lights[0].output.mixedLightingMode);
            Assert.AreEqual(3, _bake.Lights[0].output.probeOcclusionLightIndex);
            Assert.AreSame(_light, _bake.Lights[0].path.Resolve(_a.transform, typeof(Light)));
        }
    }
}
