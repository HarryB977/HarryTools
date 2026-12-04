using System;
using System.Collections.Generic;
using HarryTools.PrefabLightmaps.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor.SceneManagement;
using Object = UnityEngine.Object;

namespace HarryTools.PrefabLightmaps.Tests {
    public class PrefabBakeWriterTests {
        // ==================== VARIABLES ===================
        private const string PrefabPath = TestAssets.Root + "/Piece.prefab";
        private const string InnerPath = TestAssets.Root + "/Inner.prefab";
        private const string OuterPath = TestAssets.Root + "/Outer.prefab";
        private const string VariantPath = TestAssets.Root + "/Variant.prefab";

        private Scene scene;

        // ==================== SETUP ====================
        [SetUp]
        public void SetUp() {
            TestAssets.Cleanup();
            TestAssets.EnsureFolders();
            scene = EditorSceneManager.NewPreviewScene();
        }

        [TearDown]
        public void TearDown() {
            EditorSceneManager.ClosePreviewScene(scene);
            TestAssets.Cleanup();
        }

        // ==================== HELPERS ====================
        private GameObject Make(string _name, Transform _parent = null) {
            GameObject _go = new GameObject(_name);
            SceneManager.MoveGameObjectToScene(_go, scene);
            if (_parent != null) _go.transform.SetParent(_parent, false);
            return _go;
        }

        /// <summary> Root with an owner component, a mesh renderer child and a light child </summary>
        private GameObject MakePiece(string _name) {
            GameObject _root = Make(_name);
            _root.AddComponent<PrefabLightmaps>();
            Make("Mesh", _root.transform).AddComponent<MeshRenderer>();
            Make("Light", _root.transform).AddComponent<Light>();
            return _root;
        }

        private static GameObject Save(GameObject _instance, string _path) {
            GameObject _asset = PrefabUtility.SaveAsPrefabAsset(_instance, _path);
            Object.DestroyImmediate(_instance);
            return _asset;
        }

        private static CollectedBake MakeBake(Transform _root, PrefabLightmaps _owner, Texture2D _source, Vector4 _scaleOffset) {
            CollectedBake _bake = new CollectedBake { OwnerPath = HierarchyPath.Of(_root, _owner), Mode = LightmapsMode.CombinedDirectional };
            _bake.SourceMaps.Add(new LightmapData { lightmapColor = _source });
            Transform _ownerRoot = _owner.transform;
            MeshRenderer _renderer = _ownerRoot.GetComponentInChildren<MeshRenderer>();
            Light _light = _ownerRoot.GetComponentInChildren<Light>();
            _bake.Renderers.Add((HierarchyPath.Of(_ownerRoot, _renderer), 0, _scaleOffset));
            _bake.Lights.Add((HierarchyPath.Of(_ownerRoot, _light), new LightBakingOutput {
                isBaked = true, lightmapBakeType = LightmapBakeType.Mixed, mixedLightingMode = MixedLightingMode.Shadowmask, occlusionMaskChannel = 2, probeOcclusionLightIndex = 3
            }));
            return _bake;
        }

        private static Texture2D Source(string _name) => TestAssets.MakeSource(_name, true, TextureImporterType.Lightmap, Color.white);

        private static Dictionary<Texture2D, BakedLightmap> WriteFiles(string _prefabPath, params Texture2D[] _sources) {
            LightmapData[] _data = new LightmapData[_sources.Length];
            for (int i = 0; i < _data.Length; i++) _data[i] = new LightmapData { lightmapColor = _sources[i] };
            return LightmapFileWriter.Write(_prefabPath, _data);
        }

        // ==================== TESTS ====================
        [Test]
        public void PrefabWrite_StoresBakeOnAsset() {
            GameObject _instance = MakePiece("Piece");
            CollectedBake _bake = MakeBake(_instance.transform, _instance.GetComponent<PrefabLightmaps>(), Source("a"), new Vector4(0.5f, 0.5f, 0.25f, 0.75f));
            Save(_instance, PrefabPath);
            Hash128 _fingerprint = Hash128.Compute("fp");
            Dictionary<Texture2D, BakedLightmap> _written = WriteFiles(PrefabPath, _bake.SourceMaps[0].lightmapColor);

            PrefabBakeWriter.Write(PrefabPath, new[] { _bake }, _written, _fingerprint);

            GameObject _asset = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            PrefabLightmapsBake _stored = _asset.GetComponent<PrefabLightmaps>().Bake;
            Assert.AreEqual(1, _stored.lightmaps.Length);
            Assert.AreEqual(_written[_bake.SourceMaps[0].lightmapColor].color, _stored.lightmaps[0].color);
            Assert.AreEqual(_fingerprint, _stored.fingerprint);
            Assert.AreEqual(LightmapsMode.CombinedDirectional, _stored.mode);
            Assert.AreEqual(1, _stored.renderers.Length);
            Assert.AreEqual(_asset.GetComponentInChildren<MeshRenderer>(), _stored.renderers[0].renderer);
            Assert.AreEqual(0, _stored.renderers[0].lightmap);
            Assert.AreEqual(new Vector4(0.5f, 0.5f, 0.25f, 0.75f), _stored.renderers[0].scaleOffset);
            Assert.AreEqual(1, _stored.lights.Length);
            Assert.AreEqual(_asset.GetComponentInChildren<Light>(), _stored.lights[0].light);
            Assert.AreEqual(LightmapBakeType.Mixed, _stored.lights[0].bakeType);
            Assert.AreEqual(MixedLightingMode.Shadowmask, _stored.lights[0].mixedMode);
            Assert.AreEqual(2, _stored.lights[0].occlusionMaskChannel);
            Assert.AreEqual(3, _stored.lights[0].probeOcclusionLightIndex);
        }

        [Test]
        public void PrefabWrite_Nested_OverrideOnOuterOnly() {
            Save(MakePiece("Inner"), InnerPath);

            GameObject _outer = Make("Outer");
            GameObject _nested = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(InnerPath), scene);
            _nested.transform.SetParent(_outer.transform, false);
            CollectedBake _bake = MakeBake(_outer.transform, _nested.GetComponent<PrefabLightmaps>(), Source("a"), Vector4.one);
            Save(_outer, OuterPath);
            Dictionary<Texture2D, BakedLightmap> _written = WriteFiles(OuterPath, _bake.SourceMaps[0].lightmapColor);

            PrefabBakeWriter.Write(OuterPath, new[] { _bake }, _written, Hash128.Compute("x"));

            Assert.IsFalse(AssetDatabase.LoadAssetAtPath<GameObject>(InnerPath).GetComponent<PrefabLightmaps>().HasBakeData, "Inner asset must stay untouched");
            GameObject _outerAsset = AssetDatabase.LoadAssetAtPath<GameObject>(OuterPath);
            PrefabLightmaps _nestedComponent = _outerAsset.GetComponentInChildren<PrefabLightmaps>();
            Assert.IsTrue(_nestedComponent.HasBakeData);
            Assert.AreEqual(_outerAsset.GetComponentInChildren<MeshRenderer>(), _nestedComponent.Bake.renderers[0].renderer);
            Assert.IsTrue(PrefabUtility.HasPrefabInstanceAnyOverrides(_nestedComponent.gameObject, false));
        }

        [Test]
        public void PrefabWrite_SharedAtlas_WrittenOnce() {
            Save(MakePiece("Inner"), InnerPath);

            GameObject _outer = MakePiece("Outer");
            GameObject _nested = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(InnerPath), scene);
            _nested.transform.SetParent(_outer.transform, false);
            Texture2D _shared = Source("shared");
            CollectedBake _outerBake = MakeBake(_outer.transform, _outer.GetComponent<PrefabLightmaps>(), _shared, Vector4.one);
            CollectedBake _innerBake = MakeBake(_outer.transform, _nested.GetComponent<PrefabLightmaps>(), _shared, Vector4.one);
            Save(_outer, OuterPath);

            Dictionary<Texture2D, BakedLightmap> _written = WriteFiles(OuterPath, _shared);
            PrefabBakeWriter.Write(OuterPath, new[] { _outerBake, _innerBake }, _written, Hash128.Compute("x"));

            Assert.AreEqual(1, _written.Count);
            string[] _files = AssetDatabase.FindAssets("t:Texture2D", new[] { LightmapFileWriter.FolderFor(OuterPath) });
            Assert.AreEqual(1, _files.Length);
            PrefabLightmaps[] _components = AssetDatabase.LoadAssetAtPath<GameObject>(OuterPath).GetComponentsInChildren<PrefabLightmaps>();
            Assert.AreEqual(2, _components.Length);
            Assert.AreSame(_components[0].Bake.lightmaps[0].color, _components[1].Bake.lightmaps[0].color);
            Assert.IsNotNull(_components[0].Bake.lightmaps[0].color);
        }

        [Test]
        public void PrefabWrite_Variant_WritesVariant() {
            Save(MakePiece("Base"), PrefabPath);
            GameObject _variantInstance = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath), scene);
            CollectedBake _bake = MakeBake(_variantInstance.transform, _variantInstance.GetComponent<PrefabLightmaps>(), Source("a"), Vector4.one);
            Save(_variantInstance, VariantPath);
            Dictionary<Texture2D, BakedLightmap> _written = WriteFiles(VariantPath, _bake.SourceMaps[0].lightmapColor);

            PrefabBakeWriter.Write(VariantPath, new[] { _bake }, _written, Hash128.Compute("x"));

            Assert.IsTrue(AssetDatabase.LoadAssetAtPath<GameObject>(VariantPath).GetComponent<PrefabLightmaps>().HasBakeData);
            Assert.IsFalse(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath).GetComponent<PrefabLightmaps>().HasBakeData, "Base must stay untouched");
        }

        [Test]
        public void PrefabWrite_UnresolvedPath_ThrowsNoSave() {
            GameObject _instance = MakePiece("Piece");
            Texture2D _source = Source("a");
            CollectedBake _good = MakeBake(_instance.transform, _instance.GetComponent<PrefabLightmaps>(), _source, Vector4.one);
            CollectedBake _bad = MakeBake(_instance.transform, _instance.GetComponent<PrefabLightmaps>(), _source, Vector4.one);
            GameObject _extra = Make("Extra", _instance.transform);
            _bad.Renderers[0] = (HierarchyPath.Of(_instance.transform, _extra.AddComponent<MeshRenderer>()), 0, Vector4.one);
            Object.DestroyImmediate(_extra);
            Save(_instance, PrefabPath);
            Dictionary<Texture2D, BakedLightmap> _written = WriteFiles(PrefabPath, _source);

            Assert.Throws<InvalidOperationException>(() => PrefabBakeWriter.Write(PrefabPath, new[] { _good, _bad }, _written, Hash128.Compute("x")));

            Assert.IsFalse(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath).GetComponent<PrefabLightmaps>().HasBakeData);
        }

        [Test]
        public void Validate_UnresolvedPath_ThrowsAndLeavesAssetUntouched() {
            GameObject _instance = MakePiece("Piece");
            Texture2D _source = Source("a");
            CollectedBake _good = MakeBake(_instance.transform, _instance.GetComponent<PrefabLightmaps>(), _source, Vector4.one);
            CollectedBake _bad = MakeBake(_instance.transform, _instance.GetComponent<PrefabLightmaps>(), _source, Vector4.one);
            GameObject _extra = Make("Extra", _instance.transform);
            _bad.Lights[0] = (HierarchyPath.Of(_instance.transform, _extra.AddComponent<Light>()), default);
            Object.DestroyImmediate(_extra);
            Save(_instance, PrefabPath);

            PrefabBakeWriter.Validate(PrefabPath, new[] { _good });
            Assert.Throws<InvalidOperationException>(() => PrefabBakeWriter.Validate(PrefabPath, new[] { _good, _bad }));

            Assert.IsFalse(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath).GetComponent<PrefabLightmaps>().HasBakeData);
            Assert.IsFalse(AssetDatabase.IsValidFolder(LightmapFileWriter.FolderFor(PrefabPath)));
        }
    }
}
