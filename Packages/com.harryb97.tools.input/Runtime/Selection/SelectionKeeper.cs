using System;
using System.Collections.Generic;
using HarryTools.DomainReload;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace HarryTools.InputTool {
    /// <summary> Remembers the last element the player used in each <see cref="SelectionPanel"/> and keeps something selected while the UI is driven with a gamepad or the keyboard. Mouse use clears the selection. Runs on <see cref="InputRunner.Ticked"/> </summary>
    internal sealed class SelectionKeeper {
        // ==================== VARIABLES ===================
        #region Private Variables
        // Enabled panels in activation order. The last one is the current panel
        private static readonly List<SelectionPanel> panels = new List<SelectionPanel>();

        private readonly DeviceTracker device;
        private readonly Action tickHandler;
        private readonly Action<InputDevice> inputUsedHandler;
        private InputRunner runner;
        private bool disposed;

        // True while the last real input came from a gamepad or the keyboard, false after mouse use
        private bool navigating;
        // Set when navigation starts after mouse use: the next selection pass re-applies the order even over a valid selection
        private bool focusPending;
        private SelectionPanel lastPanel;

        // Cached lookups, refreshed only when the selected or hovered object changes
        private GameObject selectedSeen;
        private Selectable selectedSelectable;
        private SelectionPanel selectedPanel;
        private InputField selectedInputField;
        private TMP_InputField selectedTmpInputField;
        private GameObject hoveredSeen;
        private Selectable hoveredSelectable;
        private SelectionPanel hoveredPanel;

        private Mouse trackedMouse;
        private Vector2 lastMousePosition;
        private int pointerFrame = -10;
        #endregion

        // ==================== CONSTRUCTOR ====================
        /// <summary> Does nothing when <paramref name="_settings"/> is missing or does not manage the selection, or outside Play mode </summary>
        internal SelectionKeeper(GameInputSettings _settings, DeviceTracker _device) {
            device = _device;
            tickHandler = Tick;
            inputUsedHandler = OnInputUsed;
            navigating = device.IsGamepad;
            focusPending = navigating;
            if (_settings == null || !_settings.ManageSelection) return;

            runner = InputRunner.Ensure();
            if (runner == null) return;
            runner.Ticked += tickHandler;
            device.InputUsed += inputUsedHandler;
        }

        // ==================== INTERNAL ====================
        #region Internal
        internal static void Register(SelectionPanel _panel) {
            panels.Remove(_panel);
            panels.Add(_panel);
        }

        internal static void Unregister(SelectionPanel _panel) {
            panels.Remove(_panel);
        }

        /// <summary> Forgets every registered panel. Runs on reload, when the panels of the previous Play session are gone </summary>
        [ExecuteOnReload]
        internal static void ClearPanels() {
            panels.Clear();
        }

        internal void Dispose() {
            if (disposed) return;
            disposed = true;
            if (runner != null) runner.Ticked -= tickHandler;
            runner = null;
            device.InputUsed -= inputUsedHandler;
        }

        internal void Tick() {
            if (disposed) return;
            EventSystem _eventSystem = EventSystem.current;
            if (_eventSystem == null) return;

            SelectionPanel _panel = CurrentPanel();
            TrackSelected(_eventSystem.currentSelectedGameObject);

            if (!navigating) {
                lastPanel = _panel;
                TrackPointer(_eventSystem);
                return;
            }

            bool _force = focusPending;
            focusPending = false;
            bool _panelChanged = _panel != lastPanel;
            lastPanel = _panel;
            KeepSelection(_eventSystem, _panel, _panelChanged, _force);
        }
        #endregion

        // ==================== PRIVATE ====================
        #region Private Methods
        private static SelectionPanel CurrentPanel() {
            for (int i = panels.Count - 1; i >= 0; i--) {
                SelectionPanel _panel = panels[i];
                if (_panel != null && _panel.isActiveAndEnabled) return _panel;
            }
            return null;
        }

        private void TrackSelected(GameObject _selected) {
            if (_selected == selectedSeen) return;
            selectedSeen = _selected;
            selectedSelectable = null;
            selectedPanel = null;
            selectedInputField = null;
            selectedTmpInputField = null;
            if (_selected == null) return;

            if (_selected.TryGetComponent(out Selectable _selectable)) selectedSelectable = _selectable;
            selectedInputField = selectedSelectable as InputField;
            selectedTmpInputField = selectedSelectable as TMP_InputField;
            selectedPanel = _selected.GetComponentInParent<SelectionPanel>();
            if (selectedPanel != null && IsUsable(selectedSelectable)) selectedPanel.LastInteracted = selectedSelectable;
        }

        /// <summary> True while the selected object is a text field being edited </summary>
        private bool IsEditingText() {
            if (selectedInputField != null && selectedInputField.isFocused) return true;
            return selectedTmpInputField != null && selectedTmpInputField.isFocused;
        }

        /// <summary> With the mouse in use, the selectable under the pointer becomes the last element of its panel on ticks where the mouse moved or a button is held </summary>
        private void TrackPointer(EventSystem _eventSystem) {
            Mouse _mouse = Mouse.current;
            if (_mouse == null) return;

            Vector2 _position = _mouse.position.ReadValue();
            if (_mouse != trackedMouse) {
                // A new mouse only sets the baseline, it is not movement
                trackedMouse = _mouse;
                lastMousePosition = _position;
            }
            bool _active = _position != lastMousePosition || _mouse.leftButton.isPressed || _mouse.rightButton.isPressed || _mouse.middleButton.isPressed;
            lastMousePosition = _position;
            int _frame = Time.frameCount;
            if (_active) pointerFrame = _frame;
            // One extra frame, since the UI module may raycast after this tick in the same frame
            if (_frame - pointerFrame > 1) return;

            InputSystemUIInputModule _module = _eventSystem.currentInputModule as InputSystemUIInputModule;
            if (_module == null) return;

            GameObject _hovered = _module.GetLastRaycastResult(_mouse.deviceId).gameObject;
            if (_hovered != hoveredSeen) {
                hoveredSeen = _hovered;
                hoveredSelectable = _hovered != null ? _hovered.GetComponentInParent<Selectable>() : null;
                hoveredPanel = hoveredSelectable != null ? hoveredSelectable.GetComponentInParent<SelectionPanel>() : null;
            }
            if (hoveredPanel != null && IsUsable(hoveredSelectable)) hoveredPanel.LastInteracted = hoveredSelectable;
        }

        /// <param name="_force"> Navigation just started after mouse use: the current panel's last or initial element replaces a valid selection too </param>
        private void KeepSelection(EventSystem _eventSystem, SelectionPanel _panel, bool _panelChanged, bool _force) {
            GameObject _current = _eventSystem.currentSelectedGameObject;
            if (IsCurrentValid(_current)) {
                if (IsEditingText() || _panel == null) return;
                // A panel that just became current takes the focus from elements outside it
                if (!_force && (!_panelChanged || selectedPanel == _panel)) return;
                GameObject _inPanel = PanelCandidate(_panel);
                if (_inPanel != null && _inPanel != _current) Select(_eventSystem, _inPanel);
                return;
            }

            GameObject _target = PanelCandidate(_panel);
            if (_target == null && IsUsable(_eventSystem.firstSelectedGameObject)) _target = _eventSystem.firstSelectedGameObject;
            if (_target != null) Select(_eventSystem, _target);
        }

        private bool IsCurrentValid(GameObject _current) {
            if (_current == null || !_current.activeInHierarchy) return false;
            // TrackSelected already cached the selectable of the current object this tick
            return selectedSelectable == null || IsUsable(selectedSelectable);
        }

        private static GameObject PanelCandidate(SelectionPanel _panel) {
            if (_panel == null) return null;
            if (IsUsable(_panel.LastInteracted)) return _panel.LastInteracted.gameObject;
            if (IsUsable(_panel.Initial)) return _panel.Initial.gameObject;
            return null;
        }

        private static bool IsUsable(Selectable _selectable) {
            return _selectable != null && _selectable.IsActive() && _selectable.IsInteractable();
        }

        private static bool IsUsable(GameObject _go) {
            if (_go == null || !_go.activeInHierarchy) return false;
            return !_go.TryGetComponent(out Selectable _selectable) || IsUsable(_selectable);
        }

        private void Select(EventSystem _eventSystem, GameObject _target) {
            if (_eventSystem.alreadySelecting) return;
            _eventSystem.SetSelectedGameObject(_target);
            TrackSelected(_eventSystem.currentSelectedGameObject);
        }

        /// <summary> Runs inside the input system's event processing, before the EventSystem handles the same input </summary>
        private void OnInputUsed(InputDevice _source) {
            if (disposed) return;
            if (_source is Mouse) {
                if (!navigating) return;
                navigating = false;
                focusPending = false;
                Deselect();
                return;
            }

            // A key or a gamepad input. Moving between them keeps the selection as it is
            if (navigating) return;
            navigating = true;
            // Applied here, before the UI module reads this frame's input, so the press that wakes navigation acts on the refocused element and not on a stale click selection
            focusPending = false;
            EventSystem _eventSystem = EventSystem.current;
            if (_eventSystem == null) return;
            SelectionPanel _panel = CurrentPanel();
            TrackSelected(_eventSystem.currentSelectedGameObject);
            lastPanel = _panel;
            KeepSelection(_eventSystem, _panel, false, true);
        }

        /// <summary> Clears the selection when the mouse takes over, except for a text field being edited </summary>
        private void Deselect() {
            EventSystem _eventSystem = EventSystem.current;
            if (_eventSystem == null || _eventSystem.alreadySelecting || _eventSystem.currentSelectedGameObject == null) return;
            TrackSelected(_eventSystem.currentSelectedGameObject);
            if (IsEditingText()) return;
            _eventSystem.SetSelectedGameObject(null);
        }
        #endregion
    }
}
