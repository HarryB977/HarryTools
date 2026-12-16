using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Localization;
using UnityEngine.UI;

namespace HarryTools.Dialogue {
    /// <summary> Shows the choice offered by the main dialogue. The main <see cref="LineContainer"/> calls <see cref="Show"/> and <see cref="Hide"/>. With an option prefab it creates one button per option; without it, a subclass draws <see cref="Prompt"/> and reports back through its Select, MoveSelection, Confirm and Choose </summary>
    [AddComponentMenu("HarryTools/Dialogue/Choice View")]
    public class ChoiceView : MonoBehaviour {
        // ==================== VARIABLES ===================
        #region Private Variables
        [Tooltip("Button created for each option. Its first TMP text shows the option. It can be a prefab or a button of the scene, which is hidden and copied. Empty creates nothing, for views that draw the options on their own"), SerializeField]
        private Button optionPrefab;

        [Tooltip("Parent of the buttons, usually with a layout group. Empty uses this object"), SerializeField]
        private RectTransform optionParent;

        [Tooltip("Optional image of type Filled that empties while the choice has a timer. It is hidden when there is no timer"), SerializeField]
        private Image timerFill;

        [Tooltip("Opacity of the text of the options already chosen that are marked as seen"), SerializeField, Range(0f, 1f)]
        private float seenAlpha = 0.5f;

        // Reused between choices: the ones that are not needed stay inactive
        private readonly List<Button> buttons = new List<Button>();
        private int shownButtons;
        private float labelAlpha = 1f;
        private bool focusing;

        // The press that opened the choice must not answer it
        private int shownFrame = -1;
        #endregion

        #region Public Variables
        /// <summary> The choice shown, or null while hidden </summary>
        public ChoicePrompt Prompt { get; private set; }

        /// <summary> Button created for each option. Null creates none </summary>
        public Button OptionPrefab {
            get => optionPrefab;
            set {
                if (optionPrefab == value) return;
                optionPrefab = value;
                DestroyButtons();
            }
        }

        /// <summary> Parent of the buttons. Null uses this object </summary>
        public RectTransform OptionParent {
            get => optionParent;
            set => optionParent = value;
        }

        /// <summary> Image of type Filled that empties while the choice has a timer, or null </summary>
        public Image TimerFill {
            get => timerFill;
            set => timerFill = value;
        }

        /// <summary> Buttons on screen, in the order of the prompt's options. Empty without an option prefab </summary>
        public IReadOnlyList<Button> Buttons => buttons.GetRange(0, shownButtons);
        #endregion

        // ==================== METHODS ====================
        #region Public Methods
        /// <summary> Activates the view, follows the prompt's selection and refreshes </summary>
        public virtual void Show(ChoicePrompt _prompt) {
            if (_prompt == null) return;
            Unsubscribe();
            Prompt = _prompt;
            shownFrame = Time.frameCount;
            Prompt.Changed += OnPromptChanged;
            if (!gameObject.activeSelf) gameObject.SetActive(true);
            BuildButtons();
            UpdateTimer();
            Refresh();
        }

        /// <summary> Stops following the prompt and deactivates the view </summary>
        public virtual void Hide() {
            Unsubscribe();
            Prompt = null;
            HideButtons(0);
            if (gameObject.activeSelf) gameObject.SetActive(false);
        }

        /// <summary> Text of the option in the current locale, or an empty string </summary>
        public string GetOptionText(int _index) {
            ChoiceOptionState _state = StateAt(_index);
            return _state != null ? Resolve(_state.Option.Text) : string.Empty;
        }

        /// <summary> Why the option cannot be chosen, in the current locale. Empty when it is available or has no reason </summary>
        public string GetLockedReason(int _index) {
            ChoiceOptionState _state = StateAt(_index);
            if (_state == null || _state.Available) return string.Empty;
            return Resolve(_state.Option.LockedReason);
        }
        #endregion

        #region Protected Methods
        /// <summary> Called when the view is shown and whenever the selection changes. Updates the buttons; a view without an option prefab draws <see cref="Prompt"/> here </summary>
        protected virtual void Refresh() {
            for (int _i = 0; _i < shownButtons; _i++) RefreshOption(buttons[_i], _i);
            FocusSelected();
        }

        /// <summary> Draws one option in its button: the text, with the locked reason below, and whether it can be pressed </summary>
        protected virtual void RefreshOption(Button _button, int _index) {
            ChoiceOptionState _state = Prompt.Options[_index];
            _button.interactable = _state.Available;

            TMP_Text _label = _button.GetComponentInChildren<TMP_Text>(true);
            if (_label == null) return;
            string _reason = GetLockedReason(_index);
            _label.text = string.IsNullOrEmpty(_reason) ? GetOptionText(_index) : GetOptionText(_index) + "\n<size=75%>" + _reason + "</size>";
            _label.alpha = _state.Seen ? labelAlpha * seenAlpha : labelAlpha;
        }
        #endregion

        // ==================== UNITY ====================
        #region Unity
        private void LateUpdate() {
            UpdateTimer();
        }

        protected virtual void OnDestroy() {
            Unsubscribe();
        }
        #endregion

        // ==================== PRIVATE ====================
        #region Private Methods
        private void OnPromptChanged() {
            Refresh();
        }

        /// <summary> Selects the option of a button that was pointed at or reached with the UI navigation </summary>
        internal void SelectOption(int _index) {
            if (Prompt != null && !focusing) Prompt.Select(_index);
        }

        private void BuildButtons() {
            if (optionPrefab == null) {
                HideButtons(0);
                return;
            }

            if (optionPrefab.gameObject.scene.IsValid() && optionPrefab.gameObject.activeSelf) optionPrefab.gameObject.SetActive(false);
            if (buttons.Count == 0) {
                TMP_Text _label = optionPrefab.GetComponentInChildren<TMP_Text>(true);
                labelAlpha = _label != null ? _label.alpha : 1f;
            }

            int _count = Prompt.Options.Count;
            for (int _i = buttons.Count; _i < _count; _i++) {
                Button _button = Instantiate(optionPrefab, optionParent != null ? optionParent : transform, false);
                int _index = _i;
                _button.onClick.AddListener(() => {
                    if (Prompt != null && !Dialogue.IsCurrentFrame(shownFrame)) Prompt.Choose(_index);
                });
                ChoiceOptionButton _option = _button.gameObject.AddComponent<ChoiceOptionButton>();
                _option.View = this;
                _option.Index = _index;
                buttons.Add(_button);
            }
            for (int _i = 0; _i < _count; _i++) buttons[_i].gameObject.SetActive(true);
            HideButtons(_count);
            shownButtons = _count;
        }

        private void HideButtons(int _from) {
            for (int _i = _from; _i < buttons.Count; _i++) {
                if (buttons[_i] != null) buttons[_i].gameObject.SetActive(false);
            }
            shownButtons = Mathf.Min(shownButtons, _from);
        }

        private void DestroyButtons() {
            for (int _i = 0; _i < buttons.Count; _i++) {
                if (buttons[_i] != null) Destroy(buttons[_i].gameObject);
            }
            buttons.Clear();
            shownButtons = 0;
        }

        /// <summary> Gives the UI focus to the button of the selected option, so a keyboard or a gamepad can move from it and press it </summary>
        private void FocusSelected() {
            EventSystem _events = EventSystem.current;
            int _index = Prompt != null ? Prompt.SelectedIndex : -1;
            if (_events == null || _events.alreadySelecting || _index < 0 || _index >= shownButtons) return;
            if (_events.currentSelectedGameObject == buttons[_index].gameObject) return;
            focusing = true;
            _events.SetSelectedGameObject(buttons[_index].gameObject);
            focusing = false;
        }

        private void UpdateTimer() {
            if (timerFill == null) return;
            bool _hasTimer = Prompt != null && Prompt.HasTimer;
            if (timerFill.gameObject.activeSelf != _hasTimer) timerFill.gameObject.SetActive(_hasTimer);
            if (_hasTimer) timerFill.fillAmount = Prompt.Remaining01;
        }

        private void Unsubscribe() {
            if (Prompt != null) Prompt.Changed -= OnPromptChanged;
        }

        private ChoiceOptionState StateAt(int _index) {
            if (Prompt == null || _index < 0 || _index >= Prompt.Options.Count) return null;
            return Prompt.Options[_index];
        }

        private static string Resolve(LocalizedString _string) {
            if (_string == null || _string.IsEmpty) return string.Empty;
            try {
                return _string.GetLocalizedString() ?? string.Empty;
            } catch (Exception) {
                return string.Empty;
            }
        }
        #endregion
    }
}
