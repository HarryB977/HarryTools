using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore;

namespace HarryTools.InputTool.Editor {
    /// <summary> Generates and keeps up to date the TMP sprite asset stored as a sub-asset of an icon set </summary>
    internal static class IconSpriteAssetBuilder {
        // ==================== VARIABLES ===================
        #region Private Variables
        private const string NamePrefix = "HarryInput_";
        private const string SpriteShader = "TextMeshPro/Sprite";
        private const string SpriteAssetVersion = "1.1.0";
        private const uint SpriteUnicode = 0xFFFE;
        private const float BaselineRatio = 0.8f;
        #endregion

        // ==================== METHODS ====================
        #region Public Methods
        /// <summary> Creates or updates the sprite asset of the icon set. False, with the reason in <paramref name="_error"/>, when it cannot be built </summary>
        public static bool Build(IconSet _set, out string _error) {
            if (!Collect(_set, out List<KeyValuePair<string, Sprite>> _glyphs, out Texture _texture, out _error)) return false;

            string _path = AssetDatabase.GetAssetPath(_set);
            TMP_SpriteAsset _asset = FindSpriteAsset(_set, _path);
            if (_asset != null && Matches(_asset, _set, _glyphs, _texture)) {
                if (_set.SpriteAsset != _asset) {
                    Undo.RecordObject(_set, "Build Icon Sprite Asset");
                    _set.SetSpriteAsset(_asset);
                    EditorUtility.SetDirty(_set);
                }
                return true;
            }

            bool _created = _asset == null;
            if (_created) {
                _asset = ScriptableObject.CreateInstance<TMP_SpriteAsset>();
                AssetDatabase.AddObjectToAsset(_asset, _set);
                Undo.RegisterCreatedObjectUndo(_asset, "Build Icon Sprite Asset");
                SetVersion(_asset);
            } else {
                Undo.RecordObject(_asset, "Build Icon Sprite Asset");
            }

            Material _material = _asset.material;
            if (_material == null) {
                Shader _shader = Shader.Find(SpriteShader);
                if (_shader == null) {
                    _error = "The shader '" + SpriteShader + "' was not found. Import the TextMesh Pro essential resources.";
                    if (_created) Undo.DestroyObjectImmediate(_asset);
                    return false;
                }
                _material = new Material(_shader);
                AssetDatabase.AddObjectToAsset(_material, _set);
                Undo.RegisterCreatedObjectUndo(_material, "Build Icon Sprite Asset");
                _asset.material = _material;
            } else {
                Undo.RecordObject(_material, "Build Icon Sprite Asset");
            }
            _material.name = NamePrefix + _set.name + " Material";
            _material.SetTexture(ShaderUtilities.ID_MainTex, _texture);

            _asset.name = ExpectedName(_set);
            _asset.hashCode = TMP_TextUtilities.GetHashCode(_asset.name);
            _asset.spriteSheet = _texture;
            Fill(_asset, _glyphs);
            _asset.UpdateLookupTables();

            Undo.RecordObject(_set, "Build Icon Sprite Asset");
            _set.SetSpriteAsset(_asset);

            EditorUtility.SetDirty(_asset);
            EditorUtility.SetDirty(_material);
            EditorUtility.SetDirty(_set);
            AssetDatabase.SaveAssetIfDirty(_set);
            return true;
        }

        /// <summary> True when the set has a sprite asset that already matches its entries </summary>
        public static bool IsUpToDate(IconSet _set) {
            if (!Collect(_set, out List<KeyValuePair<string, Sprite>> _glyphs, out Texture _texture, out _)) return false;
            TMP_SpriteAsset _asset = FindSpriteAsset(_set, AssetDatabase.GetAssetPath(_set));
            return _asset != null && _set.SpriteAsset == _asset && Matches(_asset, _set, _glyphs, _texture);
        }

        /// <summary> The textures the sprites of the set come from </summary>
        public static HashSet<Texture> Textures(IconSet _set) {
            HashSet<Texture> _textures = new HashSet<Texture>();
            foreach (IconEntry _entry in _set.Entries) {
                if (_entry.sprite != null) _textures.Add(_entry.sprite.texture);
            }
            if (_set.Fallback != null) _textures.Add(_set.Fallback.texture);
            return _textures;
        }
        #endregion

        // ==================== PRIVATE ====================
        #region Private Methods
        private static bool Collect(IconSet _set, out List<KeyValuePair<string, Sprite>> _glyphs, out Texture _texture, out string _error) {
            _glyphs = new List<KeyValuePair<string, Sprite>>();
            _texture = null;
            _error = null;

            if (_set == null) {
                _error = "There is no icon set to build.";
                return false;
            }
            if (!AssetDatabase.Contains(_set)) {
                _error = "The icon set must be saved as an asset before its sprite asset can be built.";
                return false;
            }

            foreach (IconEntry _entry in _set.Entries) {
                if (_entry.sprite != null && !string.IsNullOrEmpty(_entry.controlPath)) {
                    _glyphs.Add(new KeyValuePair<string, Sprite>(GlyphNames.For(_entry.controlPath), _entry.sprite));
                }
            }
            if (_set.Fallback == null) {
                _error = "Icon Set '" + _set.name + "' needs a Fallback sprite";
                return false;
            }
            _glyphs.Add(new KeyValuePair<string, Sprite>(GlyphNames.Fallback, _set.Fallback));

            Texture _first = _glyphs[0].Value.texture;
            _texture = _first;
            List<string> _different = _glyphs.Where(_g => _g.Value.texture != _first).Select(_g => "'" + _g.Value.name + "'").Distinct().ToList();
            if (_different.Count > 0) {
                _error = "All sprites of an icon set must share one texture. '" + _glyphs[0].Value.name + "' uses '" + _first.name
                    + "', but these sprites use another one: " + string.Join(", ", _different) + ".";
                return false;
            }
            return true;
        }

        private static TMP_SpriteAsset FindSpriteAsset(IconSet _set, string _path) {
            if (_set.SpriteAsset != null) return _set.SpriteAsset;
            if (string.IsNullOrEmpty(_path)) return null;
            return AssetDatabase.LoadAllAssetsAtPath(_path).OfType<TMP_SpriteAsset>().FirstOrDefault();
        }

        private static bool Matches(TMP_SpriteAsset _asset, IconSet _set, List<KeyValuePair<string, Sprite>> _glyphs, Texture _texture) {
            if (_asset.name != ExpectedName(_set) || _asset.spriteSheet != _texture) return false;
            if (_asset.material == null || _asset.material.GetTexture(ShaderUtilities.ID_MainTex) != _texture) return false;

            List<TMP_SpriteCharacter> _characters = _asset.spriteCharacterTable;
            if (_characters.Count != _glyphs.Count) return false;
            for (int i = 0; i < _glyphs.Count; i++) {
                TMP_SpriteCharacter _character = _characters[i];
                if (_character.name != _glyphs[i].Key) return false;
                TMP_SpriteGlyph _glyph = _character.glyph as TMP_SpriteGlyph;
                if (_glyph == null || _glyph.sprite != _glyphs[i].Value) return false;

                Sprite _sprite = _glyphs[i].Value;
                GlyphMetrics _metrics = ExpectedMetrics(_sprite);
                if (_glyph.glyphRect != new GlyphRect(_sprite.rect) || _glyph.metrics != _metrics || _glyph.scale != 1f) return false;
            }
            return true;
        }

        /// <summary> The version setter is internal to TMP; without it the first lookup refresh tries to upgrade the asset as a legacy one </summary>
        private static void SetVersion(TMP_SpriteAsset _asset) {
            SerializedObject _serialized = new SerializedObject(_asset);
            _serialized.FindProperty("m_Version").stringValue = SpriteAssetVersion;
            _serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary> The prefix, the set name and a short part of the set GUID, so two sets with the same name never share a TextMeshPro sprite asset name </summary>
        internal static string ExpectedName(IconSet _set) {
            string _guid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(_set));
            return NamePrefix + _set.name + "_" + (string.IsNullOrEmpty(_guid) ? "0" : _guid.Substring(0, System.Math.Min(8, _guid.Length)));
        }

        /// <summary> Glyph metrics that do not depend on the sprite pivot: the glyph starts at the pen position and sits on the baseline like a capital letter </summary>
        internal static GlyphMetrics ExpectedMetrics(Sprite _sprite) {
            float _height = _sprite.rect.height;
            return new GlyphMetrics(_sprite.rect.width, _height, 0f, _height * BaselineRatio, _sprite.rect.width);
        }

        private static void Fill(TMP_SpriteAsset _asset, List<KeyValuePair<string, Sprite>> _glyphs) {
            List<TMP_SpriteGlyph> _glyphTable = _asset.spriteGlyphTable;
            List<TMP_SpriteCharacter> _characterTable = _asset.spriteCharacterTable;
            _glyphTable.Clear();
            _characterTable.Clear();

            for (int i = 0; i < _glyphs.Count; i++) {
                Sprite _sprite = _glyphs[i].Value;
                TMP_SpriteGlyph _glyph = new TMP_SpriteGlyph {
                    index = (uint)i,
                    metrics = ExpectedMetrics(_sprite),
                    glyphRect = new GlyphRect(_sprite.rect),
                    scale = 1f,
                    sprite = _sprite
                };
                _glyphTable.Add(_glyph);

                TMP_SpriteCharacter _character = new TMP_SpriteCharacter(SpriteUnicode, _glyph) {
                    name = _glyphs[i].Key,
                    scale = 1f
                };
                _characterTable.Add(_character);
            }
        }
        #endregion
    }
}
