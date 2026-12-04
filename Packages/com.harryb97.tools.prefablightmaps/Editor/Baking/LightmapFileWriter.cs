using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace HarryTools.PrefabLightmaps.Editor {
    /// <summary>
    /// Copies the lightmap textures of a bake next to the prefab. File names are fixed per prefab and index,
    /// so rebaking overwrites the same files and their GUIDs survive.
    /// </summary>
    internal static class LightmapFileWriter {
        // ==================== VARIABLES ===================
        private static readonly string[] platformNames = { "DefaultTexturePlatform", "Standalone", "Android", "iOS", "WebGL", "tvOS", "Windows Store Apps", "PS4", "PS5", "XboxOne", "Switch" };

        // ==================== METHODS ====================
        #region Public API
        /// <summary> The folder that holds the lightmap files of a prefab: next to it, named after it </summary>
        public static string FolderFor(string _prefabPath) {
            string _dir = Path.GetDirectoryName(_prefabPath).Replace('\\', '/');
            return _dir + "/" + Path.GetFileNameWithoutExtension(_prefabPath);
        }

        /// <summary>
        /// Writes every source lightmap, where the index in <paramref name="_sources"/> is the lightmap index, and removes
        /// the files of a previous bake that are no longer produced. Returns the written textures by source color texture
        /// </summary>
        public static Dictionary<Texture2D, BakedLightmap> Write(string _prefabPath, IReadOnlyList<LightmapData> _sources) {
            string _folder = FolderFor(_prefabPath);
            string _name = Path.GetFileNameWithoutExtension(_prefabPath);
            EnsureFolder(_folder);

            Dictionary<Texture2D, BakedLightmap> _result = new Dictionary<Texture2D, BakedLightmap>();
            HashSet<string> _written = new HashSet<string>();

            for (int i = 0; i < _sources.Count; i++) {
                LightmapData _source = _sources[i];
                if (_source.lightmapColor == null) throw new InvalidOperationException($"Lightmap {i} has no color texture.");

                BakedLightmap _baked = new BakedLightmap {
                    color = Copy(_source.lightmapColor, $"{_folder}/{_name}_Lightmap-{i}_light", _written),
                    direction = Copy(_source.lightmapDir, $"{_folder}/{_name}_Lightmap-{i}_dir", _written),
                    shadowMask = Copy(_source.shadowMask, $"{_folder}/{_name}_Lightmap-{i}_shadowmask", _written)
                };
                _result[_source.lightmapColor] = _baked;
            }

            DeleteExtras(_folder, _name, _written);
            return _result;
        }
        #endregion

        #region Internal
        private static Texture2D Copy(Texture2D _source, string _destinationNoExtension, HashSet<string> _written) {
            if (_source == null) return null;

            string _sourcePath = AssetDatabase.GetAssetPath(_source);
            if (string.IsNullOrEmpty(_sourcePath)) throw new InvalidOperationException($"Lightmap texture '{_source.name}' is not an asset.");

            string _destination = _destinationNoExtension + Path.GetExtension(_sourcePath);
            _written.Add(_destination);

            TextureImporter _sourceImporter = AssetImporter.GetAtPath(_sourcePath) as TextureImporter;
            if (File.Exists(_destination)) {
                // Overwriting the bytes in place keeps the .meta, and with it the GUID
                File.Copy(_sourcePath, _destination, true);
                AssetDatabase.ImportAsset(_destination, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
            } else if (!AssetDatabase.CopyAsset(_sourcePath, _destination)) {
                throw new InvalidOperationException($"Could not copy '{_sourcePath}' to '{_destination}'.");
            }

            if (_sourceImporter != null) ApplyImporterSettings(_sourceImporter, _destination);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(_destination);
        }

        private static void ApplyImporterSettings(TextureImporter _source, string _destinationPath) {
            TextureImporter _destination = AssetImporter.GetAtPath(_destinationPath) as TextureImporter;
            if (_destination == null) return;

            TextureImporterSettings _settings = new TextureImporterSettings();
            _source.ReadTextureSettings(_settings);
            _destination.textureType = _source.textureType;
            _destination.SetTextureSettings(_settings);
            for (int i = 0; i < platformNames.Length; i++) {
                _destination.SetPlatformTextureSettings(_source.GetPlatformTextureSettings(platformNames[i]));
            }
            _destination.SaveAndReimport();
        }

        private static void DeleteExtras(string _folder, string _name, HashSet<string> _written) {
            Regex _pattern = new Regex("^" + Regex.Escape(_name) + @"_Lightmap-\d+_(light|dir|shadowmask)\.[^.]+$");
            string[] _files = Directory.GetFiles(_folder);
            for (int i = 0; i < _files.Length; i++) {
                string _file = _files[i].Replace('\\', '/');
                if (_file.EndsWith(".meta", StringComparison.Ordinal)) continue;
                if (!_pattern.IsMatch(Path.GetFileName(_file))) continue;
                if (_written.Contains(_file)) continue;
                AssetDatabase.DeleteAsset(_file);
            }
        }

        private static void EnsureFolder(string _folder) {
            if (AssetDatabase.IsValidFolder(_folder)) return;
            string _parent = Path.GetDirectoryName(_folder).Replace('\\', '/');
            EnsureFolder(_parent);
            AssetDatabase.CreateFolder(_parent, Path.GetFileName(_folder));
        }
        #endregion
    }
}
