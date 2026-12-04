using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace HarryTools.InputTool.Samples {
    /// <summary> Controls screen: a tab per device family with one row per rebindable action, the conflict popup and the control settings </summary>
    public sealed class ControlsScreen : MonoBehaviour {
        // ==================== VARIABLES ===================
        #region Private Variables
        [Header("Bindings")]
        [Tooltip("Action map whose actions are listed"), SerializeField]
        private string mapName = "Gameplay";

        [Tooltip("Actions left out of the list"), SerializeField]
        private List<string> hiddenActions = new List<string> { "Look" };

        [SerializeField] private Button keyboardTab;
        [SerializeField] private Button gamepadTab;
        [SerializeField] private GameObject secondaryHeader;
        [SerializeField] private GameObject clearHeader;
        [SerializeField] private RectTransform rowsRoot;
        [SerializeField] private RebindRow rowPrefab;
        [SerializeField] private Button resetAllButton;
        [SerializeField] private TMP_Text deviceLabel;
        [SerializeField] private ConflictPopup popup;

        [Header("Control settings")]
        [SerializeField] private Slider mouseSensitivity;
        [SerializeField] private TMP_Text mouseSensitivityValue;
        [SerializeField] private Slider stickSensitivity;
        [SerializeField] private TMP_Text stickSensitivityValue;
        [SerializeField] private Toggle invertMouseY;
        [SerializeField] private Toggle invertGamepadY;
        [SerializeField] private Toggle vibration;
        [SerializeField] private Slider vibrationIntensity;
        [SerializeField] private TMP_Text vibrationIntensityValue;
        [SerializeField] private Button testVibrationButton;

        private readonly List<RebindEntry> entries = new List<RebindEntry>();
        private readonly List<RebindRow> rows = new List<RebindRow>();
        private SlotDevice shownDevice = SlotDevice.KeyboardMouse;
        private int lastRebindEndFrame = -1;
        // The instances subscribed to in OnEnable, so OnDisable does not reach the package again while it is shutting down
        private DeviceTracker subscribedDevice;
        private BindingsApi subscribedBindings;
        private ControlSettings subscribedControls;
        #endregion

        // ==================== UNITY ====================
        #region Unity
        private void OnEnable() {
            keyboardTab.onClick.AddListener(ShowKeyboard);
            gamepadTab.onClick.AddListener(ShowGamepad);
            resetAllButton.onClick.AddListener(ResetAll);
            testVibrationButton.onClick.AddListener(TestVibration);
            mouseSensitivity.onValueChanged.AddListener(SetMouseSensitivity);
            stickSensitivity.onValueChanged.AddListener(SetStickSensitivity);
            invertMouseY.onValueChanged.AddListener(SetInvertMouseY);
            invertGamepadY.onValueChanged.AddListener(SetInvertGamepadY);
            vibration.onValueChanged.AddListener(SetVibration);
            vibrationIntensity.onValueChanged.AddListener(SetVibrationIntensity);

            popup.gameObject.SetActive(false);
            subscribedDevice = GameInput.Device;
            subscribedBindings = GameInput.Bindings;
            subscribedControls = GameInput.Controls;
            subscribedDevice.Changed += HandleDeviceChanged;
            subscribedBindings.Changed += RefreshRows;
            subscribedControls.Changed += RefreshControls;

            ShowDevice(subscribedDevice.IsGamepad ? SlotDevice.Gamepad : SlotDevice.KeyboardMouse);
            RefreshControls();
            RefreshDeviceLabel();
        }

        private void OnDisable() {
            keyboardTab.onClick.RemoveListener(ShowKeyboard);
            gamepadTab.onClick.RemoveListener(ShowGamepad);
            resetAllButton.onClick.RemoveListener(ResetAll);
            testVibrationButton.onClick.RemoveListener(TestVibration);
            mouseSensitivity.onValueChanged.RemoveListener(SetMouseSensitivity);
            stickSensitivity.onValueChanged.RemoveListener(SetStickSensitivity);
            invertMouseY.onValueChanged.RemoveListener(SetInvertMouseY);
            invertGamepadY.onValueChanged.RemoveListener(SetInvertGamepadY);
            vibration.onValueChanged.RemoveListener(SetVibration);
            vibrationIntensity.onValueChanged.RemoveListener(SetVibrationIntensity);

            if (subscribedDevice != null) subscribedDevice.Changed -= HandleDeviceChanged;
            if (subscribedBindings != null) subscribedBindings.Changed -= RefreshRows;
            if (subscribedControls != null) subscribedControls.Changed -= RefreshControls;
            subscribedDevice = null;
            subscribedBindings = null;
            subscribedControls = null;
        }
        #endregion

        // ==================== METHODS ====================
        #region Public Methods
        /// <summary> False while a rebinding is running, and in the frame one ended, so the press that ended it does not start another through the UI </summary>
        public bool CanStartRebind => GameInput.Bindings.Active == null && Time.frameCount != lastRebindEndFrame;

        public void ShowConflict(RebindOperation _operation) {
            popup.Show(_operation);
        }

        public void NotifyRebindEnded() {
            lastRebindEndFrame = Time.frameCount;
        }
        #endregion

        // ==================== TABS AND ROWS ====================
        #region Tabs And Rows
        private void ShowKeyboard() {
            // A rebinding of the tab being left would end on a row that is about to be reused
            CancelRebind();
            ShowDevice(SlotDevice.KeyboardMouse);
        }

        private void ShowGamepad() {
            CancelRebind();
            ShowDevice(SlotDevice.Gamepad);
        }

        private void HandleDeviceChanged(DeviceKind _previous, DeviceKind _current) {
            RefreshDeviceLabel();
            // The control pressed during a rebinding can come from the other device family. The tab stays, or the rebinding would be cancelled before it completes
            if (GameInput.Bindings.Active != null) return;
            SlotDevice _device = _current == DeviceKind.KeyboardMouse ? SlotDevice.KeyboardMouse : SlotDevice.Gamepad;
            if (_device != shownDevice) ShowDevice(_device);
        }

        private void CancelRebind() {
            RebindOperation _active = GameInput.Bindings.Active;
            if (_active != null) _active.Cancel();
        }

        private void RefreshDeviceLabel() {
            deviceLabel.text = "Device: " + GameInput.Device.Current;
        }

        private void ShowDevice(SlotDevice _device) {
            popup.Hide();
            shownDevice = _device;

            bool _keyboard = _device == SlotDevice.KeyboardMouse;
            keyboardTab.interactable = !_keyboard;
            gamepadTab.interactable = _keyboard;
            secondaryHeader.SetActive(_keyboard);
            clearHeader.SetActive(_keyboard);

            BuildRows();
        }

        private void BuildRows() {
            entries.Clear();
            InputActionAsset _asset = GameInput.Actions;
            InputActionMap _map = _asset != null ? _asset.FindActionMap(mapName) : null;
            if (_map != null) GameInput.Bindings.GetEntries(_map, shownDevice, entries);
            entries.RemoveAll(IsHidden);

            for (int i = 0; i < entries.Count; i++) {
                if (i == rows.Count) rows.Add(Instantiate(rowPrefab, rowsRoot));
                rows[i].gameObject.SetActive(true);
                rows[i].Setup(entries[i], shownDevice, this);
            }
            for (int i = entries.Count; i < rows.Count; i++) {
                rows[i].gameObject.SetActive(false);
            }
        }

        private bool IsHidden(RebindEntry _entry) {
            return hiddenActions.Contains(_entry.Action.name);
        }

        private void RefreshRows() {
            for (int i = 0; i < entries.Count; i++) {
                rows[i].Refresh();
            }
        }

        private void ResetAll() {
            if (!CanStartRebind) return;
            GameInput.Bindings.ResetAll();
            GameInput.Controls.ResetToDefaults();
        }
        #endregion

        // ==================== CONTROL SETTINGS ====================
        #region Control Settings
        private void RefreshControls() {
            ControlSettingsData _data = GameInput.Controls.Current;
            mouseSensitivity.SetValueWithoutNotify(_data.mouseSensitivity);
            stickSensitivity.SetValueWithoutNotify(_data.stickSensitivity);
            invertMouseY.SetIsOnWithoutNotify(_data.invertMouseY);
            invertGamepadY.SetIsOnWithoutNotify(_data.invertGamepadY);
            vibration.SetIsOnWithoutNotify(_data.vibrationEnabled);
            vibrationIntensity.SetValueWithoutNotify(_data.vibrationIntensity);
            mouseSensitivityValue.text = _data.mouseSensitivity.ToString("0.00");
            stickSensitivityValue.text = _data.stickSensitivity.ToString("0.00");
            vibrationIntensityValue.text = _data.vibrationIntensity.ToString("0.00");
            vibrationIntensity.interactable = _data.vibrationEnabled;
            testVibrationButton.interactable = _data.vibrationEnabled;
        }

        private void SetMouseSensitivity(float _value) {
            ControlSettingsData _data = GameInput.Controls.Current;
            _data.mouseSensitivity = _value;
            GameInput.Controls.Set(_data);
        }

        private void SetStickSensitivity(float _value) {
            ControlSettingsData _data = GameInput.Controls.Current;
            _data.stickSensitivity = _value;
            GameInput.Controls.Set(_data);
        }

        private void SetInvertMouseY(bool _value) {
            ControlSettingsData _data = GameInput.Controls.Current;
            _data.invertMouseY = _value;
            GameInput.Controls.Set(_data);
        }

        private void SetInvertGamepadY(bool _value) {
            ControlSettingsData _data = GameInput.Controls.Current;
            _data.invertGamepadY = _value;
            GameInput.Controls.Set(_data);
        }

        private void SetVibration(bool _value) {
            ControlSettingsData _data = GameInput.Controls.Current;
            _data.vibrationEnabled = _value;
            GameInput.Controls.Set(_data);
        }

        private void SetVibrationIntensity(float _value) {
            ControlSettingsData _data = GameInput.Controls.Current;
            _data.vibrationIntensity = _value;
            GameInput.Controls.Set(_data);
        }

        private void TestVibration() {
            GameInput.Controls.Rumble(1f, 1f, 0.5f);
        }
        #endregion
    }
}
