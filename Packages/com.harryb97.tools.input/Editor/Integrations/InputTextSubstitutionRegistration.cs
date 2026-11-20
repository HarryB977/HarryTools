#if HARRYTOOLS_INPUT_TEXTEFFECTS
using HarryTools.TextEffects;
using UnityEditor;

namespace HarryTools.InputTool.Editor {
    /// <summary> Keeps the input tag registered while editing, for the text validator and the preview. In play mode GameInput registers it </summary>
    internal static class InputTextSubstitutionRegistration {
        // ==================== METHODS ====================
        #region Private Methods
        [InitializeOnLoadMethod]
        private static void Initialize() {
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            TextSubstitutions.Register(InputTextSubstitution.Instance);
        }

        // GameInput unregisters the tag when play mode ends, so it is put back here
        private static void OnPlayModeChanged(PlayModeStateChange _state) {
            if (_state == PlayModeStateChange.EnteredEditMode) TextSubstitutions.Register(InputTextSubstitution.Instance);
        }
        #endregion
    }
}
#endif
