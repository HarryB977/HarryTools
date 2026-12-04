#if HARRYTOOLS_INPUT_LOGIC
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XInput;

using HarryTools.Conditions;

namespace HarryTools.InputTool.Tests {
    public class LogicIntegrationTests : InputTestFixture {
        // ==================== VARIABLES ===================
        #region Private Variables
        private RumbleGamepad pad;
        private InputActionAsset asset;
        private GameInputSettings settings;
        private LogicContext context;
        #endregion

        // ==================== SETUP ====================
        #region Setup
        public override void Setup() {
            base.Setup();
            InputSystem.settings.backgroundBehavior = UnityEngine.InputSystem.InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = UnityEngine.InputSystem.InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.RegisterLayout<RumbleGamepad>();
            pad = InputSystem.AddDevice<RumbleGamepad>();

            asset = ScriptableObject.CreateInstance<InputActionAsset>();
            asset.name = "LogicActions";
            asset.AddActionMap("Gameplay").AddAction("Fire", InputActionType.Button, "<Gamepad>/buttonSouth");
            asset.AddActionMap("UI").AddAction("Click", InputActionType.Button, "<Mouse>/leftButton");
            settings = ScriptableObject.CreateInstance<GameInputSettings>();
            settings.Configure(asset, "Gameplay");
            GameInputSettings.Use(settings);
            GameInput.SetSaveStore(new FakeSaveStore());
            GameInput.Initialize();
            context = new LogicContext(null);
        }

        public override void TearDown() {
            GameInputSettings.Use(null);
            GameInput.SetSaveStore(null);
            Object.DestroyImmediate(settings);
            Object.DestroyImmediate(asset);
            base.TearDown();
        }

        private void ActivatePad() {
            Press(pad.buttonSouth);
            Release(pad.buttonSouth);
        }
        #endregion

        // ==================== TESTS ====================
        #region Tests
        [Test]
        public void DeviceCondition_Matches() {
            DeviceKindCondition _xbox = new DeviceKindCondition(DeviceKind.Xbox, false);
            DeviceKindCondition _keyboard = new DeviceKindCondition(DeviceKind.KeyboardMouse, false);
            Assert.IsTrue(_keyboard.Check(context));
            Assert.IsFalse(_xbox.Check(context));

            InputSystem.AddDevice<XInputControllerWindows>();
            XInputControllerWindows _xpad = (XInputControllerWindows)InputSystem.devices[InputSystem.devices.Count - 1];
            Press(_xpad.buttonSouth);

            Assert.IsTrue(_xbox.Check(context));
            Assert.IsFalse(_keyboard.Check(context));
        }

        [Test]
        public void DeviceCondition_AnyGamepad() {
            DeviceKindCondition _any = new DeviceKindCondition(DeviceKind.Xbox, true);
            Assert.IsFalse(_any.Check(context));

            ActivatePad();

            Assert.AreEqual(DeviceKind.Generic, GameInput.Device.Current);
            Assert.IsTrue(_any.Check(context));
        }

        [Test]
        public void DeviceCondition_Invert() {
            DeviceKindCondition _notKeyboard = JsonUtility.FromJson<DeviceKindCondition>("{\"kind\":0,\"invert\":true}");
            Assert.IsFalse(_notKeyboard.Check(context));

            ActivatePad();

            Assert.IsTrue(_notKeyboard.Check(context));
        }

        [Test]
        public void SwitchMapAction_Switches() {
            new SwitchMapAction("UI").Run(context, default);
            Assert.AreEqual("UI", GameInput.Maps.Current.name);
        }

        [Test]
        public void PushPop_Actions() {
            new PushMapAction("UI").Run(context, default);
            Assert.AreEqual("UI", GameInput.Maps.Current.name);
            Assert.AreEqual(1, GameInput.Maps.Depth);

            new PopMapAction().Run(context, default);
            Assert.AreEqual("Gameplay", GameInput.Maps.Current.name);
            Assert.AreEqual(0, GameInput.Maps.Depth);
        }

        [Test]
        public void RumbleAction_DrivesBothMotors() {
            ActivatePad();
            try {
                new RumbleAction(0.6f, 0.3f, 5f).Run(context, default);
                Assert.AreEqual(0.6f, pad.Low, 0.001f);
                Assert.AreEqual(0.3f, pad.High, 0.001f);
            } finally {
                GameInput.Controls.StopRumble();
            }
        }

        [Test]
        public void PauseAndResumeActions_TogglePause() {
            ActivatePad();
            try {
                GameInput.Controls.Rumble(0.6f, 0.3f, 5f);

                new PauseRumbleAction().Run(context, default);
                Assert.IsTrue(GameInput.Controls.IsRumblePaused);
                Assert.AreEqual(0f, pad.Low);

                new ResumeRumbleAction().Run(context, default);
                Assert.IsFalse(GameInput.Controls.IsRumblePaused);
                Assert.AreEqual(0.6f, pad.Low, 0.001f);
            } finally {
                GameInput.Controls.StopRumble();
            }
        }

#if UNITY_EDITOR
        [Test]
        public void RumbleAction_OldIntensity_Migrates() {
            const string _folder = "Assets/__InputTests__";
            const string _path = _folder + "/RumbleActionOld.asset";
            bool _createdFolder = !UnityEditor.AssetDatabase.IsValidFolder(_folder);
            if (_createdFolder) UnityEditor.AssetDatabase.CreateFolder("Assets", "__InputTests__");

            RumbleActionHolder _template = ScriptableObject.CreateInstance<RumbleActionHolder>();
            UnityEditor.MonoScript _script = UnityEditor.MonoScript.FromScriptableObject(_template);
            Object.DestroyImmediate(_template);
            Assert.IsTrue(UnityEditor.AssetDatabase.TryGetGUIDAndLocalFileIdentifier(_script, out string _guid, out long _fileId));

            // The old data is written as YAML, since asset loading is what applies the former field names
            string[] _lines = {
                "%YAML 1.1",
                "%TAG !u! tag:unity3d.com,2011:",
                "--- !u!114 &11400000",
                "MonoBehaviour:",
                "  m_ObjectHideFlags: 0",
                "  m_CorrespondingSourceObject: {fileID: 0}",
                "  m_PrefabInstance: {fileID: 0}",
                "  m_PrefabAsset: {fileID: 0}",
                "  m_GameObject: {fileID: 0}",
                "  m_Enabled: 1",
                "  m_EditorHideFlags: 0",
                "  m_Script: {fileID: 11500000, guid: " + _guid + ", type: 3}",
                "  m_Name: RumbleActionOld",
                "  m_EditorClassIdentifier: ",
                "  action:",
                "    intensity: 0.7",
                "    duration: 1",
                ""
            };
            string _yaml = string.Join("\n", _lines);
            System.IO.File.WriteAllText(_path, _yaml);
            try {
                UnityEditor.AssetDatabase.ImportAsset(_path, UnityEditor.ImportAssetOptions.ForceUpdate);
                RumbleActionHolder _loaded = UnityEditor.AssetDatabase.LoadAssetAtPath<RumbleActionHolder>(_path);
                Assert.IsNotNull(_loaded);
                Assert.AreEqual(0.7f, _loaded.Action.LowFrequency, 0.001f, "low");
                Assert.AreEqual(0.7f, _loaded.Action.HighFrequency, 0.001f, "high");
            } finally {
                UnityEditor.AssetDatabase.DeleteAsset(_path);
                if (_createdFolder) UnityEditor.AssetDatabase.DeleteAsset(_folder);
            }
        }

        [Test]
        public void RumbleAction_ManagedReference_OldIntensity_Migrates() {
            const string _folder = "Assets/__InputTests__";
            const string _path = _folder + "/RumbleActionReferenceOld.asset";
            bool _createdFolder = !UnityEditor.AssetDatabase.IsValidFolder(_folder);
            if (_createdFolder) UnityEditor.AssetDatabase.CreateFolder("Assets", "__InputTests__");

            RumbleActionReferenceHolder _template = ScriptableObject.CreateInstance<RumbleActionReferenceHolder>();
            UnityEditor.MonoScript _script = UnityEditor.MonoScript.FromScriptableObject(_template);
            Object.DestroyImmediate(_template);
            Assert.IsTrue(UnityEditor.AssetDatabase.TryGetGUIDAndLocalFileIdentifier(_script, out string _guid, out long _fileId));

            System.Type _type = typeof(RumbleAction);
            string[] _lines = {
                "%YAML 1.1",
                "%TAG !u! tag:unity3d.com,2011:",
                "--- !u!114 &11400000",
                "MonoBehaviour:",
                "  m_ObjectHideFlags: 0",
                "  m_CorrespondingSourceObject: {fileID: 0}",
                "  m_PrefabInstance: {fileID: 0}",
                "  m_PrefabAsset: {fileID: 0}",
                "  m_GameObject: {fileID: 0}",
                "  m_Enabled: 1",
                "  m_EditorHideFlags: 0",
                "  m_Script: {fileID: 11500000, guid: " + _guid + ", type: 3}",
                "  m_Name: RumbleActionReferenceOld",
                "  m_EditorClassIdentifier: ",
                "  action:",
                "    rid: 1000000000000000001",
                "  references:",
                "    version: 2",
                "    RefIds:",
                "    - rid: 1000000000000000001",
                "      type: {class: " + _type.Name + ", ns: " + _type.Namespace + ", asm: " + _type.Assembly.GetName().Name + "}",
                "      data:",
                "        intensity: 0.7",
                "        duration: 1",
                ""
            };
            System.IO.File.WriteAllText(_path, string.Join("\n", _lines));
            try {
                UnityEditor.AssetDatabase.ImportAsset(_path, UnityEditor.ImportAssetOptions.ForceUpdate);
                RumbleActionReferenceHolder _loaded = UnityEditor.AssetDatabase.LoadAssetAtPath<RumbleActionReferenceHolder>(_path);
                Assert.IsNotNull(_loaded);
                RumbleAction _rumble = _loaded.Action as RumbleAction;
                Assert.IsNotNull(_rumble, "the managed reference loads as a RumbleAction");
                Assert.AreEqual(0.7f, _rumble.LowFrequency, 0.001f, "low");
                Assert.AreEqual(0.7f, _rumble.HighFrequency, 0.001f, "high");
            } finally {
                UnityEditor.AssetDatabase.DeleteAsset(_path);
                if (_createdFolder) UnityEditor.AssetDatabase.DeleteAsset(_folder);
            }
        }
#endif
        #endregion
    }
}
#endif
