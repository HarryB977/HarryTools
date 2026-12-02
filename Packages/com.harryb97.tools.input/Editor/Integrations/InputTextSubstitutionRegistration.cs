#if HARRYTOOLS_INPUT_TEXTEFFECTS
using HarryTools.TextEffects;
using UnityEditor;

namespace HarryTools.InputTool.Editor {
    /// <summary> Keeps the input tag registered while editing, for the text validator and the preview. In play mode the runtime registers it at startup </summary>
    internal static class InputTextSubstitutionRegistration {
        // ==================== METHODS ====================
        #region Private Methods
        [InitializeOnLoadMethod]
        private static void Initialize() {
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            TextSubstitutions.Register(InputTextSubstitution.Instance);
        }

        // Entering play mode clears the registry, so the tag is put back when edit mode returns
        private static void OnPlayModeChanged(PlayModeStateChange _state) {
            if (_state == PlayModeStateChange.EnteredEditMode) TextSubstitutions.Register(InputTextSubstitution.Instance);
        }
        #endregion
    }
}
#endif
