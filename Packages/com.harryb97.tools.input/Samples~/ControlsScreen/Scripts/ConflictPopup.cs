using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace HarryTools.InputTool.Samples {
    /// <summary> Asks what to do when the control chosen in a rebinding is already used in the same map </summary>
    public sealed class ConflictPopup : MonoBehaviour {
        // ==================== VARIABLES ===================
        #region Private Variables
        [SerializeField] private TMP_Text message;
        [SerializeField] private Button swapButton;
        [SerializeField] private Button keepBothButton;
        [SerializeField] private Button cancelButton;

        private readonly StringBuilder builder = new StringBuilder();
        private RebindOperation operation;
        #endregion

        // ==================== UNITY ====================
        #region Unity
        private void OnEnable() {
            swapButton.onClick.AddListener(Swap);
            keepBothButton.onClick.AddListener(KeepBoth);
            cancelButton.onClick.AddListener(Cancel);
        }

        private void OnDisable() {
            swapButton.onClick.RemoveListener(Swap);
            keepBothButton.onClick.RemoveListener(KeepBoth);
            cancelButton.onClick.RemoveListener(Cancel);
        }
        #endregion

        // ==================== METHODS ====================
        #region Public Methods
        public void Show(RebindOperation _operation) {
            operation = _operation;
            operation.Canceled += HandleCanceled;

            string _control = InputControlPath.ToHumanReadableString(_operation.CandidatePath, InputControlPath.HumanReadableStringOptions.OmitDevice);
            builder.Clear();
            builder.Append(_control).Append(" is already used by:\n");
            for (int i = 0; i < _operation.Conflicts.Count; i++) {
                BindingConflict _conflict = _operation.Conflicts[i];
                builder.Append("  ").Append(_conflict.Action.name);
                if (!string.IsNullOrEmpty(_conflict.Part)) builder.Append(' ').Append(_conflict.Part);
                builder.Append(" (").Append(_conflict.Slot).Append(")\n");
            }
            message.text = builder.ToString();
            gameObject.SetActive(true);
        }

        public void Hide() {
            if (operation != null) operation.Canceled -= HandleCanceled;
            operation = null;
            gameObject.SetActive(false);
        }
        #endregion

        // ==================== PRIVATE ====================
        #region Private Methods
        private void Swap() {
            Answer(ConflictChoice.Swap);
        }

        private void KeepBoth() {
            Answer(ConflictChoice.KeepBoth);
        }

        private void Cancel() {
            Answer(ConflictChoice.Cancel);
        }

        private void Answer(ConflictChoice _choice) {
            RebindOperation _answered = operation;
            Hide();
            if (_answered != null && _answered.Status == RebindStatus.Conflict) _answered.Resolve(_choice);
        }

        // The rebinding ended without an answer, for instance because the tab changed
        private void HandleCanceled(RebindOperation _operation) {
            Hide();
        }
        #endregion
    }
}
