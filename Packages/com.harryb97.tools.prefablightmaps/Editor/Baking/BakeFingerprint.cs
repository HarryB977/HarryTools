using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace HarryTools.PrefabLightmaps.Editor {
    /// <summary> Hashes everything a bake depends on, so a stored bake can be told apart from an outdated one </summary>
    internal static class BakeFingerprint {
        // ==================== VARIABLES ===================
        private const string DefaultSettingsToken = "default-lighting-settings";
        private const string NoEnvironmentToken = "no-bake-environment";

        // ==================== METHODS ====================
        /// <summary>
        /// Hash of the owned renderers (mesh, materials, lightmap flags, matrix relative to the component), the owned
        /// lights, the lighting settings and the bake environment. Null settings hash a constant instead of creating any
        /// </summary>
        public static Hash128 Compute(PrefabLightmaps _component, LightingSettings _settings, SceneAsset _environment) {
            Transform _root = _component.transform;
            StringBuilder _sb = new StringBuilder(1024);
            HashSet<string> _hashedPaths = new HashSet<string>();

            Renderer[] _renderers = _component.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < _renderers.Length; i++) {
                Renderer _renderer = _renderers[i];
                if (BakeCollector.FindOwner(_renderer) != _component) continue;

                _sb.Append("R|").Append(_renderer.GetType().Name).Append('|');
                AppendLightmapFlags(_sb, _renderer);
                AppendMatrix(_sb, _root, _renderer.transform);
                AppendObject(_sb, GetMesh(_renderer), _hashedPaths);
                Material[] _materials = _renderer.sharedMaterials;
                for (int m = 0; m < _materials.Length; m++) AppendObject(_sb, _materials[m], _hashedPaths);
                _sb.Append('\n');
            }

            Light[] _lights = _component.GetComponentsInChildren<Light>(true);
            for (int i = 0; i < _lights.Length; i++) {
                Light _light = _lights[i];
                if (BakeCollector.FindOwner(_light) != _component) continue;

                _sb.Append("L|").Append((int)_light.type).Append('|');
                AppendColor(_sb, _light.color);
                AppendFloat(_sb, _light.intensity);
                AppendFloat(_sb, _light.range);
                AppendFloat(_sb, _light.spotAngle);
                _sb.Append((int)_light.lightmapBakeType).Append('|').Append((int)_light.shadows).Append('|');
                AppendMatrix(_sb, _root, _light.transform);
                _sb.Append('\n');
            }

            _sb.Append("S|").Append(_settings != null ? EditorJsonUtility.ToJson(_settings) : DefaultSettingsToken).Append('\n');

            _sb.Append("E|");
            if (_environment != null) {
                Hash128 _dependencies = AssetDatabase.GetAssetDependencyHash(AssetDatabase.GetAssetPath(_environment));
                _sb.Append(_dependencies.ToString());
            } else {
                _sb.Append(NoEnvironmentToken);
            }

            return Hash128.Compute(_sb.ToString());
        }

        #region Internal
        private static Mesh GetMesh(Renderer _renderer) {
            if (_renderer is SkinnedMeshRenderer _skinned) return _skinned.sharedMesh;
            MeshFilter _filter = _renderer.GetComponent<MeshFilter>();
            return _filter != null ? _filter.sharedMesh : null;
        }

        /// <summary> Appends the asset's GUID, local id and content hash, or a description of the object when it is not an asset </summary>
        private static void AppendObject(StringBuilder _sb, Object _object, HashSet<string> _hashedPaths) {
            if (_object == null) {
                _sb.Append("null|");
                return;
            }

            if (AssetDatabase.TryGetGUIDAndLocalFileIdentifier(_object, out string _guid, out long _localId)) {
                _sb.Append(_guid).Append(':').Append(_localId).Append('|');
                // The dependency hash changes when the asset's content changes, which the GUID alone never does
                string _path = AssetDatabase.GetAssetPath(_object);
                if (!string.IsNullOrEmpty(_path) && _hashedPaths.Add(_path)) {
                    _sb.Append(AssetDatabase.GetAssetDependencyHash(_path).ToString()).Append('|');
                }
                return;
            }

            _sb.Append(_object.GetType().Name).Append(':').Append(_object.name);
            if (_object is Mesh _mesh) _sb.Append(':').Append(_mesh.vertexCount).Append(':').Append(_mesh.GetIndexCount(0));
            _sb.Append('|');
        }

        private static void AppendLightmapFlags(StringBuilder _sb, Renderer _renderer) {
            bool _contributeGI = (GameObjectUtility.GetStaticEditorFlags(_renderer.gameObject) & StaticEditorFlags.ContributeGI) != 0;
            _sb.Append(_contributeGI ? '1' : '0').Append('|');
            if (_renderer is MeshRenderer _mesh) {
                _sb.Append((int)_mesh.receiveGI).Append('|');
                AppendFloat(_sb, _mesh.scaleInLightmap);
            }
        }

        /// <summary>
        /// Built from the local transforms below the root, so the root's own placement in the world adds no floating point
        /// noise: a placed and rotated instance hashes like its asset
        /// </summary>
        private static void AppendMatrix(StringBuilder _sb, Transform _root, Transform _t) {
            Matrix4x4 _m = Matrix4x4.identity;
            for (Transform _current = _t; _current != null && _current != _root; _current = _current.parent) {
                _m = Matrix4x4.TRS(_current.localPosition, _current.localRotation, _current.localScale) * _m;
            }
            for (int i = 0; i < 16; i++) AppendFloat(_sb, _m[i]);
        }

        private static void AppendColor(StringBuilder _sb, Color _c) {
            AppendFloat(_sb, _c.r);
            AppendFloat(_sb, _c.g);
            AppendFloat(_sb, _c.b);
        }

        /// <summary> Rounded so tiny floating point noise does not change the hash. Adding 0 turns -0 into 0, which formats the same </summary>
        private static void AppendFloat(StringBuilder _sb, float _value) {
            _sb.Append((Mathf.Round(_value * 10000f) + 0f).ToString(CultureInfo.InvariantCulture)).Append('|');
        }
        #endregion
    }
}
