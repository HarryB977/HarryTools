using System.IO;
using UnityEditor;
using UnityEngine;

namespace HarryTools.PrefabLightmaps.Tests {
    /// <summary> Creates and removes the on-disk fixtures the writer tests need </summary>
    internal static class TestAssets {
        // ==================== VARIABLES ===================
        public const string Root = "Assets/__PrefabLightmapsTests__";
        public const string Src = Root + "/Src";

        // ==================== METHODS ====================
        public static void EnsureFolders() {
            if (!AssetDatabase.IsValidFolder(Root)) AssetDatabase.CreateFolder("Assets", "__PrefabLightmapsTests__");
            if (!AssetDatabase.IsValidFolder(Src)) AssetDatabase.CreateFolder(Root, "Src");
        }

        public static void Cleanup() {
            if (AssetDatabase.IsValidFolder(Root)) AssetDatabase.DeleteAsset(Root);
        }

        /// <summary> Writes a 4x4 texture filled with <paramref name="_color"/> and imports it as <paramref name="_type"/> </summary>
        public static Texture2D MakeSource(string _name, bool _exr, TextureImporterType _type, Color _color) {
            EnsureFolders();
            Texture2D _tex = new Texture2D(4, 4, _exr ? TextureFormat.RGBAFloat : TextureFormat.RGBA32, false, true);
            Color[] _pixels = new Color[16];
            for (int i = 0; i < _pixels.Length; i++) _pixels[i] = _color;
            _tex.SetPixels(_pixels);
            _tex.Apply();

            string _path = $"{Src}/{_name}{(_exr ? ".exr" : ".png")}";
            File.WriteAllBytes(_path, _exr ? _tex.EncodeToEXR(Texture2D.EXRFlags.None) : _tex.EncodeToPNG());
            Object.DestroyImmediate(_tex);
            AssetDatabase.ImportAsset(_path, ImportAssetOptions.ForceSynchronousImport);

            TextureImporter _importer = (TextureImporter)AssetImporter.GetAtPath(_path);
            _importer.textureType = _type;
            _importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(_path);
        }
    }
}
