using System;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.DualShock;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace HarryTools.InputTool.Tests {
    public class RebindTests : InputTestFixture {
        // ==================== VARIABLES ===================
        #region Private Variables
        private const double SettleSeconds = 0.2;

        private Keyboard keyboard;
        private Mouse mouse;
        private Gamepad gamepad;
        private InputActionAsset asset;
        private GameInputSettings settings;
        private InputAction jump;
        private InputAction fire;
        private InputAction move;
        private InputAction submit;
        private InputAction dual;
        private InputAction emptySlot;
        private InputAction emptyMove;
        private InputAction caseMove;
        private int changed;
        #endregion

        // ==================== SETUP ====================
        #region Setup
        public override void Setup() {
            base.Setup();
            keyboard = InputSystem.AddDevice<Keyboard>();
            mouse = InputSystem.AddDevice<Mouse>();
            gamepad = InputSystem.AddDevice<Gamepad>();

            asset = ScriptableObject.CreateInstance<InputActionAsset>();
            asset.name = "RebindActions";
            InputActionMap _gameplay = asset.AddActionMap("Gameplay");
            jump = _gameplay.AddAction("Jump", InputActionType.Button);
            jump.AddBinding("<Keyboard>/space");
            jump.AddBinding("<Keyboard>/w");
            jump.AddBinding("<Gamepad>/buttonSouth");
            fire = _gameplay.AddAction("Fire", InputActionType.Button);
            fire.AddBinding("<Mouse>/leftButton");
            fire.AddBinding("<Gamepad>/buttonWest");
            move = _gameplay.AddAction("Move", InputActionType.Value, expectedControlLayout: "Vector2");
            move.AddCompositeBinding("2DVector")
                .With("up", "<Keyboard>/w")
                .With("down", "<Keyboard>/s")
                .With("left", "<Keyboard>/a")
                .With("right", "<Keyboard>/d");
            move.AddBinding("<Gamepad>/leftStick");

            dual = _gameplay.AddAction("Dual", InputActionType.Button);
            dual.AddBinding("<Gamepad>/leftShoulder");
            dual.AddBinding("<Gamepad>/rightShoulder");

            // Authored with an empty second slot, which only the control scheme group identifies
            emptySlot = _gameplay.AddAction("EmptySlot", InputActionType.Button);
            emptySlot.AddBinding("<Keyboard>/e");
            emptySlot.AddBinding("", groups: "Keyboard&Mouse");
            emptyMove = _gameplay.AddAction("EmptyMove", InputActionType.Value, expectedControlLayout: "Vector2");
            emptyMove.AddCompositeBinding("2DVector")
                .With("up", "<Keyboard>/t").With("down", "<Keyboard>/g")
                .With("left", "<Keyboard>/f").With("right", "<Keyboard>/h");
            emptyMove.AddCompositeBinding("2DVector")
                .With("up", "", "Keyboard&Mouse").With("down", "", "Keyboard&Mouse")
                .With("left", "", "Keyboard&Mouse").With("right", "", "Keyboard&Mouse");

            // Secondary composite whose part names differ from the primary only in case
            caseMove = _gameplay.AddAction("CaseMove", InputActionType.Value, expectedControlLayout: "Vector2");
            caseMove.AddCompositeBinding("2DVector")
                .With("up", "<Keyboard>/t").With("down", "<Keyboard>/g")
                .With("left", "<Keyboard>/f").With("right", "<Keyboard>/h");
            caseMove.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");

            InputActionMap _ui = asset.AddActionMap("UI");
            submit = _ui.AddAction("Submit", InputActionType.Button);
            submit.AddBinding("<Keyboard>/enter");

            settings = ScriptableObject.CreateInstance<GameInputSettings>();
            settings.Configure(asset, "Gameplay");
            GameInputSettings.Use(settings);
            GameInput.SetSaveStore(new FakeSaveStore());
            GameInput.Initialize();

            changed = 0;
            GameInput.Bindings.Changed += () => changed++;
        }

        public override void TearDown() {
            GameInputSettings.Use(null);
            GameInput.SetSaveStore(null);
            Object.DestroyImmediate(settings);
            Object.DestroyImmediate(asset);
            base.TearDown();
        }

        /// <summary> Lets the rebinding wait time pass so the operation picks its match </summary>
        private void Settle() {
            currentTime += SettleSeconds;
            InputSystem.Update();
        }

        // The DualSense drops delta state events, which Press sends, so it gets a full state event instead
        private static void PressFullState(ButtonControl _button) {
            using (StateEvent.From(_button.device, out InputEventPtr _event)) {
                _event.time = InputState.currentTime;
                _button.WriteValueIntoEvent(1f, _event);
                InputSystem.QueueEvent(_event);
            }
            InputSystem.Update();
        }

        private static string PathOf(InputAction _action, BindingSlot _slot, string _part = null) {
            return _action.bindings[BindingSlots.Find(_action, _slot, _part)].effectivePath;
        }

        private static string OverrideOf(InputAction _action, BindingSlot _slot, string _part = null) {
            return _action.bindings[BindingSlots.Find(_action, _slot, _part)].overridePath;
        }

        private RebindOperation StartConflictOnFire() {
            RebindOperation _op = GameInput.Bindings.Rebind(fire, BindingSlot.KeyboardPrimary);
            Press(keyboard.spaceKey);
            Settle();
            return _op;
        }
        #endregion

        // ==================== TESTS ====================
        #region Listening
        [Test]
        public void Rebind_Key_Applies() {
            int _completed = 0;
            RebindOperation _op = GameInput.Bindings.Rebind(jump, BindingSlot.KeyboardPrimary);
            _op.Completed += _ => _completed++;
            Assert.AreEqual(RebindStatus.Listening, _op.Status);
            Assert.AreSame(_op, GameInput.Bindings.Active);

            Press(keyboard.jKey);
            Settle();

            Assert.AreEqual(RebindStatus.Completed, _op.Status);
            Assert.AreEqual("<Keyboard>/j", OverrideOf(jump, BindingSlot.KeyboardPrimary));
            Assert.AreEqual("<Keyboard>/j", _op.CandidatePath);
            Assert.AreEqual(1, _completed);
            Assert.AreEqual(1, changed);
            Assert.IsNull(GameInput.Bindings.Active);
        }

        [Test]
        public void Rebind_EmptySlot_Assigns() {
            RebindOperation _op = GameInput.Bindings.Rebind(emptySlot, BindingSlot.KeyboardSecondary);
            Press(keyboard.jKey);
            Settle();

            Assert.AreEqual(RebindStatus.Completed, _op.Status);
            Assert.AreEqual("<Keyboard>/j", PathOf(emptySlot, BindingSlot.KeyboardSecondary));
        }

        [Test]
        public void Reset_EmptyCompositePart_BackToEmptySlot() {
            InputAction _action = emptyMove;
            GameInput.Bindings.Rebind(_action, BindingSlot.KeyboardSecondary, "up");
            Press(keyboard.iKey);
            Settle();
            Assert.AreEqual("<Keyboard>/i", PathOf(_action, BindingSlot.KeyboardSecondary, "up"));

            GameInput.Bindings.Reset(_action);

            Assert.AreEqual("", PathOf(_action, BindingSlot.KeyboardSecondary, "up"));
            Assert.IsTrue(BindingSlots.HasSlot(_action, BindingSlot.KeyboardSecondary));
        }

        [Test]
        public void Rebind_SecondaryPartWithOtherCase_Applies() {
            GameInput.Bindings.Rebind(caseMove, BindingSlot.KeyboardSecondary, "up");
            Press(keyboard.iKey);
            Settle();

            int _index = BindingSlots.Find(caseMove, BindingSlot.KeyboardSecondary, "up");
            Assert.AreEqual("Up", caseMove.bindings[_index].name);
            Assert.AreEqual("<Keyboard>/i", caseMove.bindings[_index].overridePath);
        }

        [Test]
        public void Rebind_ByReference_ResolvesAction() {
            InputActionReference _reference = InputActionReference.Create(jump);
            RebindOperation _op = GameInput.Bindings.Rebind(_reference, BindingSlot.KeyboardPrimary);
            Assert.AreSame(jump, _op.Action);
            _op.Cancel();
            Object.DestroyImmediate(_reference);
        }

        [Test]
        public void Rebind_Escape_Cancels() {
            int _canceled = 0;
            RebindOperation _op = GameInput.Bindings.Rebind(jump, BindingSlot.KeyboardPrimary);
            _op.Canceled += _ => _canceled++;

            Press(keyboard.escapeKey);
            Settle();

            Assert.AreEqual(RebindStatus.Canceled, _op.Status);
            Assert.AreEqual(1, _canceled);
            Assert.IsNull(OverrideOf(jump, BindingSlot.KeyboardPrimary));
            Assert.AreEqual("<Keyboard>/space", PathOf(jump, BindingSlot.KeyboardPrimary));
            Assert.AreEqual(0, changed);
            Assert.IsNull(GameInput.Bindings.Active);
        }

        [Test]
        public void Rebind_MouseMove_Ignored() {
            RebindOperation _op = GameInput.Bindings.Rebind(jump, BindingSlot.KeyboardPrimary);

            Move(mouse.delta, new Vector2(40f, 30f));
            Settle();
            Move(mouse.position, new Vector2(200f, 150f));
            Settle();

            Assert.AreEqual(RebindStatus.Listening, _op.Status);
            _op.Cancel();
            Assert.AreEqual(RebindStatus.Canceled, _op.Status);
        }

        [Test]
        public void Rebind_GamepadSlot_IgnoresKeyboard() {
            RebindOperation _op = GameInput.Bindings.Rebind(jump, BindingSlot.GamepadPrimary);

            Press(keyboard.kKey);
            Settle();
            Assert.AreEqual(RebindStatus.Listening, _op.Status);

            Press(gamepad.buttonNorth);
            Settle();
            Assert.AreEqual(RebindStatus.Completed, _op.Status);
            Assert.AreEqual("<Gamepad>/buttonNorth", PathOf(jump, BindingSlot.GamepadPrimary));
            Assert.AreEqual("<Keyboard>/space", PathOf(jump, BindingSlot.KeyboardPrimary));
        }

        [Test]
        public void Rebind_GamepadSecondary_StoresGenericPath() {
            DualSenseGamepadHID _pad = InputSystem.AddDevice<DualSenseGamepadHID>();
            RebindOperation _op = GameInput.Bindings.Rebind(dual, BindingSlot.GamepadSecondary);

            PressFullState(_pad.buttonEast);
            Settle();

            Assert.AreEqual(RebindStatus.Completed, _op.Status);
            Assert.AreEqual("<Gamepad>/buttonEast", PathOf(dual, BindingSlot.GamepadSecondary));
            Assert.AreEqual("<Gamepad>/leftShoulder", PathOf(dual, BindingSlot.GamepadPrimary));
        }

        [Test]
        public void Rebind_GamepadSecondary_RejectsKeyboard() {
            RebindOperation _op = GameInput.Bindings.Rebind(dual, BindingSlot.GamepadSecondary);

            Press(keyboard.kKey);
            Settle();

            Assert.AreEqual(RebindStatus.Listening, _op.Status);
            _op.Cancel();
        }

        [Test]
        public void Conflict_BetweenGamepadSlots_Swap() {
            RebindOperation _op = GameInput.Bindings.Rebind(dual, BindingSlot.GamepadSecondary);

            Press(gamepad.leftShoulder);
            Settle();

            Assert.AreEqual(RebindStatus.Conflict, _op.Status);
            Assert.AreEqual(1, _op.Conflicts.Count);
            Assert.AreEqual(BindingSlot.GamepadPrimary, _op.Conflicts[0].Slot);
            _op.Resolve(ConflictChoice.Swap);
            Assert.AreEqual("<Gamepad>/rightShoulder", PathOf(dual, BindingSlot.GamepadPrimary));
            Assert.AreEqual("<Gamepad>/leftShoulder", PathOf(dual, BindingSlot.GamepadSecondary));
        }

        [Test]
        public void Rebind_DualSense_SavedGeneric() {
            DualSenseGamepadHID _pad = InputSystem.AddDevice<DualSenseGamepadHID>();
            RebindOperation _op = GameInput.Bindings.Rebind(jump, BindingSlot.GamepadPrimary);

            PressFullState(_pad.buttonEast);
            Settle();

            Assert.AreEqual(RebindStatus.Completed, _op.Status);
            Assert.AreEqual("<Gamepad>/buttonEast", PathOf(jump, BindingSlot.GamepadPrimary));
        }

        [Test]
        public void Rebind_GamepadSlot_NonGenericControl_KeepsListening() {
            DualSenseGamepadHID _pad = InputSystem.AddDevice<DualSenseGamepadHID>();
            RebindOperation _op = GameInput.Bindings.Rebind(jump, BindingSlot.GamepadPrimary);

            PressFullState(_pad.touchpadButton);
            Settle();
            Assert.AreEqual(RebindStatus.Listening, _op.Status);
            Assert.AreEqual(0, changed);

            PressFullState(_pad.buttonEast);
            Settle();
            Assert.AreEqual(RebindStatus.Completed, _op.Status);
            Assert.AreEqual("<Gamepad>/buttonEast", PathOf(jump, BindingSlot.GamepadPrimary));
        }

        [Test]
        public void Rebind_CompositePart() {
            RebindOperation _op = GameInput.Bindings.Rebind(move, BindingSlot.KeyboardPrimary, "up");

            Press(keyboard.iKey);
            Settle();

            Assert.AreEqual(RebindStatus.Completed, _op.Status);
            Assert.AreEqual("<Keyboard>/i", PathOf(move, BindingSlot.KeyboardPrimary, "up"));
            Assert.AreEqual("<Keyboard>/s", PathOf(move, BindingSlot.KeyboardPrimary, "down"));
            Assert.AreEqual("<Keyboard>/a", PathOf(move, BindingSlot.KeyboardPrimary, "left"));
        }
        #endregion

        #region Conflicts
        [Test]
        public void Rebind_Conflict_Detected() {
            int _detected = 0;
            RebindOperation _op = GameInput.Bindings.Rebind(fire, BindingSlot.KeyboardPrimary);
            _op.ConflictDetected += _ => _detected++;

            Press(keyboard.spaceKey);
            Settle();

            Assert.AreEqual(RebindStatus.Conflict, _op.Status);
            Assert.AreEqual(1, _detected);
            Assert.AreEqual("<Keyboard>/space", _op.CandidatePath);
            Assert.AreEqual(1, _op.Conflicts.Count);
            Assert.AreSame(jump, _op.Conflicts[0].Action);
            Assert.AreEqual(BindingSlot.KeyboardPrimary, _op.Conflicts[0].Slot);
            Assert.IsNull(_op.Conflicts[0].Part);
            Assert.AreEqual(BindingSlots.Find(jump, BindingSlot.KeyboardPrimary), _op.Conflicts[0].BindingIndex);
            Assert.AreEqual("<Mouse>/leftButton", PathOf(fire, BindingSlot.KeyboardPrimary));
            Assert.AreSame(_op, GameInput.Bindings.Active);
            Assert.AreEqual(0, changed);
            _op.Cancel();
        }

        [Test]
        public void Conflict_LayoutSpecificGamepadPath_Detected() {
            submit.AddBinding("<XInputController>/buttonNorth");
            InputActionMap _gameplay = asset.FindActionMap("Gameplay");
            _gameplay.Disable();
            InputAction _other = _gameplay.AddAction("Other", InputActionType.Button);
            _other.AddBinding("<XInputController>/buttonNorth");
            _gameplay.Enable();
            RebindOperation _op = GameInput.Bindings.Rebind(jump, BindingSlot.GamepadPrimary);

            Press(gamepad.buttonNorth);
            Settle();

            Assert.AreEqual(RebindStatus.Conflict, _op.Status);
            Assert.AreEqual(1, _op.Conflicts.Count);
            Assert.AreSame(_other, _op.Conflicts[0].Action);
            Assert.AreEqual(BindingSlot.GamepadPrimary, _op.Conflicts[0].Slot);
            _op.Resolve(ConflictChoice.Swap);
            Assert.AreEqual("<Gamepad>/buttonSouth", PathOf(_other, BindingSlot.GamepadPrimary));
            Assert.AreEqual("<Gamepad>/buttonNorth", PathOf(jump, BindingSlot.GamepadPrimary));
        }

        [Test]
        public void Conflict_Swap() {
            RebindOperation _op = StartConflictOnFire();
            _op.Resolve(ConflictChoice.Swap);

            Assert.AreEqual(RebindStatus.Completed, _op.Status);
            Assert.AreEqual("<Keyboard>/space", PathOf(fire, BindingSlot.KeyboardPrimary));
            Assert.AreEqual("<Mouse>/leftButton", PathOf(jump, BindingSlot.KeyboardPrimary));
            Assert.AreEqual(1, changed);
            Assert.IsNull(GameInput.Bindings.Active);
        }

        [Test]
        public void Conflict_KeepBoth() {
            RebindOperation _op = StartConflictOnFire();
            _op.Resolve(ConflictChoice.KeepBoth);

            Assert.AreEqual(RebindStatus.Completed, _op.Status);
            Assert.AreEqual("<Keyboard>/space", PathOf(fire, BindingSlot.KeyboardPrimary));
            Assert.AreEqual("<Keyboard>/space", PathOf(jump, BindingSlot.KeyboardPrimary));
            Assert.AreEqual(1, changed);
        }

        [Test]
        public void Conflict_Cancel_NoChanges() {
            int _canceled = 0;
            RebindOperation _op = StartConflictOnFire();
            _op.Canceled += _ => _canceled++;
            _op.Resolve(ConflictChoice.Cancel);

            Assert.AreEqual(RebindStatus.Canceled, _op.Status);
            Assert.AreEqual(1, _canceled);
            Assert.IsNull(OverrideOf(fire, BindingSlot.KeyboardPrimary));
            Assert.IsNull(OverrideOf(jump, BindingSlot.KeyboardPrimary));
            Assert.AreEqual(0, changed);
            Assert.IsNull(GameInput.Bindings.Active);
        }

        [Test]
        public void Conflict_OnlySameMap() {
            RebindOperation _op = GameInput.Bindings.Rebind(submit, BindingSlot.KeyboardPrimary);

            Press(keyboard.spaceKey);
            Settle();

            Assert.AreEqual(RebindStatus.Completed, _op.Status);
            Assert.AreEqual(0, _op.Conflicts.Count);
            Assert.AreEqual("<Keyboard>/space", PathOf(submit, BindingSlot.KeyboardPrimary));
            Assert.AreEqual("<Keyboard>/space", PathOf(jump, BindingSlot.KeyboardPrimary));
        }

        [Test]
        public void Conflict_SwapWithCompositePart() {
            RebindOperation _op = GameInput.Bindings.Rebind(jump, BindingSlot.KeyboardPrimary);
            Press(keyboard.aKey);
            Settle();

            Assert.AreEqual(RebindStatus.Conflict, _op.Status);
            Assert.AreEqual(1, _op.Conflicts.Count);
            Assert.AreSame(move, _op.Conflicts[0].Action);
            Assert.AreEqual(BindingSlot.KeyboardPrimary, _op.Conflicts[0].Slot);
            Assert.AreEqual("left", _op.Conflicts[0].Part);

            _op.Resolve(ConflictChoice.Swap);
            Assert.AreEqual("<Keyboard>/space", PathOf(move, BindingSlot.KeyboardPrimary, "left"));
            Assert.AreEqual("<Keyboard>/a", PathOf(jump, BindingSlot.KeyboardPrimary));
        }

        [Test]
        public void Conflict_CaseInsensitive() {
            BindingOverrides.SetPath(fire, BindingSlots.Find(fire, BindingSlot.GamepadPrimary), "<GAMEPAD>/ButtonNorth");
            RebindOperation _op = GameInput.Bindings.Rebind(jump, BindingSlot.GamepadPrimary);

            Press(gamepad.buttonNorth);
            Settle();

            Assert.AreEqual(RebindStatus.Conflict, _op.Status);
            Assert.AreSame(fire, _op.Conflicts[0].Action);
            Assert.AreEqual(BindingSlot.GamepadPrimary, _op.Conflicts[0].Slot);
            _op.Cancel();
        }

        [Test]
        public void Resolve_OutsideConflict_Throws() {
            RebindOperation _op = GameInput.Bindings.Rebind(jump, BindingSlot.KeyboardPrimary);
            Assert.Throws<InvalidOperationException>(() => _op.Resolve(ConflictChoice.Swap));
            _op.Cancel();
        }
        #endregion

        #region Action State
        [Test]
        public void Rebind_ActionInDisabledMap_StaysDisabled() {
            GameInput.Maps.SwitchTo("UI");
            Assert.IsFalse(fire.enabled);

            RebindOperation _completed = GameInput.Bindings.Rebind(fire, BindingSlot.KeyboardPrimary);
            Press(keyboard.jKey);
            Settle();
            Assert.AreEqual(RebindStatus.Completed, _completed.Status);
            Assert.IsFalse(fire.enabled);

            GameInput.Bindings.Rebind(fire, BindingSlot.KeyboardPrimary).Cancel();
            Assert.IsFalse(fire.enabled);

            RebindOperation _conflict = GameInput.Bindings.Rebind(fire, BindingSlot.KeyboardPrimary);
            Press(keyboard.spaceKey);
            Settle();
            Assert.AreEqual(RebindStatus.Conflict, _conflict.Status);
            _conflict.Resolve(ConflictChoice.Swap);
            Assert.IsFalse(fire.enabled);
            Assert.IsFalse(jump.enabled);
        }

        [Test]
        public void Rebind_EnabledAction_ReenabledAfter() {
            Assert.IsTrue(jump.enabled);
            RebindOperation _op = GameInput.Bindings.Rebind(jump, BindingSlot.KeyboardPrimary);
            Assert.IsFalse(jump.enabled);
            Assert.IsTrue(fire.enabled);
            Press(keyboard.jKey);
            Settle();
            Assert.IsTrue(jump.enabled);

            GameInput.Bindings.Rebind(jump, BindingSlot.KeyboardPrimary).Cancel();
            Assert.IsTrue(jump.enabled);

            RebindOperation _conflict = GameInput.Bindings.Rebind(fire, BindingSlot.KeyboardPrimary);
            Press(keyboard.jKey);
            Settle();
            Assert.AreEqual(RebindStatus.Conflict, _conflict.Status);
            Assert.IsFalse(fire.enabled);
            _conflict.Resolve(ConflictChoice.KeepBoth);
            Assert.IsTrue(fire.enabled);
        }

        [Test]
        public void Rebind_WhileAnotherRunning_CancelsPrevious() {
            int _canceled = 0;
            RebindOperation _first = GameInput.Bindings.Rebind(jump, BindingSlot.KeyboardPrimary);
            _first.Canceled += _ => _canceled++;

            RebindOperation _second = GameInput.Bindings.Rebind(fire, BindingSlot.KeyboardPrimary);
            Assert.AreEqual(RebindStatus.Canceled, _first.Status);
            Assert.AreEqual(1, _canceled);
            Assert.AreSame(_second, GameInput.Bindings.Active);
            Assert.IsTrue(jump.enabled);

            Press(keyboard.jKey);
            Settle();
            Assert.AreEqual(RebindStatus.Completed, _second.Status);
            Assert.AreEqual("<Keyboard>/j", PathOf(fire, BindingSlot.KeyboardPrimary));
            Assert.AreEqual("<Keyboard>/space", PathOf(jump, BindingSlot.KeyboardPrimary));

            RebindOperation _inConflict = GameInput.Bindings.Rebind(jump, BindingSlot.KeyboardPrimary);
            Press(keyboard.dKey);
            Settle();
            Assert.AreEqual(RebindStatus.Conflict, _inConflict.Status);
            RebindOperation _third = GameInput.Bindings.Rebind(jump, BindingSlot.KeyboardSecondary);
            Assert.AreEqual(RebindStatus.Canceled, _inConflict.Status);
            Assert.AreEqual("<Keyboard>/space", PathOf(jump, BindingSlot.KeyboardPrimary));
            Assert.AreEqual("<Keyboard>/d", PathOf(move, BindingSlot.KeyboardPrimary, "right"));
            _third.Cancel();
            LogAssert.NoUnexpectedReceived();
        }
        #endregion

        #region Cancellation
        [Test]
        public void Rebind_GamepadSlot_CancelPathCancels() {
            RebindOperation _op = GameInput.Bindings.Rebind(jump, BindingSlot.GamepadPrimary);
            Press(keyboard.escapeKey);
            Assert.AreEqual(RebindStatus.Canceled, _op.Status);
            Assert.AreEqual("<Gamepad>/buttonSouth", PathOf(jump, BindingSlot.GamepadPrimary));
        }

        [Test]
        public void ResetState_CancelsActiveRebind() {
            RebindOperation _op = GameInput.Bindings.Rebind(jump, BindingSlot.KeyboardPrimary);
            GameInput.ResetState();

            // The reset also disables the whole asset, so only the status and the hooks are checked
            Assert.AreEqual(RebindStatus.Canceled, _op.Status);
            Press(keyboard.jKey);
            Settle();
            Assert.AreEqual("<Keyboard>/space", PathOf(jump, BindingSlot.KeyboardPrimary));
        }

        [Test]
        public void Quitting_CancelsActiveRebind() {
            RebindOperation _op = GameInput.Bindings.Rebind(jump, BindingSlot.KeyboardPrimary);
            Assert.IsFalse(jump.enabled);
            GameInput.HandleQuitting();

            Assert.AreEqual(RebindStatus.Canceled, _op.Status);
            Assert.IsFalse(GameInput.IsReady, "Quitting shuts the package down, so nothing stays subscribed after Play mode");
            Assert.IsFalse(jump.enabled, "The shutdown disables the asset");
            Assert.IsNull(GameInput.Bindings.Active);
            Press(keyboard.jKey);
            Settle();
            Assert.AreEqual("<Keyboard>/space", PathOf(jump, BindingSlot.KeyboardPrimary));
        }

        [Test]
        public void Quitting_LaterAccessDoesNotStartAgain() {
            DeviceTracker _device = GameInput.Device;
            GameInput.HandleQuitting();

            Assert.AreSame(_device, GameInput.Device, "Teardown code reaches the disposed area instead of a new one");
            Assert.IsFalse(GameInput.IsReady);
            Assert.IsFalse(GameInput.CanResolve);
        }

        [Test]
        public void Quitting_ClearsPathOverrides() {
            jump.ApplyBindingOverride(0, "<Keyboard>/k");
            GameInput.HandleQuitting();

            Assert.IsNull(jump.bindings[0].overridePath);
        }
        #endregion

        #region Clear And Reset
        [Test]
        public void ClearAndReset_CancelActiveRebind() {
            RebindOperation _clear = StartConflictOnFire();
            GameInput.Bindings.Clear(jump, BindingSlot.KeyboardSecondary);
            Assert.AreEqual(RebindStatus.Canceled, _clear.Status);
            Assert.IsNull(GameInput.Bindings.Active);
            Assert.AreEqual("<Mouse>/leftButton", PathOf(fire, BindingSlot.KeyboardPrimary));

            RebindOperation _reset = GameInput.Bindings.Rebind(jump, BindingSlot.KeyboardPrimary);
            GameInput.Bindings.Reset(fire);
            Assert.AreEqual(RebindStatus.Canceled, _reset.Status);
            Assert.IsTrue(jump.enabled);

            RebindOperation _map = GameInput.Bindings.Rebind(jump, BindingSlot.KeyboardPrimary);
            GameInput.Bindings.ResetMap(asset.FindActionMap("UI"));
            Assert.AreEqual(RebindStatus.Canceled, _map.Status);

            RebindOperation _all = GameInput.Bindings.Rebind(jump, BindingSlot.KeyboardPrimary);
            GameInput.Bindings.ResetAll();
            Assert.AreEqual(RebindStatus.Canceled, _all.Status);
            Assert.IsNull(GameInput.Bindings.Active);
        }

        [Test]
        public void Clear_Secondary_Empty() {
            GameInput.Bindings.Clear(jump, BindingSlot.KeyboardSecondary);

            Assert.AreEqual("", GameInput.Bindings.DisplayName(jump, BindingSlot.KeyboardSecondary));
            Assert.AreEqual("", PathOf(jump, BindingSlot.KeyboardSecondary));
            Assert.AreEqual("<Keyboard>/space", PathOf(jump, BindingSlot.KeyboardPrimary));
            Assert.AreEqual(1, changed);
        }

        [Test]
        public void Reset_Action_Map_All() {
            int _jump = BindingSlots.Find(jump, BindingSlot.KeyboardPrimary);
            BindingOverrides.SetProcessors(jump, _jump, "scale(factor=2)");
            BindingOverrides.SetPath(jump, _jump, "<Keyboard>/j");
            BindingOverrides.SetPath(fire, BindingSlots.Find(fire, BindingSlot.KeyboardPrimary), "<Keyboard>/f");
            BindingOverrides.SetPath(move, BindingSlots.Find(move, BindingSlot.KeyboardPrimary, "up"), "<Keyboard>/i");
            BindingOverrides.SetPath(submit, BindingSlots.Find(submit, BindingSlot.KeyboardPrimary), "<Keyboard>/k");

            GameInput.Bindings.Reset(jump);
            Assert.AreEqual("<Keyboard>/space", PathOf(jump, BindingSlot.KeyboardPrimary));
            Assert.AreEqual("scale(factor=2)", jump.bindings[_jump].overrideProcessors);
            Assert.AreEqual("<Keyboard>/f", PathOf(fire, BindingSlot.KeyboardPrimary));
            Assert.AreEqual(1, changed);

            GameInput.Bindings.ResetMap(asset.FindActionMap("Gameplay"));
            Assert.AreEqual("<Mouse>/leftButton", PathOf(fire, BindingSlot.KeyboardPrimary));
            Assert.AreEqual("<Keyboard>/w", PathOf(move, BindingSlot.KeyboardPrimary, "up"));
            Assert.AreEqual("<Keyboard>/k", PathOf(submit, BindingSlot.KeyboardPrimary));
            Assert.AreEqual(2, changed);

            GameInput.Bindings.ResetAll();
            Assert.AreEqual("<Keyboard>/enter", PathOf(submit, BindingSlot.KeyboardPrimary));
            Assert.AreEqual(3, changed);
        }

        [Test]
        public void Rebind_MissingSlot_Throws() {
            Assert.Throws<ArgumentException>(() => GameInput.Bindings.Rebind(fire, BindingSlot.KeyboardSecondary));
            Assert.Throws<ArgumentException>(() => GameInput.Bindings.Rebind(move, BindingSlot.KeyboardPrimary, "missing"));
            Assert.Throws<ArgumentException>(() => GameInput.Bindings.Rebind(move, BindingSlot.KeyboardPrimary));
            Assert.Throws<ArgumentException>(() => GameInput.Bindings.Clear(fire, BindingSlot.KeyboardSecondary));
            Assert.IsNull(GameInput.Bindings.Active);
            Assert.IsTrue(fire.enabled);
        }
        #endregion
    }
}
