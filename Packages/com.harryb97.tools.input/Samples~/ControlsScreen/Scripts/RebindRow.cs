using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HarryTools.InputTool.Samples {
    /// <summary> One rebindable row: the action name and the buttons of its binding slots </summary>
    public sealed class RebindRow : MonoBehaviour {
        // ==================== VARIABLES ===================
        #region Private Variables
        private const string Listening = "Press a control...";
        private const string Empty = "None";

        [SerializeField] private TMP_Text label;
        [SerializeField] private Button primaryButton;
        [SerializeField] private TMP_Text primaryText;
        [SerializeField] private Button secondaryButton;
        [SerializeField] private TMP_Text secondaryText;
        [SerializeField] private Button clearButton;

        private RebindEntry entry;
        private SlotDevice device;
        private ControlsScreen owner;
        private bool hasListener;
        private bool listeningPrimary;
        private bool listeningSecondary;
        #endregion

        // ==================== UNITY ====================
        #region Unity
        private void OnEnable() {
            if (hasListener) return;
            hasListener = true;
            primaryButton.onClick.AddListener(RebindPrimary);
            secondaryButton.onClick.AddListener(RebindSecondary);
            clearButton.onClick.AddListener(ClearSecondary);
        }

        private void OnDestroy() {
            if (!hasListener) return;
            primaryButton.onClick.RemoveListener(RebindPrimary);
            secondaryButton.onClick.RemoveListener(RebindSecondary);
            clearButton.onClick.RemoveListener(ClearSecondary);
        }
        #endregion

        // ==================== METHODS ====================
        #region Public Methods
        public void Setup(RebindEntry _entry, SlotDevice _device, ControlsScreen _owner) {
            entry = _entry;
            device = _device;
            owner = _owner;
            listeningPrimary = false;
            listeningSecondary = false;

            bool _keyboard = _device == SlotDevice.KeyboardMouse;
            secondaryButton.gameObject.SetActive(_keyboard);
            clearButton.gameObject.SetActive(_keyboard);
            secondaryButton.interactable = _entry.HasSecondary;
            clearButton.interactable = _entry.HasSecondary;
            Refresh();
        }

        /// <summary> Shows the name of the action and the current controls </summary>
        public void Refresh() {
            if (entry.Action == null) return;
            label.text = string.IsNullOrEmpty(entry.Part) ? entry.Action.name : entry.Action.name + " " + entry.Part;
            primaryText.text = listeningPrimary ? Listening : NameOf(PrimarySlot);
            if (device == SlotDevice.KeyboardMouse) {
                secondaryText.text = listeningSecondary ? Listening : entry.HasSecondary ? NameOf(BindingSlot.Secondary) : "-";
            }
        }
        #endregion

        // ==================== PRIVATE ====================
        #region Private Methods
        private BindingSlot PrimarySlot => device == SlotDevice.Gamepad ? BindingSlot.Gamepad : BindingSlot.Primary;

        private string NameOf(BindingSlot _slot) {
            string _name = GameInput.Icons.GetDisplayName(entry.Action, _slot, entry.Part);
            return string.IsNullOrEmpty(_name) ? Empty : _name;
        }

        private void RebindPrimary() {
            Begin(PrimarySlot);
        }

        private void RebindSecondary() {
            Begin(BindingSlot.Secondary);
        }

        private void ClearSecondary() {
            if (!owner.CanStartRebind) return;
            try {
                GameInput.Bindings.Clear(entry.Action, BindingSlot.Secondary, entry.Part);
            } catch (ArgumentException _exception) {
                Debug.LogWarning(_exception.Message, this);
            }
        }

        private void Begin(BindingSlot _slot) {
            if (!owner.CanStartRebind) return;
            RebindOperation _operation;
            try {
                _operation = GameInput.Bindings.Rebind(entry.Action, _slot, entry.Part);
            } catch (ArgumentException _exception) {
                Debug.LogWarning(_exception.Message, this);
                return;
            }

            listeningPrimary = _slot != BindingSlot.Secondary;
            listeningSecondary = _slot == BindingSlot.Secondary;
            _operation.ConflictDetected += owner.ShowConflict;
            _operation.Completed += HandleEnded;
            _operation.Canceled += HandleEnded;
            Refresh();
        }

        private void HandleEnded(RebindOperation _operation) {
            _operation.Completed -= HandleEnded;
            _operation.Canceled -= HandleEnded;
            _operation.ConflictDetected -= owner.ShowConflict;
            listeningPrimary = false;
            listeningSecondary = false;
            owner.NotifyRebindEnded();
            if (this != null) Refresh();
        }
        #endregion
    }
}
