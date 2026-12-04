using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace HarryTools.PrefabLightmaps.Editor {
    /// <summary> Stores collected bake results in the <see cref="PrefabLightmaps"/> components of a prefab asset </summary>
    internal static class PrefabBakeWriter {
        // ==================== METHODS ====================
        #region Public API
        /// <summary>
        /// Writes the bake of every owner into the prefab. Owners that belong to nested prefab instances end up as overrides
        /// of the instance, and the nested asset is left alone. Throws without saving when a path does not resolve
        /// </summary>
        public static void Write(string _prefabPath, IReadOnlyList<CollectedBake> _bakes, IReadOnlyDictionary<Texture2D, BakedLightmap> _written, Hash128 _fingerprint) {
            GameObject _contents = PrefabUtility.LoadPrefabContents(_prefabPath);
            try {
                for (int i = 0; i < _bakes.Count; i++) WriteOwner(_contents.transform, _bakes[i], _written, _fingerprint);
                if (PrefabUtility.SaveAsPrefabAsset(_contents, _prefabPath) == null) throw new InvalidOperationException($"Could not save the prefab '{_prefabPath}'.");
            } finally {
                PrefabUtility.UnloadPrefabContents(_contents);
            }
        }

        /// <summary> Checks that every owner, renderer and light path of the bakes resolves in the prefab. Throws like <see cref="Write"/>, and never saves </summary>
        public static void Validate(string _prefabPath, IReadOnlyList<CollectedBake> _bakes) {
            GameObject _contents = PrefabUtility.LoadPrefabContents(_prefabPath);
            try {
                for (int i = 0; i < _bakes.Count; i++) Resolve(_contents.transform, _bakes[i], out _, out _, out _);
            } finally {
                PrefabUtility.UnloadPrefabContents(_contents);
            }
        }
        #endregion

        #region Internal
        private static void Resolve(Transform _root, CollectedBake _collected, out PrefabLightmaps _owner, out Renderer[] _renderers, out Light[] _lights) {
            _owner = _collected.OwnerPath.Resolve(_root, typeof(PrefabLightmaps)) as PrefabLightmaps;
            if (_owner == null) throw new InvalidOperationException($"The bake owner at '{_collected.OwnerPath}' was not found in the prefab.");
            Transform _ownerRoot = _owner.transform;

            _renderers = new Renderer[_collected.Renderers.Count];
            for (int i = 0; i < _renderers.Length; i++) {
                HierarchyPath _path = _collected.Renderers[i].path;
                _renderers[i] = _path.Resolve(_ownerRoot, typeof(Renderer)) as Renderer;
                if (_renderers[i] == null) throw new InvalidOperationException($"A renderer at '{_path}' was not found under the bake owner '{_owner.name}'.");
            }

            _lights = new Light[_collected.Lights.Count];
            for (int i = 0; i < _lights.Length; i++) {
                HierarchyPath _path = _collected.Lights[i].path;
                _lights[i] = _path.Resolve(_ownerRoot, typeof(Light)) as Light;
                if (_lights[i] == null) throw new InvalidOperationException($"A light at '{_path}' was not found under the bake owner '{_owner.name}'.");
            }
        }

        private static void WriteOwner(Transform _root, CollectedBake _collected, IReadOnlyDictionary<Texture2D, BakedLightmap> _written, Hash128 _fingerprint) {
            Resolve(_root, _collected, out PrefabLightmaps _owner, out Renderer[] _resolvedRenderers, out Light[] _resolvedLights);

            SerializedObject _object = new SerializedObject(_owner);
            SerializedProperty _bake = _object.FindProperty("bake");

            SerializedProperty _lightmaps = _bake.FindPropertyRelative("lightmaps");
            _lightmaps.arraySize = _collected.SourceMaps.Count;
            for (int i = 0; i < _collected.SourceMaps.Count; i++) {
                Texture2D _source = _collected.SourceMaps[i].lightmapColor;
                if (_source == null || !_written.TryGetValue(_source, out BakedLightmap _baked)) {
                    throw new InvalidOperationException($"Lightmap {i} of the bake owner at '{_collected.OwnerPath}' was not written.");
                }
                SerializedProperty _element = _lightmaps.GetArrayElementAtIndex(i);
                _element.FindPropertyRelative("color").objectReferenceValue = _baked.color;
                _element.FindPropertyRelative("direction").objectReferenceValue = _baked.direction;
                _element.FindPropertyRelative("shadowMask").objectReferenceValue = _baked.shadowMask;
            }

            SerializedProperty _renderers = _bake.FindPropertyRelative("renderers");
            _renderers.arraySize = _collected.Renderers.Count;
            for (int i = 0; i < _collected.Renderers.Count; i++) {
                var (_, _lightmap, _scaleOffset) = _collected.Renderers[i];

                SerializedProperty _element = _renderers.GetArrayElementAtIndex(i);
                _element.FindPropertyRelative("renderer").objectReferenceValue = _resolvedRenderers[i];
                _element.FindPropertyRelative("lightmap").intValue = _lightmap;
                _element.FindPropertyRelative("scaleOffset").vector4Value = _scaleOffset;
            }

            SerializedProperty _lights = _bake.FindPropertyRelative("lights");
            _lights.arraySize = _collected.Lights.Count;
            for (int i = 0; i < _collected.Lights.Count; i++) {
                LightBakingOutput _output = _collected.Lights[i].output;

                SerializedProperty _element = _lights.GetArrayElementAtIndex(i);
                _element.FindPropertyRelative("light").objectReferenceValue = _resolvedLights[i];
                _element.FindPropertyRelative("bakeType").intValue = (int)_output.lightmapBakeType;
                _element.FindPropertyRelative("mixedMode").intValue = (int)_output.mixedLightingMode;
                _element.FindPropertyRelative("occlusionMaskChannel").intValue = _output.occlusionMaskChannel;
                _element.FindPropertyRelative("probeOcclusionLightIndex").intValue = _output.probeOcclusionLightIndex;
            }

            _bake.FindPropertyRelative("mode").intValue = (int)_collected.Mode;
            _bake.FindPropertyRelative("fingerprint").hash128Value = _fingerprint;
            _object.ApplyModifiedPropertiesWithoutUndo();
        }
        #endregion
    }
}
