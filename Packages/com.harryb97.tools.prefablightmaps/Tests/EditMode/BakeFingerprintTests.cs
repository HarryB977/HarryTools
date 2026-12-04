using HarryTools.PrefabLightmaps.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HarryTools.PrefabLightmaps.Tests {
    public class BakeFingerprintTests {
        // ==================== VARIABLES ===================
        private Scene scene;
        private PrefabLightmaps component;
        private MeshFilter filter;
        private Light light;
        private LightingSettings settings;
        private Mesh meshA;
        private Mesh meshB;

        // ==================== SETUP ====================
        [SetUp]
        public void SetUp() {
            scene = EditorSceneManager.NewPreviewScene();
            GameObject _root = new GameObject("Root");
            SceneManager.MoveGameObjectToScene(_root, scene);
            component = _root.AddComponent<PrefabLightmaps>();

            meshA = new Mesh { name = "A", vertices = new[] { Vector3.zero, Vector3.up, Vector3.right }, triangles = new[] { 0, 1, 2 } };
            meshB = new Mesh { name = "B", vertices = new[] { Vector3.zero, Vector3.up, Vector3.right, Vector3.one }, triangles = new[] { 0, 1, 2, 1, 3, 2 } };

            GameObject _mesh = new GameObject("Mesh");
            _mesh.transform.SetParent(_root.transform, false);
            filter = _mesh.AddComponent<MeshFilter>();
            filter.sharedMesh = meshA;
            _mesh.AddComponent<MeshRenderer>();

            GameObject _l = new GameObject("Light");
            _l.transform.SetParent(_root.transform, false);
            light = _l.AddComponent<Light>();
            light.intensity = 1f;

            settings = new LightingSettings();
        }

        [TearDown]
        public void TearDown() {
            EditorSceneManager.ClosePreviewScene(scene);
            Object.DestroyImmediate(meshA);
            Object.DestroyImmediate(meshB);
            Object.DestroyImmediate(settings);
        }

        // ==================== TESTS ====================
        [Test]
        public void Fingerprint_StableAcrossCalls() {
            Hash128 _a = BakeFingerprint.Compute(component, settings, null);
            Hash128 _b = BakeFingerprint.Compute(component, settings, null);

            Assert.AreEqual(_a, _b);
            Assert.IsTrue(_a.isValid);
        }

        [Test]
        public void Fingerprint_NullSettings_DoesNotThrowAndIsStable() {
            Assert.AreEqual(BakeFingerprint.Compute(component, null, null), BakeFingerprint.Compute(component, null, null));
        }

        [Test]
        public void Fingerprint_ChangesOnMeshSwap() {
            Hash128 _before = BakeFingerprint.Compute(component, settings, null);
            filter.sharedMesh = meshB;

            Assert.AreNotEqual(_before, BakeFingerprint.Compute(component, settings, null));
        }

        [Test]
        public void Fingerprint_ChangesOnMaterialEdit() {
            const string Folder = "Assets/__PrefabLightmapsTests__";
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets", "__PrefabLightmapsTests__");
            string _path = Folder + "/FingerprintMaterial.mat";
            try {
                Material _material = new Material(Shader.Find("Standard"));
                AssetDatabase.CreateAsset(_material, _path);
                _material = AssetDatabase.LoadAssetAtPath<Material>(_path);
                filter.GetComponent<MeshRenderer>().sharedMaterial = _material;

                Hash128 _before = BakeFingerprint.Compute(component, settings, null);
                _material.color = Color.red;
                EditorUtility.SetDirty(_material);
                AssetDatabase.SaveAssets();
                AssetDatabase.ImportAsset(_path);

                Assert.AreNotEqual(_before, BakeFingerprint.Compute(component, settings, null));
            } finally {
                AssetDatabase.DeleteAsset(_path);
                if (AssetDatabase.IsValidFolder(Folder) && AssetDatabase.FindAssets("", new[] { Folder }).Length == 0) AssetDatabase.DeleteAsset(Folder);
            }
        }

        [Test]
        public void Fingerprint_ChangesOnLightIntensity() {
            Hash128 _before = BakeFingerprint.Compute(component, settings, null);
            light.intensity = 3f;

            Assert.AreNotEqual(_before, BakeFingerprint.Compute(component, settings, null));
        }

        [Test]
        public void Fingerprint_PlacedAndRotatedInstance_EqualsAsset() {
            Transform _mesh = filter.transform;
            _mesh.localPosition = new Vector3(0.35f, 1.25f, -0.6f);
            _mesh.localRotation = Quaternion.Euler(30f, 60f, 10f);
            _mesh.localScale = new Vector3(1.5f, 0.5f, 2f);
            light.transform.localPosition = new Vector3(-2.15f, 3.4f, 0.05f);
            light.transform.localRotation = Quaternion.Euler(50f, -30f, 0f);
            Hash128 _asset = BakeFingerprint.Compute(component, settings, null);

            component.transform.SetPositionAndRotation(new Vector3(1234f, 56f, -789f), Quaternion.Euler(17f, 233f, -41f));

            Assert.AreEqual(_asset, BakeFingerprint.Compute(component, settings, null));
        }

        [Test]
        public void Fingerprint_ChangesOnContributeGIToggle() {
            GameObjectUtility.SetStaticEditorFlags(filter.gameObject, StaticEditorFlags.ContributeGI);
            Hash128 _before = BakeFingerprint.Compute(component, settings, null);

            GameObjectUtility.SetStaticEditorFlags(filter.gameObject, 0);

            Assert.AreNotEqual(_before, BakeFingerprint.Compute(component, settings, null));
        }

        [Test]
        public void Fingerprint_ChangesOnReceiveGIAndScaleInLightmap() {
            MeshRenderer _renderer = filter.GetComponent<MeshRenderer>();
            _renderer.receiveGI = ReceiveGI.Lightmaps;
            Hash128 _before = BakeFingerprint.Compute(component, settings, null);

            _renderer.receiveGI = ReceiveGI.LightProbes;
            Hash128 _probes = BakeFingerprint.Compute(component, settings, null);
            _renderer.receiveGI = ReceiveGI.Lightmaps;
            _renderer.scaleInLightmap = 2f;

            Assert.AreNotEqual(_before, _probes, "receiveGI must change the fingerprint");
            Assert.AreNotEqual(_before, BakeFingerprint.Compute(component, settings, null), "scaleInLightmap must change the fingerprint");
        }

        [Test]
        public void Fingerprint_ChangesOnSettings() {
            Hash128 _before = BakeFingerprint.Compute(component, settings, null);
            settings.lightmapResolution += 7f;

            Assert.AreNotEqual(_before, BakeFingerprint.Compute(component, settings, null));
        }
    }
}
