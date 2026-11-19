using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;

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
            base.TearDown();
        }
        #endregion

        // ==================== TESTS ====================
        #region Tests
        [Test]
        public void Find_Primary_Secondary_Gamepad() {
            Assert.AreEqual(0, BindingSlots.Find(jump, BindingSlot.Primary));
            Assert.AreEqual(1, BindingSlots.Find(jump, BindingSlot.Secondary));
            Assert.AreEqual(2, BindingSlots.Find(jump, BindingSlot.Gamepad));
        }

        [Test]
        public void Find_NoSecondary_MinusOne() {
            Assert.AreEqual(-1, BindingSlots.Find(single, BindingSlot.Secondary));
            Assert.IsFalse(BindingSlots.HasSlot(single, BindingSlot.Secondary));
            Assert.IsFalse(BindingSlots.HasSlot(single, BindingSlot.Gamepad));
            Assert.IsTrue(BindingSlots.HasSlot(single, BindingSlot.Primary));
        }

        [Test]
        public void Find_CompositePart() {
            Assert.AreEqual(1, BindingSlots.Find(move, BindingSlot.Primary, "up"));
            Assert.AreEqual(6, BindingSlots.Find(move, BindingSlot.Secondary, "up"));
            Assert.AreEqual(9, BindingSlots.Find(move, BindingSlot.Secondary, "right"));
            Assert.AreEqual(0, BindingSlots.Find(move, BindingSlot.Primary));
            Assert.AreEqual(-1, BindingSlots.Find(move, BindingSlot.Primary, "missing"));
            Assert.IsTrue(BindingSlots.IsComposite(move, BindingSlot.Primary));
            Assert.IsFalse(BindingSlots.IsComposite(move, BindingSlot.Gamepad));
            Assert.IsFalse(BindingSlots.IsComposite(jump, BindingSlot.Primary));
        }

        [Test]
        public void Find_ClearedBinding_StillSlot() {
            BindingOverrides.SetPath(jump, 1, "");
            Assert.AreEqual(1, BindingSlots.Find(jump, BindingSlot.Secondary));
        }

        [Test]
        public void PartsOf_Order() {
            CollectionAssert.AreEqual(new[] { "up", "down", "left", "right" }, BindingSlots.PartsOf(move, BindingSlot.Primary));
            Assert.AreEqual(0, BindingSlots.PartsOf(jump, BindingSlot.Primary).Count);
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
            Assert.IsTrue(BindingSlots.HasSlot(_mixed, BindingSlot.Primary));
            Assert.IsFalse(BindingSlots.HasSlot(_mixed, BindingSlot.Gamepad));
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
            Assert.AreEqual("", BindingSlots.DisplayName(jump, BindingSlot.Secondary));
            Assert.AreNotEqual("", BindingSlots.DisplayName(jump, BindingSlot.Primary));
        }
        #endregion
    }
}
