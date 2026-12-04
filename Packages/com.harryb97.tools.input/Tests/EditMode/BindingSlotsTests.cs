using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;
using UnityEngine.TestTools;
using System.Text.RegularExpressions;

namespace HarryTools.InputTool.Tests {
    public class BindingSlotsTests : InputTestFixture {
        // ==================== VARIABLES ====================
        #region Variables
        private InputActionAsset asset;
        private InputActionMap map;
        private InputAction jump;
        private InputAction move;
        private InputAction single;
        #endregion

        // ==================== SETUP ====================
        #region Setup
        public override void Setup() {
            base.Setup();
            asset = ScriptableObject.CreateInstance<InputActionAsset>();
            map = asset.AddActionMap("Gameplay");

            jump = map.AddAction("Jump");
            jump.AddBinding("<Keyboard>/space");
            jump.AddBinding("<Keyboard>/w");
            jump.AddBinding("<Gamepad>/buttonSouth");

            move = map.AddAction("Move");
            move.AddCompositeBinding("2DVector")
                .With("up", "<Keyboard>/w").With("down", "<Keyboard>/s")
                .With("left", "<Keyboard>/a").With("right", "<Keyboard>/d");
            move.AddCompositeBinding("2DVector")
                .With("up", "<Keyboard>/upArrow").With("down", "<Keyboard>/downArrow")
                .With("left", "<Keyboard>/leftArrow").With("right", "<Keyboard>/rightArrow");
            move.AddBinding("<Gamepad>/leftStick");

            single = map.AddAction("Single");
            single.AddBinding("<Keyboard>/e");
        }

        public override void TearDown() {
            Object.DestroyImmediate(asset);
            BindingSlots.ResetGroups();
            base.TearDown();
        }
        #endregion

        // ==================== TESTS ====================
        #region Tests
        [Test]
        public void Classify_EmptyBindingWithGroup_IsSlot() {
            InputAction _a = map.AddAction("A");
            _a.AddBinding("<Gamepad>/buttonSouth");
            _a.AddBinding("", groups: "Gamepad");
            Assert.AreEqual(1, BindingSlots.Find(_a, BindingSlot.GamepadSecondary));
            Assert.AreEqual("", BindingSlots.DisplayName(_a, BindingSlot.GamepadSecondary));
        }

        [Test]
        public void Classify_EmptyBindingWithoutGroup_Ignored() {
            InputAction _a = map.AddAction("A");
            _a.AddBinding("<Gamepad>/buttonSouth");
            _a.AddBinding("");
            Assert.IsFalse(BindingSlots.HasSlot(_a, BindingSlot.GamepadSecondary));
        }

        [Test]
        public void Classify_GroupBeatsPath() {
            InputAction _a = map.AddAction("A");
            _a.AddBinding("<Gamepad>/buttonSouth", groups: "Keyboard&Mouse");
            Assert.IsTrue(BindingSlots.HasSlot(_a, BindingSlot.KeyboardPrimary));
            Assert.IsFalse(BindingSlots.HasSlot(_a, BindingSlot.GamepadPrimary));
        }

        [Test]
        public void Classify_BothGroups_FallsBackToPath() {
            InputAction _a = map.AddAction("A");
            _a.AddBinding("<Gamepad>/buttonSouth", groups: "Keyboard&Mouse;Gamepad");
            Assert.IsTrue(BindingSlots.HasSlot(_a, BindingSlot.GamepadPrimary));
            Assert.IsFalse(BindingSlots.HasSlot(_a, BindingSlot.KeyboardPrimary));
        }

        [Test]
        public void Classify_GroupNamesIgnoreCase() {
            InputAction _a = map.AddAction("A");
            _a.AddBinding("", groups: "gamepad");
            Assert.IsTrue(BindingSlots.HasSlot(_a, BindingSlot.GamepadPrimary));
        }

        [Test]
        public void Classify_CustomGroupNames() {
            BindingSlots.SetGroups("KBM", "Pad");
            InputAction _a = map.AddAction("A");
            _a.AddBinding("<Gamepad>/buttonSouth");
            _a.AddBinding("", groups: "Pad");
            InputAction _b = map.AddAction("B");
            _b.AddBinding("<Gamepad>/buttonSouth");
            _b.AddBinding("", groups: "Gamepad");
            Assert.AreEqual(1, BindingSlots.Find(_a, BindingSlot.GamepadSecondary));
            Assert.IsFalse(BindingSlots.HasSlot(_b, BindingSlot.GamepadSecondary));
        }

        [Test]
        public void Classify_GroupNamesAreTrimmed() {
            BindingSlots.SetGroups(" KBM ", " Pad ");
            InputAction _a = map.AddAction("A");
            _a.AddBinding("<Gamepad>/buttonSouth");
            _a.AddBinding("", groups: "Pad");
            Assert.AreEqual(1, BindingSlots.Find(_a, BindingSlot.GamepadSecondary));
        }

        [Test]
        public void Classify_MixedComposite_GroupedPartBeatsPathMajority() {
            InputAction _a = map.AddAction("A");
            _a.AddCompositeBinding("2DVector")
                .With("up", "<Gamepad>/dpad/up", "Keyboard&Mouse").With("down", "<Gamepad>/dpad/down")
                .With("left", "<Gamepad>/dpad/left").With("right", "<Gamepad>/dpad/right");
            Assert.IsTrue(BindingSlots.HasSlot(_a, BindingSlot.KeyboardPrimary));
            Assert.IsFalse(BindingSlots.HasSlot(_a, BindingSlot.GamepadPrimary));
        }

        [Test]
        public void Classify_EmptyGroupName_PathOnly() {
            BindingSlots.SetGroups("", "Gamepad");
            InputAction _a = map.AddAction("A");
            _a.AddBinding("", groups: "Keyboard&Mouse");
            Assert.IsFalse(BindingSlots.HasSlot(_a, BindingSlot.KeyboardPrimary));
        }

        [Test]
        public void Classify_CompositeWithGroupedEmptyParts_IsSlot() {
            InputAction _a = map.AddAction("A");
            _a.AddCompositeBinding("2DVector")
                .With("up", "<Keyboard>/w").With("down", "<Keyboard>/s")
                .With("left", "<Keyboard>/a").With("right", "<Keyboard>/d");
            _a.AddCompositeBinding("2DVector")
                .With("up", "", "Keyboard&Mouse").With("down", "", "Keyboard&Mouse")
                .With("left", "", "Keyboard&Mouse").With("right", "", "Keyboard&Mouse");
            Assert.GreaterOrEqual(BindingSlots.Find(_a, BindingSlot.KeyboardSecondary, "up"), 0);
        }

        [Test]
        public void Classify_NoGroups_MatchesPathRules() {
            Assert.AreEqual(0, BindingSlots.Find(jump, BindingSlot.KeyboardPrimary));
            Assert.AreEqual(1, BindingSlots.Find(jump, BindingSlot.KeyboardSecondary));
            Assert.AreEqual(2, BindingSlots.Find(jump, BindingSlot.GamepadPrimary));
            Assert.AreEqual(0, BindingSlots.Find(move, BindingSlot.KeyboardPrimary));
            Assert.AreEqual(5, BindingSlots.Find(move, BindingSlot.KeyboardSecondary));
            Assert.AreEqual(10, BindingSlots.Find(move, BindingSlot.GamepadPrimary));
            Assert.AreEqual(0, BindingSlots.Find(single, BindingSlot.KeyboardPrimary));
            Assert.AreEqual(-1, BindingSlots.Find(single, BindingSlot.GamepadPrimary));
            Assert.AreEqual(-1, BindingSlots.Find(jump, BindingSlot.GamepadSecondary));
        }

        [Test]
        public void Find_Primary_Secondary_Gamepad() {
            Assert.AreEqual(0, BindingSlots.Find(jump, BindingSlot.KeyboardPrimary));
            Assert.AreEqual(1, BindingSlots.Find(jump, BindingSlot.KeyboardSecondary));
            Assert.AreEqual(2, BindingSlots.Find(jump, BindingSlot.GamepadPrimary));
        }

        [Test]
        public void Find_NoSecondary_MinusOne() {
            Assert.AreEqual(-1, BindingSlots.Find(single, BindingSlot.KeyboardSecondary));
            Assert.IsFalse(BindingSlots.HasSlot(single, BindingSlot.KeyboardSecondary));
            Assert.IsFalse(BindingSlots.HasSlot(single, BindingSlot.GamepadPrimary));
            Assert.IsTrue(BindingSlots.HasSlot(single, BindingSlot.KeyboardPrimary));
        }

        [Test]
        public void Find_CompositePart() {
            Assert.AreEqual(1, BindingSlots.Find(move, BindingSlot.KeyboardPrimary, "up"));
            Assert.AreEqual(6, BindingSlots.Find(move, BindingSlot.KeyboardSecondary, "up"));
            Assert.AreEqual(9, BindingSlots.Find(move, BindingSlot.KeyboardSecondary, "right"));
            Assert.AreEqual(0, BindingSlots.Find(move, BindingSlot.KeyboardPrimary));
            Assert.AreEqual(-1, BindingSlots.Find(move, BindingSlot.KeyboardPrimary, "missing"));
            Assert.IsTrue(BindingSlots.IsComposite(move, BindingSlot.KeyboardPrimary));
            Assert.IsFalse(BindingSlots.IsComposite(move, BindingSlot.GamepadPrimary));
            Assert.IsFalse(BindingSlots.IsComposite(jump, BindingSlot.KeyboardPrimary));
        }

        [Test]
        public void Find_ClearedBinding_StillSlot() {
            BindingOverrides.SetPath(jump, 1, "");
            Assert.AreEqual(1, BindingSlots.Find(jump, BindingSlot.KeyboardSecondary));
        }

        [Test]
        public void PartsOf_Order() {
            CollectionAssert.AreEqual(new[] { "up", "down", "left", "right" }, BindingSlots.PartsOf(move, BindingSlot.KeyboardPrimary));
            Assert.AreEqual(0, BindingSlots.PartsOf(jump, BindingSlot.KeyboardPrimary).Count);
        }

        [Test]
        public void Find_GamepadSecondary_SecondGamepadBinding() {
            InputAction _a = map.AddAction("Two");
            _a.AddBinding("<Keyboard>/space");
            _a.AddBinding("<Gamepad>/buttonSouth");
            _a.AddBinding("<Gamepad>/buttonNorth");
            Assert.AreEqual(1, BindingSlots.Find(_a, BindingSlot.GamepadPrimary));
            Assert.AreEqual(2, BindingSlots.Find(_a, BindingSlot.GamepadSecondary));
        }

        [Test]
        public void Find_ThirdGamepadBinding_Ignored() {
            InputAction _a = map.AddAction("Three");
            _a.AddBinding("<Gamepad>/buttonSouth");
            _a.AddBinding("<Gamepad>/buttonNorth");
            _a.AddBinding("<Gamepad>/buttonEast");
            Assert.AreEqual(0, BindingSlots.Find(_a, BindingSlot.GamepadPrimary));
            Assert.AreEqual(1, BindingSlots.Find(_a, BindingSlot.GamepadSecondary));
            foreach (BindingSlot _s in System.Enum.GetValues(typeof(BindingSlot))) {
                Assert.AreNotEqual(2, BindingSlots.Find(_a, _s));
            }
        }

        [Test]
        public void Of_DeviceOf_IsSecondary_RoundTrip() {
            foreach (BindingSlot _s in System.Enum.GetValues(typeof(BindingSlot))) {
                Assert.AreEqual(_s, BindingSlots.Of(BindingSlots.DeviceOf(_s), BindingSlots.IsSecondary(_s)));
            }
            Assert.AreEqual(SlotDevice.Gamepad, BindingSlots.DeviceOf(BindingSlot.GamepadSecondary));
        }

        [Test]
        public void GetEntries_Gamepad_HasSecondary() {
            jump.AddBinding("<Gamepad>/buttonNorth");
            List<RebindEntry> _entries = new List<RebindEntry>();
            BindingSlots.GetEntries(map, SlotDevice.Gamepad, _entries);

            Assert.AreEqual(2, _entries.Count);
            Assert.AreSame(jump, _entries[0].Action);
            Assert.IsTrue(_entries[0].HasSecondary);
            Assert.AreEqual(BindingSlot.GamepadPrimary, _entries[0].PrimarySlot);
            Assert.AreEqual(BindingSlot.GamepadSecondary, _entries[0].SecondarySlot);
            Assert.AreEqual(SlotDevice.Gamepad, _entries[0].Device);
            Assert.AreSame(move, _entries[1].Action);
            Assert.IsFalse(_entries[1].HasSecondary);
        }

        [Test]
        public void EnumValues_KeepBeta1Numbers() {
            Assert.AreEqual(0, (int)BindingSlot.KeyboardPrimary);
            Assert.AreEqual(1, (int)BindingSlot.KeyboardSecondary);
            Assert.AreEqual(2, (int)BindingSlot.GamepadPrimary);
            Assert.AreEqual(3, (int)BindingSlot.GamepadSecondary);
        }

        [Test]
        public void Entries_Keyboard() {
            List<RebindEntry> _entries = new List<RebindEntry>();
            BindingSlots.GetEntries(map, SlotDevice.KeyboardMouse, _entries);

            Assert.AreEqual(6, _entries.Count);
            Assert.AreSame(jump, _entries[0].Action);
            Assert.IsNull(_entries[0].Part);
            Assert.IsTrue(_entries[0].HasSecondary);
            string[] _parts = { "up", "down", "left", "right" };
            for (int i = 0; i < 4; i++) {
                Assert.AreSame(move, _entries[1 + i].Action);
                Assert.AreEqual(_parts[i], _entries[1 + i].Part);
                Assert.IsTrue(_entries[1 + i].HasSecondary);
            }
            Assert.AreSame(single, _entries[5].Action);
            Assert.IsFalse(_entries[5].HasSecondary);
        }

        [Test]
        public void Entries_Gamepad() {
            List<RebindEntry> _entries = new List<RebindEntry>();
            BindingSlots.GetEntries(map, SlotDevice.Gamepad, _entries);

            Assert.AreEqual(2, _entries.Count);
            Assert.AreSame(jump, _entries[0].Action);
            Assert.AreSame(move, _entries[1].Action);
            Assert.IsNull(_entries[1].Part);
        }

        [Test]
        public void SetPath_KeepsProcessorsOverride() {
            BindingOverrides.SetProcessors(jump, 0, "invert");
            BindingOverrides.SetPath(jump, 0, "<Keyboard>/f");
            InputBinding _binding = jump.bindings[0];
            Assert.AreEqual("invert", _binding.overrideProcessors);
            Assert.AreEqual("<Keyboard>/f", _binding.overridePath);

            BindingOverrides.SetProcessors(jump, 0, "clamp");
            Assert.AreEqual("<Keyboard>/f", jump.bindings[0].overridePath);
        }

        [Test]
        public void Slot_MixedComposite_MajorityDecides() {
            InputAction _mixed = map.AddAction("Mixed");
            _mixed.AddCompositeBinding("2DVector")
                .With("up", "<Gamepad>/dpad/up").With("down", "<Keyboard>/s")
                .With("left", "<Keyboard>/a").With("right", "<Keyboard>/d");
            Assert.IsTrue(BindingSlots.HasSlot(_mixed, BindingSlot.KeyboardPrimary));
            Assert.IsFalse(BindingSlots.HasSlot(_mixed, BindingSlot.GamepadPrimary));
        }

        [Test]
        public void ToGeneric_DualSenseCross() {
            DualSenseGamepadHID _pad = InputSystem.AddDevice<DualSenseGamepadHID>();
            Assert.IsTrue(GamepadControls.TryToGeneric(_pad.buttonSouth, out string _path));
            Assert.AreEqual("<Gamepad>/buttonSouth", _path);
            Assert.IsTrue(GamepadControls.TryToGeneric(_pad.dpad.up, out _path));
            Assert.AreEqual("<Gamepad>/dpad/up", _path);
        }

        [Test]
        public void ToGeneric_Touchpad_False() {
            DualSenseGamepadHID _pad = InputSystem.AddDevice<DualSenseGamepadHID>();
            Assert.IsFalse(GamepadControls.TryToGeneric(_pad["touchpadButton"], out string _path));
            Assert.IsNull(_path);
        }

        [Test]
        public void DisplayName_Cleared_Empty() {
            BindingOverrides.SetPath(jump, 1, "");
            Assert.AreEqual("", BindingSlots.DisplayName(jump, BindingSlot.KeyboardSecondary));
            Assert.AreNotEqual("", BindingSlots.DisplayName(jump, BindingSlot.KeyboardPrimary));
        }

        [Test]
        public void Shape_SingleThenComposite_NoSecondary() {
            InputAction _a = map.AddAction("ShapeA");
            _a.AddBinding("<Gamepad>/leftStick");
            _a.AddCompositeBinding("2DVector")
                .With("up", "<Gamepad>/dpad/up").With("down", "<Gamepad>/dpad/down")
                .With("left", "<Gamepad>/dpad/left").With("right", "<Gamepad>/dpad/right");
            LogAssert.Expect(LogType.Warning, new Regex("ShapeA.*GamepadSecondary"));
            Assert.IsFalse(BindingSlots.HasSlot(_a, BindingSlot.GamepadSecondary));
            Assert.AreEqual(-1, BindingSlots.Find(_a, BindingSlot.GamepadSecondary, "up"));
            List<RebindEntry> _entries = new List<RebindEntry>();
            BindingSlots.GetEntries(map, SlotDevice.Gamepad, _entries);
            Assert.AreEqual(1, _entries.FindAll(_e => _e.Action == _a).Count);
            Assert.IsFalse(_entries.Find(_e => _e.Action == _a).HasSecondary);
        }

        [Test]
        public void Shape_CompositeThenSingle_NoSecondary() {
            InputAction _a = map.AddAction("ShapeB");
            _a.AddCompositeBinding("2DVector")
                .With("up", "<Gamepad>/dpad/up").With("down", "<Gamepad>/dpad/down")
                .With("left", "<Gamepad>/dpad/left").With("right", "<Gamepad>/dpad/right");
            _a.AddBinding("<Gamepad>/leftStick");
            LogAssert.Expect(LogType.Warning, new Regex("ShapeB.*GamepadSecondary"));
            List<RebindEntry> _entries = new List<RebindEntry>();
            BindingSlots.GetEntries(map, SlotDevice.Gamepad, _entries);
            List<RebindEntry> _mine = _entries.FindAll(_e => _e.Action == _a);
            Assert.AreEqual(4, _mine.Count);
            foreach (RebindEntry _e in _mine) {
                Assert.IsFalse(_e.HasSecondary);
            }
        }

        [Test]
        public void Shape_DifferentPartNames_NoSecondary() {
            InputAction _a = map.AddAction("ShapeC");
            _a.AddCompositeBinding("2DVector")
                .With("up", "<Gamepad>/dpad/up").With("down", "<Gamepad>/dpad/down")
                .With("left", "<Gamepad>/dpad/left").With("right", "<Gamepad>/dpad/right");
            _a.AddCompositeBinding("1DAxis")
                .With("positive", "<Gamepad>/buttonSouth").With("negative", "<Gamepad>/buttonEast");
            LogAssert.Expect(LogType.Warning, new Regex("ShapeC.*GamepadSecondary"));
            Assert.IsFalse(BindingSlots.HasSlot(_a, BindingSlot.GamepadSecondary));
        }

        [Test]
        public void Shape_SamePartsOtherOrder_Counts() {
            InputAction _a = map.AddAction("ShapeD");
            _a.AddCompositeBinding("2DVector")
                .With("up", "<Gamepad>/dpad/up").With("down", "<Gamepad>/dpad/down")
                .With("left", "<Gamepad>/dpad/left").With("right", "<Gamepad>/dpad/right");
            _a.AddCompositeBinding("2DVector")
                .With("Right", "<Gamepad>/buttonEast").With("left", "<Gamepad>/buttonWest")
                .With("down", "<Gamepad>/buttonSouth").With("up", "<Gamepad>/buttonNorth");
            Assert.IsTrue(BindingSlots.HasSlot(_a, BindingSlot.GamepadSecondary));
            Assert.AreEqual(9, BindingSlots.Find(_a, BindingSlot.GamepadSecondary, "up"));
            Assert.AreEqual(6, BindingSlots.Find(_a, BindingSlot.GamepadSecondary, "right"));
            Assert.AreEqual(6, BindingSlots.Find(_a, BindingSlot.GamepadSecondary, "Right"));
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void Shape_WarnsOncePerActionAndSlot() {
            InputAction _a = map.AddAction("ShapeE");
            _a.AddBinding("<Gamepad>/leftStick");
            _a.AddCompositeBinding("2DVector")
                .With("up", "<Gamepad>/dpad/up").With("down", "<Gamepad>/dpad/down")
                .With("left", "<Gamepad>/dpad/left").With("right", "<Gamepad>/dpad/right");
            LogAssert.Expect(LogType.Warning, new Regex("ShapeE.*GamepadSecondary"));
            BindingSlots.HasSlot(_a, BindingSlot.GamepadSecondary);
            BindingSlots.HasSlot(_a, BindingSlot.GamepadSecondary);
            BindingSlots.HasSlot(_a, BindingSlot.GamepadSecondary);
            LogAssert.NoUnexpectedReceived();
        }
        #endregion
    }
}
