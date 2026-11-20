using System;
using TMPro;
using UnityEngine;

namespace HarryTools.InputTool {
    /// <summary> Shows a text whose input tags are replaced with the icons of the device in use, and refreshes them when the device or the bindings change </summary>
    [RequireComponent(typeof(TMP_Text))]
    [AddComponentMenu("HarryTools/Input/Input Prompt Text")]
    public sealed class InputPromptText : MonoBehaviour {
        // ==================== VARIABLES ===================
        #region Public Variables
        /// <summary> Text with input tags, as written. The TMP text shows the resolved version </summary>
        public string text => source;
        #endregion

        #region Private Variables
        [Tooltip("Text with input tags, such as <input=Action> or <input=Map/Action:part>"), SerializeField, TextArea]
        private string source;

        private TMP_Text target;
        private Action onChanged;
        private InputIcons subscribedTo;
        #endregion

        // ==================== UNITY ====================
        #region Unity
        private void OnEnable() {
            if (onChanged == null) onChanged = Refresh;
            subscribedTo = GameInput.Icons;
            subscribedTo.Changed += onChanged;
            Refresh();
        }

        private void OnDisable() {
            if (subscribedTo != null) subscribedTo.Changed -= onChanged;
            subscribedTo = null;
        }
        #endregion

        // ==================== METHODS ====================
        #region Public Methods
        public void SetText(string _text) {
            source = _text;
            if (isActiveAndEnabled) Refresh();
        }

        /// <summary> Resolves the tags again and sets the TMP text </summary>
        public void Refresh() {
            if (target == null) target = GetComponent<TMP_Text>();
            target.text = InputTextResolver.Resolve(source);
        }
        #endregion
    }
}
