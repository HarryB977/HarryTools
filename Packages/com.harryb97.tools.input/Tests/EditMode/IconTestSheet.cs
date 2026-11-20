using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace HarryTools.InputTool.Tests {
    /// <summary> Creates temporary sliced sprite sheets under Assets/__InputTests__/Icons for editor tests </summary>
    internal static class IconTestSheet {
        // ==================== VARIABLES ===================
        #region Variables
        public const string Folder = "Assets/__InputTests__/Icons";
        private const int CellSize = 8;
        #endregion

        // ==================== METHODS ====================
        #region Methods
        /// <summary> Writes a PNG with one cell per name, slices it into named sprites and returns them </summary>
        public static List<Sprite> Create(string _fileName, params string[] _names) {
            Directory.CreateDirectory(Folder);
            string _path = Folder + "/" + _fileName + ".png";

            Texture2D _texture = new Texture2D(CellSize * _names.Length, CellSize, TextureFormat.RGBA32, false);
            Color[] _pixels = new Color[_texture.width * _texture.height];
            for (int i = 0; i < _pixels.Length; i++) _pixels[i] = Color.white;
            _texture.SetPixels(_pixels);
            File.WriteAllBytes(_path, _texture.EncodeToPNG());
            Object.DestroyImmediate(_texture);
            AssetDatabase.ImportAsset(_path, ImportAssetOptions.ForceSynchronousImport);

            TextureImporter _importer = (TextureImporter)AssetImporter.GetAtPath(_path);
            _importer.textureType = TextureImporterType.Sprite;
            _importer.spriteImportMode = SpriteImportMode.Multiple;
#pragma warning disable 618
            SpriteMetaData[] _meta = new SpriteMetaData[_names.Length];
            for (int i = 0; i < _names.Length; i++) {
                _meta[i] = new SpriteMetaData {
                    name = _names[i],
                    rect = new Rect(i * CellSize, 0, CellSize, CellSize),
                    pivot = new Vector2(0.5f, 0.5f),
                    alignment = (int)SpriteAlignment.Center
                };
            }
            _importer.spritesheet = _meta;
#pragma warning restore 618
            _importer.SaveAndReimport();
            return Load(_path);
        }

        public static List<Sprite> Load(string _path) {
            return AssetDatabase.LoadAllAssetsAtPath(_path).OfType<Sprite>().ToList();
        }

        public static Sprite Find(IReadOnlyList<Sprite> _sprites, string _name) {
            return _sprites.First(_s => _s.name == _name);
        }

        public static void Cleanup() {
            AssetDatabase.DeleteAsset(Folder);
            string _parent = "Assets/__InputTests__";
            if (AssetDatabase.IsValidFolder(_parent) && AssetDatabase.FindAssets("", new[] { _parent }).Length == 0) {
                AssetDatabase.DeleteAsset(_parent);
            }
        }
        #endregion
    }
}
