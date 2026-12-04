using System;
using System.Collections.Generic;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;

namespace HarryTools.InputTool {
    /// <summary> One interactive rebinding of a binding slot. Listens for a control, reports conflicts within the same map and applies the result </summary>
    public sealed class RebindOperation {
        // ==================== VARIABLES ===================
        #region Public Variables
        public RebindStatus Status => status;
        public InputAction Action => action;
        public BindingSlot Slot => slot;
        /// <summary> Composite part being rebound, or null </summary>
        public string Part => part;
        /// <summary> Path of the chosen control, set once a control is picked </summary>
        public string CandidatePath => candidatePath;
        /// <summary> Bindings of the same map that occupy a slot and already use <see cref="CandidatePath"/> </summary>
        public IReadOnlyList<BindingConflict> Conflicts => conflicts;

        public event Action<RebindOperation> ConflictDetected;
        public event Action<RebindOperation> Completed;
        public event Action<RebindOperation> Canceled;
        #endregion

        #region Private Variables
        private const float WaitForAnother = 0.1f;
        private const string GamepadPath = "<Gamepad>";
        private static readonly string[] excludedPaths = { "<Mouse>/position", "<Mouse>/delta", "<Pointer>/position", "<Pointer>/delta" };
        private static readonly string[] keyboardMousePaths = { "<Keyboard>", "<Mouse>" };
        private static readonly BindingSlot[] allSlots = { BindingSlot.KeyboardPrimary, BindingSlot.KeyboardSecondary, BindingSlot.GamepadPrimary, BindingSlot.GamepadSecondary };

        private readonly InputAction action;
        private readonly BindingSlot slot;
        private readonly string part;
        private readonly int bindingIndex;
        private readonly string cancelPath;
        // Told when the operation ends, with whether any binding changed
        private readonly Action<RebindOperation, bool> onFinished;
        private readonly List<BindingConflict> conflicts = new List<BindingConflict>();
        private readonly List<InputControl> rejected = new List<InputControl>();

        private RebindStatus status;
        private string candidatePath;
        private string previousPath;
        private bool wasEnabled;
        private bool restarting;
        private InputActionRebindingExtensions.RebindingOperation unityOperation;
        #endregion

        // ==================== CONSTRUCTOR ====================
        internal RebindOperation(InputAction _action, BindingSlot _slot, string _part, int _bindingIndex, string _cancelPath, Action<RebindOperation, bool> _onFinished) {
            action = _action;
            slot = _slot;
            part = _part;
            bindingIndex = _bindingIndex;
            cancelPath = _cancelPath;
            onFinished = _onFinished;
            status = RebindStatus.Listening;
        }

        // ==================== METHODS ====================
        #region Public Methods
        /// <summary> Answers a conflict. Only valid while <see cref="Status"/> is <see cref="RebindStatus.Conflict"/> </summary>
        public void Resolve(ConflictChoice _choice) {
            if (status != RebindStatus.Conflict) {
                throw new InvalidOperationException($"Resolve needs a rebinding in conflict, but '{action.name}' is {status}.");
            }

            switch (_choice) {
                case ConflictChoice.Swap:
                    for (int i = 0; i < conflicts.Count; i++) {
                        BindingOverrides.SetPath(conflicts[i].Action, conflicts[i].BindingIndex, previousPath);
                    }
                    Apply();
                    break;
                case ConflictChoice.KeepBoth:
                    Apply();
                    break;
                default:
                    Finish(RebindStatus.Canceled);
                    break;
            }
        }

        /// <summary> Stops the rebinding without changing any binding. Does nothing once it has finished </summary>
        public void Cancel() {
            if (status == RebindStatus.Listening && unityOperation != null) {
                // Ends through HandleUnityCancel
                unityOperation.Cancel();
                if (status == RebindStatus.Listening) Finish(RebindStatus.Canceled);
                return;
            }
            if (status == RebindStatus.Conflict) {
                Finish(RebindStatus.Canceled);
            }
        }
        #endregion

        // ==================== INTERNAL ====================
        #region Internal
        internal void Start() {
            wasEnabled = action.enabled;
            previousPath = action.bindings[bindingIndex].effectivePath ?? "";
            if (wasEnabled) action.Disable();

            try {
                unityOperation = action.PerformInteractiveRebinding(bindingIndex)
                    .OnMatchWaitForAnother(WaitForAnother)
                    .OnApplyBinding(HandleApplyBinding)
                    .OnComplete(HandleUnityComplete)
                    .OnCancel(HandleUnityCancel);
                for (int i = 0; i < excludedPaths.Length; i++) {
                    unityOperation.WithControlsExcluding(excludedPaths[i]);
                }
                if (!string.IsNullOrEmpty(cancelPath)) {
                    unityOperation.WithCancelingThrough(cancelPath);
                }
                if (BindingSlots.DeviceOf(slot) == SlotDevice.Gamepad) {
                    unityOperation.WithControlsHavingToMatchPath(GamepadPath);
                    unityOperation.OnPotentialMatch(HandlePotentialMatch);
                } else {
                    for (int i = 0; i < keyboardMousePaths.Length; i++) {
                        unityOperation.WithControlsHavingToMatchPath(keyboardMousePaths[i]);
                    }
                }
                unityOperation.Start();
            } catch {
                DisposeUnityOperation();
                if (wasEnabled) action.Enable();
                status = RebindStatus.Canceled;
                throw;
            }
        }
        #endregion

        // ==================== PRIVATE ====================
        #region Unity Callbacks
        // The package writes the path itself, so the Unity operation never applies it
        private void HandleApplyBinding(InputActionRebindingExtensions.RebindingOperation _operation, string _path) {
            candidatePath = _path;
        }

        // Gamepad controls outside the generic whitelist are dropped and listening goes on
        private void HandlePotentialMatch(InputActionRebindingExtensions.RebindingOperation _operation) {
            rejected.Clear();
            InputControlList<InputControl> _candidates = _operation.candidates;
            for (int i = 0; i < _candidates.Count; i++) {
                if (!GamepadControls.TryToGeneric(_candidates[i], out _)) rejected.Add(_candidates[i]);
            }
            for (int i = 0; i < rejected.Count; i++) {
                _operation.RemoveCandidate(rejected[i]);
            }
            rejected.Clear();

            if (_operation.candidates.Count > 0) return;

            // A match time is already recorded, so without candidates the wait would complete empty. Start over instead
            restarting = true;
            _operation.Cancel();
            restarting = false;
            _operation.Start();
        }

        private void HandleUnityComplete(InputActionRebindingExtensions.RebindingOperation _operation) {
            InputControl _control = _operation.selectedControl;
            DisposeUnityOperation();

            if (_control == null || string.IsNullOrEmpty(candidatePath)) {
                Finish(RebindStatus.Canceled);
                return;
            }
            if (BindingSlots.DeviceOf(slot) == SlotDevice.Gamepad) {
                if (!GamepadControls.TryToGeneric(_control, out candidatePath)) {
                    Finish(RebindStatus.Canceled);
                    return;
                }
            }

            FindConflicts();
            if (conflicts.Count == 0) {
                Apply();
                return;
            }

            status = RebindStatus.Conflict;
            ConflictDetected?.Invoke(this);
        }

        private void HandleUnityCancel(InputActionRebindingExtensions.RebindingOperation _operation) {
            if (restarting) return;
            DisposeUnityOperation();
            if (status == RebindStatus.Listening) Finish(RebindStatus.Canceled);
        }
        #endregion

        #region Private Methods
        private void Apply() {
            BindingOverrides.SetPath(action, bindingIndex, candidatePath);
            Finish(RebindStatus.Completed);
        }

        private void Finish(RebindStatus _status) {
            DisposeUnityOperation();
            status = _status;
            if (wasEnabled && !action.enabled) action.Enable();

            onFinished?.Invoke(this, _status == RebindStatus.Completed);
            if (_status == RebindStatus.Completed) {
                Completed?.Invoke(this);
            } else {
                Canceled?.Invoke(this);
            }
        }

        private void DisposeUnityOperation() {
            if (unityOperation == null) return;
            InputActionRebindingExtensions.RebindingOperation _operation = unityOperation;
            unityOperation = null;
            _operation.Dispose();
        }

        // Every slot binding of the map, other than the one being rebound, whose effective path equals the candidate.
        // Both sides are compared in the <Gamepad>/control form and without case
        private void FindConflicts() {
            conflicts.Clear();
            InputActionMap _map = action.actionMap;
            if (_map == null) return;
            string _candidate = GamepadControls.Normalize(candidatePath);

            ReadOnlyArray<InputAction> _actions = _map.actions;
            for (int a = 0; a < _actions.Count; a++) {
                InputAction _other = _actions[a];
                ReadOnlyArray<InputBinding> _bindings = _other.bindings;
                for (int i = 0; i < _bindings.Count; i++) {
                    if (_bindings[i].isComposite) continue;
                    if (_other == action && i == bindingIndex) continue;
                    if (!string.Equals(GamepadControls.Normalize(_bindings[i].effectivePath), _candidate, StringComparison.OrdinalIgnoreCase)) continue;
                    if (!TryGetSlot(_other, i, out BindingSlot _slot)) continue;

                    string _part = _bindings[i].isPartOfComposite ? _bindings[i].name : null;
                    conflicts.Add(new BindingConflict(_other, _slot, _part, i));
                }
            }
        }

        private static bool TryGetSlot(InputAction _action, int _index, out BindingSlot _slot) {
            ReadOnlyArray<InputBinding> _bindings = _action.bindings;
            int _topLevel = _index;
            while (_topLevel > 0 && _bindings[_topLevel].isPartOfComposite) _topLevel--;

            for (int i = 0; i < allSlots.Length; i++) {
                _slot = allSlots[i];
                if (BindingSlots.Find(_action, _slot) == _topLevel) return true;
            }
            _slot = BindingSlot.KeyboardPrimary;
            return false;
        }
        #endregion
    }
}
