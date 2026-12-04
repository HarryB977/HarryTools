using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HarryTools.InputTool.Tests {
    public class InputSaveDataTests {
        // ==================== VARIABLES ===================
        #region Private Variables
        // Explicit ids so two assets built from the same json share action and binding ids
        private const string Json = @"{
            ""name"": ""SaveActions"",
            ""maps"": [{
                ""name"": ""Gameplay"",
                ""id"": ""aaaaaaaa-0000-0000-0000-000000000001"",
                ""actions"": [{ ""name"": ""Jump"", ""type"": ""Button"", ""id"": ""bbbbbbbb-0000-0000-0000-000000000001"", ""expectedControlType"": ""Button"", ""processors"": """", ""interactions"": """", ""initialStateCheck"": false }],
                ""bindings"": [
                    { ""name"": """", ""id"": ""cccccccc-0000-0000-0000-000000000001"", ""path"": ""<Keyboard>/space"", ""interactions"": """", ""processors"": """", ""groups"": """", ""action"": ""Jump"", ""isComposite"": false, ""isPartOfComposite"": false },
                    { ""name"": """", ""id"": ""cccccccc-0000-0000-0000-000000000002"", ""path"": ""<Gamepad>/buttonSouth"", ""interactions"": """", ""processors"": """", ""groups"": """", ""action"": ""Jump"", ""isComposite"": false, ""isPartOfComposite"": false }
                ]
            }],
            ""controlSchemes"": []
        }";

        private InputActionAsset source;
        private InputActionAsset target;
        #endregion

        [SetUp]
        public void SetUp() {
            source = InputActionAsset.FromJson(Json);
            target = InputActionAsset.FromJson(Json);
        }

        [TearDown]
        public void TearDown() {
            Object.DestroyImmediate(source);
            Object.DestroyImmediate(target);
        }

        // ==================== TESTS ====================
        #region Tests
        [Test]
        public void SaveData_RoundTrip() {
            InputAction _jump = source.FindAction("Gameplay/Jump");
            BindingOverrides.SetPath(_jump, 0, "<Keyboard>/j");

            ControlSettingsData _controls = ControlSettingsData.Default;
            _controls.mouseSensitivity = 2.5f;
            string _json = JsonUtility.ToJson(InputSaveData.Capture(source, _controls));

            InputSaveData _loaded = JsonUtility.FromJson<InputSaveData>(_json);
            int _ignored = _loaded.ApplyTo(target);

            Assert.AreEqual(0, _ignored);
            InputAction _targetJump = target.FindAction("Gameplay/Jump");
            Assert.AreEqual("<Keyboard>/j", _targetJump.bindings[0].overridePath);
            Assert.IsNull(_targetJump.bindings[1].overridePath);
            Assert.IsTrue(_loaded.hasControls);
            Assert.AreEqual(2.5f, _loaded.controls.mouseSensitivity);
        }

        [Test]
        public void Capture_OverrideOnEmptyAuthoredBinding_RoundTrips() {
            const string _emptyBinding = @"{ ""name"": """", ""id"": ""cccccccc-0000-0000-0000-000000000003"", ""path"": """", ""interactions"": """", ""processors"": """", ""groups"": ""Keyboard&Mouse"", ""action"": ""Jump"", ""isComposite"": false, ""isPartOfComposite"": false }";
            int _close = Json.IndexOf(']', Json.IndexOf("\"bindings\""));
            string _json = Json.Insert(_close, "," + _emptyBinding);
            InputActionAsset _emptySource = InputActionAsset.FromJson(_json);
            InputActionAsset _emptyTarget = InputActionAsset.FromJson(_json);
            try {
                InputAction _sourceAction = _emptySource.FindAction("Gameplay/Jump");
                Assert.AreEqual(3, _sourceAction.bindings.Count);
                BindingOverrides.SetPath(_sourceAction, 2, "<Keyboard>/k");

                InputSaveData _data = InputSaveData.Capture(_emptySource, ControlSettingsData.Default);
                Assert.AreEqual(1, _data.bindings.Count);

                Assert.AreEqual(0, _data.ApplyTo(_emptyTarget));
                Assert.AreEqual("<Keyboard>/k", _emptyTarget.FindAction("Gameplay/Jump").bindings[2].overridePath);
            } finally {
                Object.DestroyImmediate(_emptySource);
                Object.DestroyImmediate(_emptyTarget);
            }
        }

        [Test]
        public void Load_UnknownIds_SkippedOthersApplied() {
            InputSaveData _data = new InputSaveData();
            _data.bindings.Add(new SavedBinding {
                actionId = "bbbbbbbb-0000-0000-0000-000000000001",
                bindingId = "cccccccc-0000-0000-0000-000000000002",
                path = "<Gamepad>/buttonNorth"
            });
            _data.bindings.Add(new SavedBinding {
                actionId = "bbbbbbbb-0000-0000-0000-0000000000ff",
                bindingId = "cccccccc-0000-0000-0000-000000000001",
                path = "<Keyboard>/k"
            });

            int _ignored = _data.ApplyTo(target);

            Assert.AreEqual(1, _ignored);
            InputAction _jump = target.FindAction("Gameplay/Jump");
            Assert.AreEqual("<Gamepad>/buttonNorth", _jump.bindings[1].overridePath);
            Assert.IsNull(_jump.bindings[0].overridePath);
        }

        [Test]
        public void Load_UnknownBindingId_Skipped() {
            InputSaveData _data = new InputSaveData();
            _data.bindings.Add(new SavedBinding {
                actionId = "bbbbbbbb-0000-0000-0000-000000000001",
                bindingId = "cccccccc-0000-0000-0000-0000000000ff",
                path = "<Keyboard>/k"
            });
            Assert.AreEqual(1, _data.ApplyTo(target));
        }

        [Test]
        public void SaveData_IgnoresProcessorOverrides() {
            InputAction _jump = source.FindAction("Gameplay/Jump");
            BindingOverrides.SetProcessors(_jump, 0, "scale(factor=2)");

            InputSaveData _data = InputSaveData.Capture(source, ControlSettingsData.Default);

            Assert.AreEqual(0, _data.bindings.Count);
            Assert.IsFalse(JsonUtility.ToJson(_data).Contains("scale"));
        }

        [Test]
        public void SaveData_ClearedPath_IsSaved() {
            InputAction _jump = source.FindAction("Gameplay/Jump");
            BindingOverrides.SetPath(_jump, 0, "");

            InputSaveData _data = InputSaveData.Capture(source, ControlSettingsData.Default);
            _data.ApplyTo(target);

            Assert.AreEqual(1, _data.bindings.Count);
            Assert.AreEqual("", target.FindAction("Gameplay/Jump").bindings[0].overridePath);
        }

        [Test]
        public void ControlSettingsData_Default_MatchesSpec() {
            ControlSettingsData _d = ControlSettingsData.Default;
            Assert.AreEqual(1f, _d.mouseSensitivity);
            Assert.AreEqual(1f, _d.stickSensitivity);
            Assert.IsFalse(_d.invertMouseX);
            Assert.IsFalse(_d.invertGamepadX);
            Assert.IsFalse(_d.invertMouseY);
            Assert.IsFalse(_d.invertGamepadY);
            Assert.IsTrue(_d.vibrationEnabled);
            Assert.AreEqual(1f, _d.vibrationIntensity);
        }

        [Test]
        public void Default_InvertXFalse() {
            ControlSettingsData _d = ControlSettingsData.Default;
            Assert.IsFalse(_d.invertMouseX);
            Assert.IsFalse(_d.invertGamepadX);
        }

        [Test]
        public void FromJson_Beta1Controls_InvertXFalse() {
            const string _beta1 = @"{ ""hasControls"": true, ""controls"": { ""mouseSensitivity"": 2.0, ""stickSensitivity"": 1.0, ""invertMouseY"": true, ""invertGamepadY"": false, ""vibrationEnabled"": true, ""vibrationIntensity"": 1.0 } }";
            InputSaveData _loaded = JsonUtility.FromJson<InputSaveData>(_beta1);
            Assert.IsTrue(_loaded.hasControls);
            Assert.IsFalse(_loaded.controls.invertMouseX);
            Assert.IsFalse(_loaded.controls.invertGamepadX);
            Assert.IsTrue(_loaded.controls.invertMouseY);
            Assert.AreEqual(2f, _loaded.controls.mouseSensitivity);
        }
        #endregion
    }
}
