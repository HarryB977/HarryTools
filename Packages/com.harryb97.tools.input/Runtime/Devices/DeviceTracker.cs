using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.LowLevel;

namespace HarryTools.InputTool {
    /// <summary> Follows which kind of device the player is using, ignoring noise such as mouse jitter and stick drift </summary>
    public sealed class DeviceTracker : IDisposable {
        // ==================== VARIABLES ===================
        #region Public Variables
        /// <summary> Kind in use. Starts as keyboard and mouse </summary>
        public DeviceKind Current => current;
        public bool IsGamepad => current != DeviceKind.KeyboardMouse;

        /// <summary> The gamepad that last produced input. Null while keyboard and mouse is in use or after that gamepad disconnects </summary>
        public Gamepad CurrentGamepad => currentGamepad;

        /// <summary> Raised after the kind changes, with the previous and the new kind </summary>
        public event Action<DeviceKind, DeviceKind> Changed;

        /// <summary> Raised when the gamepad in use is removed or disconnected. Other gamepads are ignored </summary>
        public event Action<Gamepad> GamepadDisconnected;

        /// <summary> Raised for every input that counts as real use (a key, a mouse button, mouse movement past the threshold, a gamepad button or stick), with the device that produced it. Raised after <see cref="Changed"/> </summary>
        internal event Action<InputDevice> InputUsed;
        #endregion

        #region Private Variables
        private const double MouseResetSeconds = 0.5;

        private readonly float mouseThreshold;
        private readonly float stickDeadzone;
        private readonly Action<InputEventPtr, InputDevice> onEventHandler;
        private readonly Action<InputDevice, InputDeviceChange> onDeviceChangeHandler;
        private DeviceKind current = DeviceKind.KeyboardMouse;
        private Gamepad currentGamepad;
        private float mouseAccumulated;
        private double lastMouseTime;
        private bool disposed;
        #endregion

        // ==================== METHODS ====================
        #region Public Methods
        public DeviceTracker(float _mouseThreshold, float _stickDeadzone) {
            mouseThreshold = _mouseThreshold;
            stickDeadzone = _stickDeadzone;
            onEventHandler = OnEvent;
            onDeviceChangeHandler = OnDeviceChange;
            InputSystem.onEvent += onEventHandler;
            InputSystem.onDeviceChange += onDeviceChangeHandler;
        }

        /// <summary> Stops listening to the input system </summary>
        public void Dispose() {
            if (disposed) return;
            disposed = true;
            InputSystem.onEvent -= onEventHandler;
            InputSystem.onDeviceChange -= onDeviceChangeHandler;
            Changed = null;
            GamepadDisconnected = null;
            InputUsed = null;
        }
        #endregion

        // ==================== PRIVATE ====================
        #region Private Methods
        private void OnEvent(InputEventPtr _eventPtr, InputDevice _device) {
            if (_device == null) return;
            if (!_eventPtr.IsA<StateEvent>() && !_eventPtr.IsA<DeltaStateEvent>()) return;
            if (!DeviceClassifier.TryClassify(_device, out DeviceKind _kind)) return;

            if (_kind == DeviceKind.KeyboardMouse) {
                if (_device is Keyboard _keyboard) {
                    if (HasKeyPressed(_keyboard, _eventPtr)) Switch(DeviceKind.KeyboardMouse, null, _keyboard);
                } else if (_device is Mouse _mouse) {
                    HandleMouse(_mouse, _eventPtr);
                }
                return;
            }

            Gamepad _gamepad = (Gamepad)_device;
            if (HasGamepadInput(_gamepad, _eventPtr)) Switch(_kind, _gamepad, _gamepad);
        }

        private static bool HasKeyPressed(Keyboard _keyboard, InputEventPtr _eventPtr) {
            var _keys = _keyboard.allKeys;
            for (int i = 0; i < _keys.Count; i++) {
                if (IsPressedInEvent(_keys[i], _eventPtr)) return true;
            }
            return false;
        }

        private void HandleMouse(Mouse _mouse, InputEventPtr _eventPtr) {
            if (IsPressedInEvent(_mouse.leftButton, _eventPtr) || IsPressedInEvent(_mouse.rightButton, _eventPtr)
                || IsPressedInEvent(_mouse.middleButton, _eventPtr)) {
                Switch(DeviceKind.KeyboardMouse, null, _mouse);
                return;
            }

            if (!_mouse.delta.ReadValueFromEvent(_eventPtr, out Vector2 _delta)) return;
            float _magnitude = _delta.magnitude;
            if (_magnitude <= 0f) return;

            double _time = _eventPtr.time;
            if (_time - lastMouseTime > MouseResetSeconds) mouseAccumulated = 0f;
            lastMouseTime = _time;
            mouseAccumulated += _magnitude;
            if (mouseAccumulated >= mouseThreshold) Switch(DeviceKind.KeyboardMouse, null, _mouse);
        }

        private bool HasGamepadInput(Gamepad _gamepad, InputEventPtr _eventPtr) {
            if (_gamepad.leftStick.HasValueChangeInEvent(_eventPtr) && _gamepad.leftStick.ReadValueFromEvent(_eventPtr, out Vector2 _left) && _left.magnitude > stickDeadzone) return true;
            if (_gamepad.rightStick.HasValueChangeInEvent(_eventPtr) && _gamepad.rightStick.ReadValueFromEvent(_eventPtr, out Vector2 _right) && _right.magnitude > stickDeadzone) return true;

            // Only buttons that belong to the gamepad itself or its dpad: the stick directions are covered by the magnitude check
            var _controls = _gamepad.allControls;
            for (int i = 0; i < _controls.Count; i++) {
                if (!(_controls[i] is ButtonControl _button)) continue;
                InputControl _parent = _button.parent;
                if (_parent != _gamepad && _parent != _gamepad.dpad) continue;
                if (IsPressedInEvent(_button, _eventPtr)) return true;
            }
            return false;
        }

        private static bool IsPressedInEvent(ButtonControl _button, InputEventPtr _eventPtr) {
            return _button.HasValueChangeInEvent(_eventPtr) && _button.ReadValueFromEvent(_eventPtr, out float _value) && _value >= _button.pressPoint;
        }

        private void Switch(DeviceKind _kind, Gamepad _gamepad, InputDevice _source) {
            mouseAccumulated = 0f;
            currentGamepad = _gamepad;
            if (_kind != current) {
                DeviceKind _previous = current;
                current = _kind;
                Changed?.Invoke(_previous, _kind);
            }
            InputUsed?.Invoke(_source);
        }

        private void OnDeviceChange(InputDevice _device, InputDeviceChange _change) {
            if (_change != InputDeviceChange.Removed && _change != InputDeviceChange.Disconnected) return;
            if (currentGamepad == null || _device != currentGamepad) return;

            Gamepad _gone = currentGamepad;
            currentGamepad = null;
            GamepadDisconnected?.Invoke(_gone);
        }
        #endregion
    }
}
