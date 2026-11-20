using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace HarryTools.InputTool {
    /// <summary> Remembers the last element the player used in each <see cref="SelectionPanel"/> and keeps something selected while a gamepad is in use. Runs on <see cref="InputRunner.Ticked"/> </summary>
    internal sealed class SelectionKeeper {
        // ==================== VARIABLES ===================
        #region Private Variables
        // Enabled panels in activation order. The last one is the current panel
        private static readonly List<SelectionPanel> panels = new List<SelectionPanel>();

        private readonly DeviceTracker device;
        private readonly Action tickHandler;
        private readonly Action<DeviceKind, DeviceKind> deviceChangedHandler;
        private InputRunner runner;
        private bool disposed;

        private SelectionPanel lastPanel;
        private int gamepadFrame = -1;

        // Cached lookups, refreshed only when the selected or hovered object changes
        private GameObject selectedSeen;
        private Selectable selectedSelectable;
        private SelectionPanel selectedPanel;
        private GameObject hoveredSeen;
        private Selectable hoveredSelectable;
        private SelectionPanel hoveredPanel;

        private Mouse trackedMouse;
        private Vector2 lastMousePosition;
        private int pointerFrame = -10;
        #endregion

        // ==================== CONSTRUCTOR ====================
        /// <summary> Does nothing when <paramref name="_settings"/> is missing or does not manage the selection, or outside Play mode </summary>
        internal SelectionKeeper(InputSettings _settings, DeviceTracker _device) {
            device = _device;
            tickHandler = Tick;
            deviceChangedHandler = OnDeviceChanged;
            if (_settings == null || !_settings.ManageSelection) return;

            runner = InputRunner.Ensure();
            if (runner == null) return;
            runner.Ticked += tickHandler;
            device.Changed += deviceChangedHandler;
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

        /// <summary> Forgets every registered panel </summary>
        internal static void ClearPanels() {
            panels.Clear();
        }

        internal void Dispose() {
            if (disposed) return;
            disposed = true;
            if (runner != null) runner.Ticked -= tickHandler;
            runner = null;
            device.Changed -= deviceChangedHandler;
        }

        internal void Tick() {
            if (disposed) return;
            EventSystem _eventSystem = EventSystem.current;
            if (_eventSystem == null) return;

            SelectionPanel _panel = CurrentPanel();
            TrackSelected(_eventSystem.currentSelectedGameObject);

            if (!device.IsGamepad) {
                lastPanel = _panel;
                TrackPointer(_eventSystem);
                return;
            }

            // The press that woke the gamepad must not also submit the element selected for it
            if (Time.frameCount <= gamepadFrame) return;
            bool _panelChanged = _panel != lastPanel;
            lastPanel = _panel;
            KeepSelection(_eventSystem, _panel, _panelChanged);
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
            if (_selected == null) return;

            if (_selected.TryGetComponent(out Selectable _selectable)) selectedSelectable = _selectable;
            selectedPanel = _selected.GetComponentInParent<SelectionPanel>();
            if (selectedPanel != null && IsUsable(selectedSelectable)) selectedPanel.LastInteracted = selectedSelectable;
        }

        /// <summary> With keyboard and mouse, the selectable under the pointer becomes the last element of its panel on ticks where the mouse moved or a button is held </summary>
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

        private void KeepSelection(EventSystem _eventSystem, SelectionPanel _panel, bool _panelChanged) {
            GameObject _current = _eventSystem.currentSelectedGameObject;
            if (IsCurrentValid(_current)) {
                // A panel that just became current takes the focus from elements outside it
                if (!_panelChanged || _panel == null || selectedPanel == _panel) return;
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

        private void OnDeviceChanged(DeviceKind _previous, DeviceKind _current) {
            if (disposed) return;
            if (_current != DeviceKind.KeyboardMouse) {
                gamepadFrame = Time.frameCount;
                return;
            }

            EventSystem _eventSystem = EventSystem.current;
            if (_eventSystem == null || _eventSystem.alreadySelecting || _eventSystem.currentSelectedGameObject == null) return;
            _eventSystem.SetSelectedGameObject(null);
        }
        #endregion
    }
}
