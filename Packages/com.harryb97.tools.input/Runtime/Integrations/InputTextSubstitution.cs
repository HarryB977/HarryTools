#if HARRYTOOLS_INPUT_TEXTEFFECTS
using HarryTools.TextEffects;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HarryTools.InputTool {
    /// <summary> The input tag of texteffects: &lt;input=Action&gt; becomes the sprite of the action for the device in use </summary>
    internal sealed class InputTextSubstitution : ITextSubstitution {
        // ==================== VARIABLES ===================
        #region Variables
        /// <summary> Registering the same instance again is a no-op, so every registration site shares this one </summary>
        internal static readonly InputTextSubstitution Instance = new InputTextSubstitution();

        public string TagName => InputTagSyntax.TagName;
        #endregion

        // ==================== METHODS ====================
        #region Public Methods
        /// <summary> Always succeeds: an invalid argument gives the fallback glyph, so the text keeps its character </summary>
        public bool TryResolve(string _argument, out string _tmpMarkup) {
            // Resolving happens in the middle of a parse, so it never starts the package: until it is ready the preview icon is used, and starting it later notifies the texts
            _tmpMarkup = Application.isPlaying && GameInput.CanResolve ? InputTextResolver.TagFor(_argument) : PreviewTag(_argument);
            return true;
        }

        public bool Validate(string _argument, out string _message) {
            GameInputSettings _settings = GameInputSettings.Current;
            if (InputTagSyntax.TryFind(_settings != null ? _settings.Actions : null, _argument, out _, out _, out _message)) return _message == null;
            return false;
        }

        /// <summary> Tells the texts that show input tags to resolve them again </summary>
        internal static void NotifyChanged() {
            TextSubstitutions.NotifyChanged(InputTagSyntax.TagName);
        }
        #endregion

        // ==================== PRIVATE ====================
        #region Private Methods
        /// <summary> Registers the tag whenever texteffects is installed, so it does not depend on the package having started. Runs after the registry is cleared when play mode starts </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void RegisterAtStartup() {
            TextSubstitutions.Register(Instance);
        }

        /// <summary> The keyboard and mouse icon of the binding, read from the settings without starting the input API. Used outside play mode and before the package is ready </summary>
        private static string PreviewTag(string _argument) {
            GameInputSettings _settings = GameInputSettings.Current;
            IconSet _set = null;
            if (_settings != null) {
                // After a domain reload the classifier would use the default group names until the package starts
                BindingSlots.SetGroups(_settings.KeyboardMouseGroup, _settings.GamepadGroup);
                var _sets = _settings.IconSets;
                for (int i = 0; i < _sets.Count; i++) {
                    if (_sets[i] != null && _sets[i].Kind == DeviceKind.KeyboardMouse) {
                        _set = _sets[i];
                        break;
                    }
                }
            }
            if (_set == null) return "<sprite name=\"" + GlyphNames.Fallback + "\">";

            string _glyph = GlyphNames.Fallback;
            if (InputTagSyntax.TryFind(_settings.Actions, _argument, out InputAction _action, out string _part, out _)
                && InputIcons.TryGetPath(_action, InputIcons.PromptSlotFor(_action, SlotDevice.KeyboardMouse, _part), _part, out string _path)
                && _set.HasGlyph(_path)) {
                _glyph = GlyphNames.For(_path);
            }

            string _assetName = _set.SpriteAsset != null ? _set.SpriteAsset.name : "HarryInput_" + _set.name;
            if (_set.SpriteAsset != null) {
                _set.SpriteAsset.hashCode = TMP_TextUtilities.GetHashCode(_assetName);
                MaterialReferenceManager.AddSpriteAsset(_set.SpriteAsset);
            }
            return "<sprite=\"" + _assetName + "\" name=\"" + _glyph + "\">";
        }
        #endregion
    }
}
#endif
