using System.Collections.Generic;
using System.IO;
using HarryTools.PrefabLightmaps.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HarryTools.PrefabLightmaps.Tests {
    public class LightmapFileWriterTests {
        // ==================== VARIABLES ===================
        private const string PrefabPath = TestAssets.Root + "/Rooms/Piece.prefab";
        private const string Folder = TestAssets.Root + "/Rooms/Piece";

        // ==================== SETUP ====================
        [SetUp]
        public void SetUp() {
            TestAssets.Cleanup();
            TestAssets.EnsureFolders();
            AssetDatabase.CreateFolder(TestAssets.Root, "Rooms");
        }

        [TearDown]
        public void TearDown() {
            TestAssets.Cleanup();
        }

        // ==================== HELPERS ====================
        private static LightmapData Data(Texture2D _color, Texture2D _dir = null, Texture2D _mask = null) {
            return new LightmapData { lightmapColor = _color, lightmapDir = _dir, shadowMask = _mask };
        }

        private static Texture2D Light(string _name, Color _color) => TestAssets.MakeSource(_name, true, TextureImporterType.Lightmap, _color);

        // ==================== TESTS ====================
        [Test]
        public void Write_CreatesFolderNamedAfterPrefab() {
            Texture2D _a = Light("a", Color.red);

            Dictionary<Texture2D, BakedLightmap> _result = LightmapFileWriter.Write(PrefabPath, new[] { Data(_a) });

            Assert.AreEqual(Folder, LightmapFileWriter.FolderFor(PrefabPath));
            Assert.IsTrue(File.Exists(Folder + "/Piece_Lightmap-0_light.exr"));
            Assert.AreEqual(Folder + "/Piece_Lightmap-0_light.exr", AssetDatabase.GetAssetPath(_result[_a].color));
            Assert.IsNull(_result[_a].direction);
            Assert.IsNull(_result[_a].shadowMask);
        }

        [Test]
        public void Write_Rebake_KeepsGuids() {
            Texture2D _a = Light("a", Color.red);
            Texture2D _b = Light("b", Color.blue);
            string _dest = Folder + "/Piece_Lightmap-0_light.exr";

            LightmapFileWriter.Write(PrefabPath, new[] { Data(_a) });
            string _guid = AssetDatabase.AssetPathToGUID(_dest);
            LightmapFileWriter.Write(PrefabPath, new[] { Data(_b) });

            Assert.AreEqual(_guid, AssetDatabase.AssetPathToGUID(_dest));
            Assert.AreEqual(File.ReadAllBytes(TestAssets.Src + "/b.exr"), File.ReadAllBytes(_dest));
        }

        [Test]
        public void Write_Rebake_CopiesImporterSettingsKeepsGuid() {
            Texture2D _a = Light("a", Color.red);
            Texture2D _b = Light("b", Color.blue);
            string _dest = Folder + "/Piece_Lightmap-0_light.exr";
            LightmapFileWriter.Write(PrefabPath, new[] { Data(_a) });
            string _guid = AssetDatabase.AssetPathToGUID(_dest);

            TextureImporter _source = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(_b));
            TextureImporterPlatformSettings _platform = _source.GetPlatformTextureSettings("Server");
            _platform.overridden = true;
            _platform.maxTextureSize = 64;
            _source.SetPlatformTextureSettings(_platform);
            _source.streamingMipmaps = true;
            _source.SaveAndReimport();

            LightmapFileWriter.Write(PrefabPath, new[] { Data(_b) });

            TextureImporter _destination = (TextureImporter)AssetImporter.GetAtPath(_dest);
            TextureImporterPlatformSettings _copied = _destination.GetPlatformTextureSettings("Server");
            Assert.IsTrue(_copied.overridden);
            Assert.AreEqual(64, _copied.maxTextureSize);
            Assert.IsTrue(_destination.streamingMipmaps);
            Assert.AreEqual(_guid, AssetDatabase.AssetPathToGUID(_dest));
        }

        [Test]
        public void Write_FewerMaps_DeletesExtrasKeepsGuids() {
            Texture2D _a = Light("a", Color.red);
            Texture2D _b = Light("b", Color.green);
            Texture2D _dir = TestAssets.MakeSource("dir", false, TextureImporterType.DirectionalLightmap, Color.gray);
            string _light0 = Folder + "/Piece_Lightmap-0_light.exr";
            AssetDatabase.CreateFolder(TestAssets.Root + "/Rooms", "Piece");
            File.WriteAllText(Folder + "/Notes.txt", "user file");
            AssetDatabase.ImportAsset(Folder + "/Notes.txt");

            LightmapFileWriter.Write(PrefabPath, new[] { Data(_a, _dir), Data(_b, _dir) });
            string _guid = AssetDatabase.AssetPathToGUID(_light0);
            Assert.IsTrue(File.Exists(Folder + "/Piece_Lightmap-1_light.exr"));
            Assert.IsTrue(File.Exists(Folder + "/Piece_Lightmap-1_dir.png"));

            LightmapFileWriter.Write(PrefabPath, new[] { Data(_a) });

            Assert.AreEqual(_guid, AssetDatabase.AssetPathToGUID(_light0));
            Assert.IsFalse(File.Exists(Folder + "/Piece_Lightmap-1_light.exr"), "Extra light map should be deleted");
            Assert.IsFalse(File.Exists(Folder + "/Piece_Lightmap-1_dir.png"), "Extra direction map should be deleted");
            Assert.IsFalse(File.Exists(Folder + "/Piece_Lightmap-0_dir.png"), "Direction map of a set that no longer has one should be deleted");
            Assert.IsTrue(File.Exists(Folder + "/Notes.txt"), "Files the user put in the folder stay");
        }

        [Test]
        public void Write_SourceExtensionCaseDiffers_KeepsWrittenFile() {
            Texture2D _a = Light("a", Color.red);
            string _dest = Folder + "/Piece_Lightmap-0_light.exr";
            LightmapFileWriter.Write(PrefabPath, new[] { Data(_a) });
            string _guid = AssetDatabase.AssetPathToGUID(_dest);

            string _upper = TestAssets.Src + "/upper.EXR";
            File.Copy(TestAssets.Src + "/a.exr", _upper);
            AssetDatabase.ImportAsset(_upper, ImportAssetOptions.ForceSynchronousImport);
            Texture2D _b = AssetDatabase.LoadAssetAtPath<Texture2D>(_upper);
            Assert.IsNotNull(_b);

            Dictionary<Texture2D, BakedLightmap> _result = LightmapFileWriter.Write(PrefabPath, new[] { Data(_b) });

            Assert.IsNotNull(_result[_b].color, "The written lightmap must not be deleted as an extra");
            Assert.AreEqual(_guid, AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(_result[_b].color)));
        }

        [Test]
        public void Write_ImporterMatchesSource() {
            Texture2D _light = Light("light", Color.white);
            Texture2D _dir = TestAssets.MakeSource("dir", false, TextureImporterType.DirectionalLightmap, Color.gray);
            Texture2D _mask = TestAssets.MakeSource("mask", false, TextureImporterType.Shadowmask, Color.black);

            Dictionary<Texture2D, BakedLightmap> _result = LightmapFileWriter.Write(PrefabPath, new[] { Data(_light, _dir, _mask) });

            BakedLightmap _baked = _result[_light];
            Assert.AreEqual(Folder + "/Piece_Lightmap-0_dir.png", AssetDatabase.GetAssetPath(_baked.direction));
            Assert.AreEqual(Folder + "/Piece_Lightmap-0_shadowmask.png", AssetDatabase.GetAssetPath(_baked.shadowMask));
            Assert.AreEqual(TextureImporterType.Lightmap, ((TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(_baked.color))).textureType);
            Assert.AreEqual(TextureImporterType.DirectionalLightmap, ((TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(_baked.direction))).textureType);
            Assert.AreEqual(TextureImporterType.Shadowmask, ((TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(_baked.shadowMask))).textureType);
        }
    }
}
