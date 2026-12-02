using System;
using System.Collections.Generic;
using HarryTools.DomainReload;
using Logger = HarryTools.LoggerTool.Logger;

namespace HarryTools.TextEffects {
    /// <summary>
    /// Registry of the substitution tags the parser replaces with TextMeshPro markup. Names are compared without case.
    /// A substitution takes precedence over a preset with the same name
    /// </summary>
    public static class TextSubstitutions {
        // ==================== VARIABLES ===================
        #region Private Variables
        // Emptied by ClearRegistry instead of [ClearOnReload]: a new instance would lose the comparer
        private static readonly Dictionary<string, ITextSubstitution> byName = new Dictionary<string, ITextSubstitution>(StringComparer.OrdinalIgnoreCase);

        [ClearOnReload] private static Action<string> changedHandlers;
        #endregion

        #region Public Variables
        /// <summary> Raised by <see cref="NotifyChanged"/> with the tag name whose markup may now be different </summary>
        public static event Action<string> Changed {
            add => changedHandlers += value;
            remove => changedHandlers -= value;
        }
        #endregion

        // ==================== METHODS ====================
        #region Public Methods
        /// <summary> Adds a substitution. Invalid or reserved names are rejected with a warning; a preset with the same name is hidden by it </summary>
        public static void Register(ITextSubstitution _substitution) {
            if (_substitution == null) return;

            string _name = _substitution.TagName;
            if (_name == null || !ReservedTags.IsValidName(_name)) {
                Logger.LogWarning("TextEffects", "Substitution tag name '" + _name + "' is not valid: it must be made of letters, digits, '_' or '-'. It is not registered.");
                return;
            }
            if (ReservedTags.IsReserved(_name)) {
                Logger.LogWarning("TextEffects", "Substitution tag name '" + _name + "' is reserved. It is not registered.");
                return;
            }

            if (byName.TryGetValue(_name, out ITextSubstitution _existing)) {
                if (ReferenceEquals(_existing, _substitution)) return;
                Logger.LogWarning("TextEffects", "Substitution tag '" + _name + "' was already registered. The new one replaces it.");
            }
            // Without a settings asset there are no presets, so nothing can be hidden and no warning about the missing asset is wanted here
            TextEffectsSettings _settings = TextEffectsSettings.Peek(() => UnityEngine.Resources.Load<TextEffectsSettings>(TextEffectsSettings.ResourcesName));
            if (_settings != null && _settings.IsPreset(_name)) {
                Logger.LogWarning("TextEffects", "Substitution tag '" + _name + "' has the name of an effect preset. The preset tag stops working while the substitution is registered.");
            }
            byName[_name] = _substitution;
        }

        /// <summary> Removes a substitution. Does nothing when another one holds its name </summary>
        public static void Unregister(ITextSubstitution _substitution) {
            if (_substitution == null || _substitution.TagName == null) return;
            if (byName.TryGetValue(_substitution.TagName, out ITextSubstitution _existing) && ReferenceEquals(_existing, _substitution)) {
                byName.Remove(_substitution.TagName);
            }
        }

        public static bool TryGet(string _tagName, out ITextSubstitution _substitution) {
            if (_tagName != null) return byName.TryGetValue(_tagName, out _substitution);
            _substitution = null;
            return false;
        }

        /// <summary> Tells the texts that use '_tagName' to resolve their substitutions again </summary>
        public static void NotifyChanged(string _tagName) {
            changedHandlers?.Invoke(_tagName);
        }
        #endregion

        #region Internal Methods
        [ExecuteOnReload]
        internal static void ClearRegistry() {
            byName.Clear();
        }
        #endregion
    }
}
