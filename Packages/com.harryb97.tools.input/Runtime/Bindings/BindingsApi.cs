using System;
using System.Collections.Generic;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;

namespace HarryTools.InputTool {
    /// <summary> Rebinding, clearing and resetting of binding slots. Reached through <see cref="GameInput.Bindings"/> </summary>
    public sealed class BindingsApi {
        // ==================== VARIABLES ===================
        #region Public Variables
        /// <summary> The rebinding in progress, listening or in conflict. Null when there is none </summary>
        public RebindOperation Active => active;

        /// <summary> Raised after a rebinding completes, after clearing or resetting, and after loading saved bindings </summary>
        public event Action Changed;
        #endregion

        #region Private Variables
        private readonly Func<InputActionAsset> getActions;
        private readonly Func<string> getCancelPath;
        private RebindOperation active;
        #endregion

        // ==================== CONSTRUCTOR ====================
        internal BindingsApi(Func<InputActionAsset> _getActions, Func<string> _getCancelPath) {
            getActions = _getActions;
            getCancelPath = _getCancelPath;
        }

        // ==================== METHODS ====================
        #region Rebinding
        /// <summary> Starts listening for a control to bind to the slot. Cancels the rebinding in progress, if any </summary>
        /// <exception cref="ArgumentException"> The action has no such slot or part, or the slot is a composite and no part is given </exception>
        public RebindOperation Rebind(InputAction _action, BindingSlot _slot, string _part = null) {
            int _index = FindIndex(_action, _slot, _part);
            CancelActive();

            RebindOperation _operation = new RebindOperation(_action, _slot, _part, _index, getCancelPath(), HandleFinished);
            active = _operation;
            try {
                _operation.Start();
            } catch {
                if (active == _operation) active = null;
                throw;
            }
            return _operation;
        }

        /// <inheritdoc cref="Rebind(InputAction, BindingSlot, string)"/>
        public RebindOperation Rebind(InputActionReference _reference, BindingSlot _slot, string _part = null) {
            return Rebind(ResolveReference(_reference), _slot, _part);
        }
        #endregion

        #region Clear And Reset
        /// <summary> Leaves the slot without a control. A composite slot without a part clears every part </summary>
        public void Clear(InputAction _action, BindingSlot _slot, string _part = null) {
            if (_action == null) throw new ArgumentNullException(nameof(_action));
            int _index = BindingSlots.Find(_action, _slot, _part);
            if (_index < 0) throw MissingSlot(_action, _slot, _part);
            CancelActive();

            ReadOnlyArray<InputBinding> _bindings = _action.bindings;
            if (_bindings[_index].isComposite) {
                for (int i = _index + 1; i < _bindings.Count && _bindings[i].isPartOfComposite; i++) {
                    BindingOverrides.SetPath(_action, i, "");
                }
            } else {
                BindingOverrides.SetPath(_action, _index, "");
            }
            RaiseChanged();
        }

        public void Clear(InputActionReference _reference, BindingSlot _slot, string _part = null) {
            Clear(ResolveReference(_reference), _slot, _part);
        }

        /// <summary> Removes the path overrides of the action. Processor overrides are kept </summary>
        public void Reset(InputAction _action) {
            if (_action == null) throw new ArgumentNullException(nameof(_action));
            CancelActive();
            ResetPaths(_action);
            RaiseChanged();
        }

        public void Reset(InputActionReference _reference) {
            Reset(ResolveReference(_reference));
        }

        public void ResetMap(InputActionMap _map) {
            if (_map == null) throw new ArgumentNullException(nameof(_map));
            CancelActive();
            ResetPaths(_map);
            RaiseChanged();
        }

        /// <summary> Removes the path overrides of every action in the active asset </summary>
        public void ResetAll() {
            InputActionAsset _actions = getActions();
            CancelActive();
            if (_actions == null) return;
            ReadOnlyArray<InputActionMap> _maps = _actions.actionMaps;
            for (int i = 0; i < _maps.Count; i++) {
                ResetPaths(_maps[i]);
            }
            RaiseChanged();
        }
        #endregion

        #region Queries
        /// <inheritdoc cref="BindingSlots.GetEntries"/>
        public void GetEntries(InputActionMap _map, SlotDevice _device, List<RebindEntry> _into) {
            BindingSlots.GetEntries(_map, _device, _into);
        }

        /// <inheritdoc cref="BindingSlots.DisplayName"/>
        public string DisplayName(InputAction _action, BindingSlot _slot, string _part = null) {
            return BindingSlots.DisplayName(_action, _slot, _part);
        }

        /// <inheritdoc cref="BindingSlots.DisplayName"/>
        public string DisplayName(InputActionReference _reference, BindingSlot _slot, string _part = null) {
            InputAction _action = GameInput.Resolve(_reference);
            return _action != null ? BindingSlots.DisplayName(_action, _slot, _part) : "";
        }
        #endregion

        // ==================== INTERNAL ====================
        #region Internal
        /// <summary> Raises <see cref="Changed"/>, for code that modifies overrides outside this class, such as loading saved bindings </summary>
        internal void NotifyChanged() {
            RaiseChanged();
        }

        /// <summary> Cancels the rebinding in progress, if any, which releases its Unity operation and restores its action </summary>
        internal void CancelActive() {
            if (active != null) active.Cancel();
            active = null;
        }

        internal void Dispose() {
            CancelActive();
        }
        #endregion

        // ==================== PRIVATE ====================
        #region Private Methods
        private void HandleFinished(RebindOperation _operation, bool _changed) {
            if (active == _operation) active = null;
            if (_changed) RaiseChanged();
        }

        private void RaiseChanged() {
            Changed?.Invoke();
        }

        private static int FindIndex(InputAction _action, BindingSlot _slot, string _part) {
            if (_action == null) throw new ArgumentNullException(nameof(_action));
            int _index = BindingSlots.Find(_action, _slot, _part);
            if (_index < 0) throw MissingSlot(_action, _slot, _part);
            if (_action.bindings[_index].isComposite) {
                throw new ArgumentException($"Slot {_slot} of action '{_action.name}' is a composite, so a part is needed to rebind it.", nameof(_part));
            }
            return _index;
        }

        private static ArgumentException MissingSlot(InputAction _action, BindingSlot _slot, string _part) {
            string _what = string.IsNullOrEmpty(_part) ? $"slot {_slot}" : $"part '{_part}' in slot {_slot}";
            return new ArgumentException($"Action '{_action.name}' has no {_what}.", nameof(_slot));
        }

        private static InputAction ResolveReference(InputActionReference _reference) {
            if (_reference == null) throw new ArgumentNullException(nameof(_reference));
            InputAction _action = GameInput.Resolve(_reference);
            if (_action == null) throw new ArgumentException($"Input action reference '{_reference.name}' does not point to an action.", nameof(_reference));
            return _action;
        }

        private static void ResetPaths(InputActionMap _map) {
            ReadOnlyArray<InputAction> _actions = _map.actions;
            for (int i = 0; i < _actions.Count; i++) {
                ResetPaths(_actions[i]);
            }
        }

        private static void ResetPaths(InputAction _action) {
            ReadOnlyArray<InputBinding> _bindings = _action.bindings;
            for (int i = 0; i < _bindings.Count; i++) {
                if (_bindings[i].overridePath != null) BindingOverrides.SetPath(_action, i, null);
            }
        }
        #endregion
    }
}
