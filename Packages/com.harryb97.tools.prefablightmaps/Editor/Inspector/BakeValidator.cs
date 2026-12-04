using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace HarryTools.PrefabLightmaps.Editor {
    /// <summary> Finds what keeps a <see cref="PrefabLightmaps"/> from baking or applying correctly. Never opens scenes </summary>
    internal static class BakeValidator {
        // ==================== METHODS ====================
        #region Public API
        public static List<BakeIssue> Validate(PrefabLightmaps _component) {
            List<BakeIssue> _issues = new List<BakeIssue>();
            if (_component == null) return _issues;

            if (!IsInPrefab(_component.gameObject)) {
                _issues.Add(new BakeIssue(BakeIssueKind.NotInPrefab, "This object is not part of a prefab. Baking needs a prefab asset.", _component));
            }

            CheckBake(_component, _issues);
            CheckRenderers(_component, _issues);
            return _issues;
        }

        /// <summary> True for prefab assets, objects in Prefab Mode and prefab instances </summary>
        public static bool IsInPrefab(GameObject _object) {
            return EditorUtility.IsPersistent(_object)
                || PrefabStageUtility.GetPrefabStage(_object) != null
                || PrefabUtility.IsPartOfPrefabInstance(_object);
        }
        #endregion

        #region Internal
        private static void CheckBake(PrefabLightmaps _component, List<BakeIssue> _issues) {
            if (!_component.HasBakeData) {
                _issues.Add(new BakeIssue(BakeIssueKind.NoBake, "No bake data yet.", _component));
                return;
            }

            BakedLightmap[] _maps = _component.Bake.lightmaps;
            for (int i = 0; i < _maps.Length; i++) {
                if (_maps[i].color != null) continue;
                _issues.Add(new BakeIssue(BakeIssueKind.MissingTextures, $"Lightmap {i} has no color texture. Bake again.", _component));
            }

            // The bake was started from the outermost component, which also holds the settings it used
            PrefabLightmaps[] _chain = _component.GetComponentsInParent<PrefabLightmaps>(true);
            PrefabLightmaps _outermost = _chain[_chain.Length - 1];
            SerializedObject _options = new SerializedObject(_outermost);
            LightingSettings _settings = _options.FindProperty("lightingSettings").objectReferenceValue as LightingSettings;
            SceneAsset _environment = _options.FindProperty("bakeEnvironment").objectReferenceValue as SceneAsset;
            _options.Dispose();

            if (BakeFingerprint.Compute(_outermost, _settings, _environment) != _component.Bake.fingerprint) {
                _issues.Add(new BakeIssue(BakeIssueKind.Outdated, "The prefab changed since it was baked. Bake again.", _component));
            }
        }

        private static void CheckRenderers(PrefabLightmaps _component, List<BakeIssue> _issues) {
            MeshRenderer[] _renderers = _component.GetComponentsInChildren<MeshRenderer>(true);
            for (int i = 0; i < _renderers.Length; i++) {
                MeshRenderer _renderer = _renderers[i];
                if (BakeCollector.FindOwner(_renderer) != _component) continue;

                StaticEditorFlags _flags = GameObjectUtility.GetStaticEditorFlags(_renderer.gameObject);
                if ((_flags & StaticEditorFlags.ContributeGI) == 0) {
                    _issues.Add(new BakeIssue(BakeIssueKind.NoContributeGI, $"'{_renderer.name}' is not marked Contribute GI, so it gets no lightmap.", _renderer));
                }
                if ((_flags & StaticEditorFlags.BatchingStatic) != 0) {
                    _issues.Add(new BakeIssue(BakeIssueKind.BatchingStatic, $"'{_renderer.name}' is Batching Static. Static batching breaks lightmaps on runtime instances.", _renderer));
                }
                if (LacksLightmapUVs(_renderer)) {
                    _issues.Add(new BakeIssue(BakeIssueKind.MissingLightmapUVs, $"The mesh of '{_renderer.name}' has no lightmap UVs (UV2).", _renderer));
                }
            }
        }

        private static bool LacksLightmapUVs(MeshRenderer _renderer) {
            MeshFilter _filter = _renderer.GetComponent<MeshFilter>();
            Mesh _mesh = _filter != null ? _filter.sharedMesh : null;
            if (_mesh == null || _mesh.HasVertexAttribute(VertexAttribute.TexCoord1)) return false;

            string _path = AssetDatabase.GetAssetPath(_mesh);
            ModelImporter _importer = string.IsNullOrEmpty(_path) ? null : AssetImporter.GetAtPath(_path) as ModelImporter;
            return _importer == null || !_importer.generateSecondaryUV;
        }
        #endregion
    }
}
