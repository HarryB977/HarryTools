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
            // The file system ignores case, so a source extension in another case still names the file already there
            HashSet<string> _written = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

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

            if (File.Exists(_destination)) {
                // Overwriting the bytes and taking the source import settings, while the .meta keeps its own GUID
                File.Copy(_sourcePath, _destination, true);
                CopyMetaKeepingGuid(_sourcePath + ".meta", _destination + ".meta");
                AssetDatabase.ImportAsset(_destination, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
            } else if (!AssetDatabase.CopyAsset(_sourcePath, _destination)) {
                throw new InvalidOperationException($"Could not copy '{_sourcePath}' to '{_destination}'.");
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(_destination);
        }

        private static void CopyMetaKeepingGuid(string _sourceMeta, string _destinationMeta) {
            string _text = File.ReadAllText(_sourceMeta);
            string _guidLine = null;
            foreach (string _line in File.ReadAllLines(_destinationMeta)) {
                if (_line.StartsWith("guid:", StringComparison.Ordinal)) {
                    _guidLine = _line;
                    break;
                }
            }
            if (_guidLine == null) throw new InvalidOperationException($"'{_destinationMeta}' has no guid.");

            _text = Regex.Replace(_text, "^guid:.*$", _guidLine, RegexOptions.Multiline);
            File.WriteAllText(_destinationMeta, _text);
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
