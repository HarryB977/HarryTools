using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace HarryTools.InputTool.Samples {
    /// <summary> Makes the sample's settings the ones in use, since they are not in a Resources folder, and gives the UI module its default actions when it has none </summary>
    [DefaultExecutionOrder(-10000)]
    public sealed class ControlsSampleBootstrap : MonoBehaviour {
        // ==================== VARIABLES ===================
        #region Private Variables
        [Tooltip("Settings the sample runs with"), SerializeField]
        private InputSettings settings;
        #endregion

        // ==================== UNITY ====================
        #region Unity
        private void Awake() {
            if (settings != null) InputSettings.Use(settings);

            EventSystem _eventSystem = EventSystem.current != null ? EventSystem.current : FindFirstObjectByType<EventSystem>();
            if (_eventSystem == null) return;
            InputSystemUIInputModule _module = _eventSystem.GetComponent<InputSystemUIInputModule>();
            if (_module != null && _module.actionsAsset == null) _module.AssignDefaultActions();
        }

        private void OnDestroy() {
            // Back to the asset in Resources, so the sample does not leave its settings behind
            if (settings != null && InputSettings.Current == settings) InputSettings.Use(null);
        }
        #endregion
    }
}
