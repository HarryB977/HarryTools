using System.Collections.Generic;
using System.Reflection;
using HarryTools.PrefabLightmaps.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HarryTools.PrefabLightmaps.Tests {
    public class BakeValidatorTests {
        // ==================== VARIABLES ===================
        private const string PrefabPath = TestAssets.Root + "/Validated.prefab";
        private const string MeshPath = TestAssets.Root + "/Quad.asset";

        private PrefabLightmaps root;
        private Light light;
        private GameObject meshObject;
        private MeshFilter filter;

        // ==================== SETUP ====================
        [SetUp]
        public void SetUp() {
            TestAssets.EnsureFolders();
            AssetDatabase.CreateAsset(MakeMesh(true), MeshPath);

            Scene _scene = EditorSceneManager.NewPreviewScene();
            GameObject _go = new GameObject("Validated");
            SceneManager.MoveGameObjectToScene(_go, _scene);
            _go.AddComponent<PrefabLightmaps>();

            meshObject = new GameObject("Mesh");
            meshObject.transform.SetParent(_go.transform, false);
            meshObject.AddComponent<MeshFilter>().sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath);
            meshObject.AddComponent<MeshRenderer>();
            GameObjectUtility.SetStaticEditorFlags(meshObject, StaticEditorFlags.ContributeGI);

            GameObject _l = new GameObject("Light");
            _l.transform.SetParent(_go.transform, false);
            _l.AddComponent<Light>().intensity = 1f;

            PrefabUtility.SaveAsPrefabAsset(_go, PrefabPath);
            EditorSceneManager.ClosePreviewScene(_scene);

            root = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath).GetComponent<PrefabLightmaps>();
            light = root.GetComponentInChildren<Light>();
            filter = root.GetComponentInChildren<MeshFilter>();
            meshObject = filter.gameObject;
        }

        [TearDown]
        public void TearDown() {
            TestAssets.Cleanup();
            AssetDatabase.Refresh();
        }

        private static Mesh MakeMesh(bool _withUv2) {
            Mesh _mesh = new Mesh {
                name = "Quad",
                vertices = new[] { Vector3.zero, Vector3.up, Vector3.right },
                triangles = new[] { 0, 1, 2 }
            };
            if (_withUv2) _mesh.uv2 = new[] { Vector2.zero, Vector2.up, Vector2.right };
            return _mesh;
        }

        private void GiveBake(Texture2D _color) {
            root.Bake = new PrefabLightmapsBake { lightmaps = new[] { new BakedLightmap { color = _color } } };
            root.Bake.fingerprint = BakeFingerprint.Compute(root, null, null);
        }

        private static bool Has(List<BakeIssue> _issues, BakeIssueKind _kind) {
            for (int i = 0; i < _issues.Count; i++) if (_issues[i].Kind == _kind) return true;
            return false;
        }

        // ==================== TESTS ====================
        [Test]
        public void Validate_SceneObjectNotPrefab_NotInPrefab() {
            Scene _scene = EditorSceneManager.NewPreviewScene();
            try {
                GameObject _go = new GameObject("Loose");
                SceneManager.MoveGameObjectToScene(_go, _scene);
                PrefabLightmaps _loose = _go.AddComponent<PrefabLightmaps>();

                Assert.IsTrue(Has(BakeValidator.Validate(_loose), BakeIssueKind.NotInPrefab));
            } finally {
                EditorSceneManager.ClosePreviewScene(_scene);
            }
        }

        [Test]
        public void Validate_NoBake() {
            List<BakeIssue> _issues = BakeValidator.Validate(root);

            Assert.IsTrue(Has(_issues, BakeIssueKind.NoBake));
            Assert.IsFalse(Has(_issues, BakeIssueKind.Outdated));
        }

        [Test]
        public void Validate_Outdated_AfterLightIntensityChange() {
            Texture2D _tex = TestAssets.MakeSource("Color", false, TextureImporterType.Default, Color.white);
            GiveBake(_tex);
            Assert.IsFalse(Has(BakeValidator.Validate(root), BakeIssueKind.Outdated));

            light.intensity = 5f;

            Assert.IsTrue(Has(BakeValidator.Validate(root), BakeIssueKind.Outdated));
        }

        [Test]
        public void Validate_MissingTexture_AfterDeletingFile() {
            Texture2D _tex = TestAssets.MakeSource("Gone", false, TextureImporterType.Default, Color.white);
            GiveBake(_tex);
            Assert.IsFalse(Has(BakeValidator.Validate(root), BakeIssueKind.MissingTextures));

            AssetDatabase.DeleteAsset(AssetDatabase.GetAssetPath(_tex));

            Assert.IsTrue(Has(BakeValidator.Validate(root), BakeIssueKind.MissingTextures));
        }

        [Test]
        public void Validate_MeshWithoutUv2_Flagged() {
            Mesh _bare = MakeMesh(false);
            filter.sharedMesh = _bare;

            List<BakeIssue> _issues = BakeValidator.Validate(root);
            Object.DestroyImmediate(_bare);

            Assert.IsTrue(Has(_issues, BakeIssueKind.MissingLightmapUVs));
        }

        [Test]
        public void Validate_NoContributeGI_Flagged() {
            GameObjectUtility.SetStaticEditorFlags(meshObject, 0);

            List<BakeIssue> _issues = BakeValidator.Validate(root);

            Assert.IsTrue(Has(_issues, BakeIssueKind.NoContributeGI));
        }

        [Test]
        public void Validate_BatchingStatic_Flagged() {
            GameObjectUtility.SetStaticEditorFlags(meshObject, StaticEditorFlags.ContributeGI | StaticEditorFlags.BatchingStatic);

            List<BakeIssue> _issues = BakeValidator.Validate(root);

            Assert.IsTrue(Has(_issues, BakeIssueKind.BatchingStatic));
        }

        [Test]
        public void Validate_CleanBakedPrefab_NoIssues() {
            GiveBake(TestAssets.MakeSource("Clean", false, TextureImporterType.Default, Color.white));

            Assert.IsEmpty(BakeValidator.Validate(root));
        }

        [Test]
        public void BlockedReason_PlayMode_AsksToExit() {
            BakeRecovery.IsPlayingOrChangingMode = () => true;
            try {
                Assert.AreEqual("Exit Play mode to bake.", PrefabLightmapsEditor.ComputeBlockedReason(PrefabPath));
            } finally {
                BakeRecovery.IsPlayingOrChangingMode = BakeRecovery.DefaultIsPlayingOrChangingMode;
            }
            Assert.IsNull(PrefabLightmapsEditor.ComputeBlockedReason(PrefabPath));
        }

        [Test]
        public void BlockedReason_DirtyPrefabStage_AsksToSave() {
            Assert.IsNull(PrefabLightmapsEditor.ComputeBlockedReason(PrefabPath));
            PrefabStage _stage = PrefabStageUtility.OpenPrefab(PrefabPath);
            try {
                Assert.IsNull(PrefabLightmapsEditor.ComputeBlockedReason(PrefabPath), "A clean stage must not block");

                EditorSceneManager.MarkSceneDirty(_stage.scene);

                Assert.AreEqual("Save the prefab before baking.", PrefabLightmapsEditor.ComputeBlockedReason(PrefabPath));
            } finally {
                // Leaving a dirty stage opens a save dialog, so its dirty state is cleared first
                typeof(PrefabStage).GetMethod("ClearDirtiness", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)?.Invoke(_stage, null);
                StageUtility.GoToMainStage();
            }
        }
    }
}
