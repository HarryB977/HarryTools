using System;
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

namespace HarryTools.GameFlow.Tests {
#if UNITY_EDITOR
    [PrebuildSetup(typeof(DetectionSceneSetup))]
    [PostBuildCleanup(typeof(DetectionSceneSetup))]
#endif
    public class GameFlowDetectionTests {
        // ==================== VARIABLES ===================
        private List<string> m_log;
        private FakeSceneSource m_source;
        private GameFlow m_flow;
        private StateA m_a;
        private readonly List<Scene> m_scenes = new List<Scene>();
        private int m_sceneCounter;

        [SetUp]
        public void SetUp() {
            m_log = new List<string>();
            m_source = new FakeSceneSource();
            m_flow = new GameFlow(m_source);
            m_a = new StateA(m_log);
            m_flow.Register(m_a);
        }

        [TearDown]
        public void TearDown() {
            m_flow.Dispose();
            foreach (Scene _scene in m_scenes) {
                if (_scene.isLoaded) {
                    SceneManager.UnloadSceneAsync(_scene);
                }
            }
            m_scenes.Clear();
        }

        // ==================== METHODS ====================
        private void DefineEnterA(bool _detect, bool _waitForContinue, params LoadPhase[] _phases) {
            m_flow.DefineEnter<StateA>(_plan => {
                _plan.DetectSceneTasks = _detect;
                _plan.WaitForContinue = _waitForContinue;
                _plan.Phases.AddRange(_phases);
            });
        }

        private Scene CreateScene() {
            Scene _scene = SceneManager.CreateScene("GameFlowDetect" + m_sceneCounter++);
            m_scenes.Add(_scene);
            return _scene;
        }

        private static FakeProvider AddProvider(Scene _scene, string _name, params ILoadTask[] _tasks) {
            GameObject _object = new GameObject(_name);
            SceneManager.MoveGameObjectToScene(_object, _scene);
            FakeProvider _provider = _object.AddComponent<FakeProvider>();
            _provider.Tasks.AddRange(_tasks);
            return _provider;
        }

        private async UniTask<UniTask<TransitionOutcome>> StartTransition() {
            UniTask<TransitionOutcome> _go = m_flow.GoTo<StateA>();
            await TestWait.Until(() => m_flow.IsTransitioning);
            return _go;
        }

        // =================================================
        #region Detection
        [UnityTest]
        public IEnumerator Detect_FindsProvidersInScenesLoadedDuringTransition() => UniTask.ToCoroutine(async () => {
            FakeTask _declared = new FakeTask("declared");
            FakeTask _first = new FakeTask("first");
            FakeTask _second = new FakeTask("second");
            FakeTask _third = new FakeTask("third");
            DefineEnterA(true, false, new LoadPhase("load", _declared));
            Scene _s1 = CreateScene();
            Scene _s2 = CreateScene();
            AddProvider(_s1, "p1", _first, _second);
            AddProvider(_s2, "p2", _third);

            UniTask<TransitionOutcome> _go = await StartTransition();
            Assert.AreEqual(1, m_source.SubscriberCount);
            m_source.Raise(_s1);
            m_source.Raise(_s2);
            _declared.Complete();
            await TestWait.Until(() => _first.StartedCount == 1);

            Assert.AreEqual("Detect", m_flow.Current.Operation.PhaseName);
            Assert.AreEqual(1, _second.StartedCount);
            Assert.AreEqual(1, _third.StartedCount);
            Assert.AreEqual(0, m_source.SubscriberCount);

            _first.Complete();
            _second.Complete();
            _third.Complete();
            Assert.AreEqual(TransitionOutcome.Completed, await _go);
        });

        [UnityTest]
        public IEnumerator Detect_TasksFollowSceneLoadOrderThenHierarchy_SceneScannedOnce() => UniTask.ToCoroutine(async () => {
            FakeTask _declared = new FakeTask("declared");
            FakeTask _a1 = new FakeTask("a1");
            FakeTask _a2 = new FakeTask("a2");
            FakeTask _b1 = new FakeTask("b1");
            DefineEnterA(true, false, new LoadPhase("load", _declared));
            Scene _s1 = CreateScene();
            Scene _s2 = CreateScene();
            FakeProvider _pa1 = AddProvider(_s1, "a1", _a1);
            AddProvider(_s1, "a2", _a2);
            FakeProvider _pb1 = AddProvider(_s2, "b1", _b1);
            List<string> _started = new List<string>();
            _a1.Started = () => _started.Add("a1");
            _a2.Started = () => _started.Add("a2");
            _b1.Started = () => _started.Add("b1");

            UniTask<TransitionOutcome> _go = await StartTransition();
            m_source.Raise(_s2);
            m_source.Raise(_s1);
            m_source.Raise(_s2);
            _declared.Complete();
            await TestWait.Until(() => _started.Count == 3);

            Assert.AreEqual(1, _pb1.CallCount);
            Assert.AreEqual(1, _pa1.CallCount);

            CollectionAssert.AreEqual(new[] { "b1", "a1", "a2" }, _started);

            _b1.Complete();
            _a1.Complete();
            _a2.Complete();
            Assert.AreEqual(TransitionOutcome.Completed, await _go);
        });

        [UnityTest]
        public IEnumerator Detect_IgnoresScenesLoadedBefore() => UniTask.ToCoroutine(async () => {
            FakeTask _declared = new FakeTask("declared");
            FakeTask _task = new FakeTask("task");
            DefineEnterA(true, false, new LoadPhase("load", _declared));
            Scene _scene = CreateScene();
            FakeProvider _provider = AddProvider(_scene, "p", _task);
            m_source.Raise(_scene);

            UniTask<TransitionOutcome> _go = await StartTransition();
            _declared.Complete();

            Assert.AreEqual(TransitionOutcome.Completed, await _go);
            Assert.AreEqual(0, _provider.CallCount);
            Assert.AreEqual(0, _task.StartedCount);
        });

        [UnityTest]
        public IEnumerator Detect_IgnoresInactiveObjects() => UniTask.ToCoroutine(async () => {
            FakeTask _declared = new FakeTask("declared");
            FakeTask _active = new FakeTask("active");
            DefineEnterA(true, false, new LoadPhase("load", _declared));
            Scene _scene = CreateScene();
            AddProvider(_scene, "active", _active);
            FakeProvider _inactive = AddProvider(_scene, "inactive", new FakeTask("inactive"));
            _inactive.gameObject.SetActive(false);
            FakeProvider _child = AddProvider(_scene, "child", new FakeTask("underInactive"));
            GameObject _parent = new GameObject("parent");
            SceneManager.MoveGameObjectToScene(_parent, _scene);
            _child.transform.SetParent(_parent.transform);
            _parent.SetActive(false);

            UniTask<TransitionOutcome> _go = await StartTransition();
            m_source.Raise(_scene);
            _declared.Complete();
            await TestWait.Until(() => _active.StartedCount == 1);
            _active.Complete();

            Assert.AreEqual(TransitionOutcome.Completed, await _go);
            Assert.AreEqual(0, _inactive.CallCount);
            Assert.AreEqual(0, _child.CallCount);
        });

        [UnityTest]
        public IEnumerator Detect_SkipsScenesUnloadedBeforeResolution() => UniTask.ToCoroutine(async () => {
            FakeTask _declared = new FakeTask("declared");
            DefineEnterA(true, false, new LoadPhase("load", _declared));
            Scene _scene = CreateScene();
            FakeProvider _provider = AddProvider(_scene, "p", new FakeTask("task"));

            UniTask<TransitionOutcome> _go = await StartTransition();
            m_source.Raise(_scene);
            m_source.Raise(default);
            await SceneManager.UnloadSceneAsync(_scene);
            _declared.Complete();

            Assert.AreEqual(TransitionOutcome.Completed, await _go);
            Assert.AreEqual(0, _provider.CallCount);
        });

        [UnityTest]
        public IEnumerator Detect_RunsAfterDeclaredPhases() => UniTask.ToCoroutine(async () => {
            FakeTask _declared = new FakeTask("declared");
            FakeTask _detected = new FakeTask("detected");
            DefineEnterA(true, true, new LoadPhase("load", _declared));
            Scene _scene = CreateScene();
            FakeProvider _provider = AddProvider(_scene, "p", _detected);
            List<string> _phases = new List<string>();

            UniTask<TransitionOutcome> _go = await StartTransition();
            m_flow.Current.Operation.PhaseStarted += (_i, _n) => _phases.Add(_n);
            m_source.Raise(_scene);
            await TestWait.Frames(3);
            Assert.AreEqual(0, _provider.CallCount);
            Assert.AreEqual("load", m_flow.Current.Operation.PhaseName);

            _declared.Complete();
            await TestWait.Until(() => _detected.StartedCount == 1);
            CollectionAssert.AreEqual(new[] { "Detect" }, _phases);
            Assert.AreEqual(LoadStatus.Running, m_flow.Current.Operation.Status);

            _detected.Complete();
            await TestWait.Until(() => m_flow.Current.Operation.Status == LoadStatus.WaitingForContinue);
            m_flow.Continue();
            Assert.AreEqual(TransitionOutcome.Completed, await _go);
        });

        [UnityTest]
        public IEnumerator Detect_Disabled_NoDetectPhase() => UniTask.ToCoroutine(async () => {
            FakeTask _declared = new FakeTask("declared");
            DefineEnterA(false, false, new LoadPhase("load", _declared));
            Scene _scene = CreateScene();
            FakeProvider _provider = AddProvider(_scene, "p", new FakeTask("task"));
            List<string> _phases = new List<string>();

            UniTask<TransitionOutcome> _go = await StartTransition();
            m_flow.Current.Operation.PhaseStarted += (_i, _n) => _phases.Add(_n);
            m_source.Raise(_scene);
            _declared.Complete();

            Assert.AreEqual(TransitionOutcome.Completed, await _go);
            CollectionAssert.IsEmpty(_phases);
            Assert.AreEqual(0, m_source.SubscribeCount);
            Assert.AreEqual(0, _provider.CallCount);
        });

        [UnityTest]
        public IEnumerator Detect_UnsubscribesOnFailureAndCompletion() => UniTask.ToCoroutine(async () => {
            FakeTask _declared = new FakeTask("declared");
            FakeTask _detected = new FakeTask("detected");
            DefineEnterA(true, false, new LoadPhase("load", _declared));
            Scene _scene = CreateScene();
            AddProvider(_scene, "p", _detected);

            UniTask<TransitionOutcome> _go = await StartTransition();
            Assert.AreEqual(1, m_source.SubscribeCount);
            m_source.Raise(_scene);
            _declared.Fail(new Exception("declared failed"));

            Assert.AreEqual(TransitionOutcome.Failed, await _go);
            Assert.AreEqual(1, m_source.UnsubscribeCount);
            Assert.AreEqual(0, m_source.SubscriberCount);

            UniTask<TransitionOutcome> _retry = m_flow.Retry();
            await TestWait.Until(() => _declared.StartedCount == 2);
            _declared.Complete();
            await TestWait.Until(() => _detected.StartedCount == 1);
            _detected.Complete();

            Assert.AreEqual(TransitionOutcome.Completed, await _retry);
            Assert.AreEqual(2, m_source.SubscribeCount);
            Assert.AreEqual(2, m_source.UnsubscribeCount);

            UniTask<TransitionOutcome> _again = m_flow.GoTo<StateA>();
            await TestWait.Until(() => m_flow.IsTransitioning);
            Assert.AreEqual(3, m_source.SubscribeCount);
            Assert.AreEqual(1, m_source.SubscriberCount);
            await TestWait.Until(() => _declared.StartedCount == 3);
            _declared.Complete();
            Assert.AreEqual(TransitionOutcome.Completed, await _again);
            Assert.AreEqual(3, m_source.UnsubscribeCount);
            Assert.AreEqual(0, m_source.SubscriberCount);
        });

        [UnityTest]
        public IEnumerator Detect_RetriedPhaseLoadsScene_SceneDetected() => UniTask.ToCoroutine(async () => {
            FakeTask _declared = new FakeTask("declared");
            FakeTask _detected = new FakeTask("detected");
            DefineEnterA(true, false, new LoadPhase("load", _declared));
            Scene _scene = CreateScene();
            AddProvider(_scene, "p", _detected);

            UniTask<TransitionOutcome> _go = await StartTransition();
            _declared.Fail(new Exception("declared failed"));
            Assert.AreEqual(TransitionOutcome.Failed, await _go);
            Assert.AreEqual(0, m_source.SubscriberCount);

            _declared.Started = () => m_source.Raise(_scene);
            UniTask<TransitionOutcome> _retry = m_flow.Retry();
            await TestWait.Until(() => _declared.StartedCount == 2);
            Assert.AreEqual(1, m_source.SubscriberCount);
            _declared.Complete();
            await TestWait.Until(() => _detected.StartedCount == 1);
            _detected.Complete();

            Assert.AreEqual(TransitionOutcome.Completed, await _retry);
            Assert.AreEqual(2, m_source.SubscribeCount);
            Assert.AreEqual(2, m_source.UnsubscribeCount);
            Assert.AreEqual(0, m_source.SubscriberCount);
        });

        [UnityTest]
        public IEnumerator Detect_UnsubscribesOnDispose() => UniTask.ToCoroutine(async () => {
            DefineEnterA(true, false, new LoadPhase("load", new FakeTask("declared")));

            UniTask<TransitionOutcome> _go = await StartTransition();
            Assert.AreEqual(1, m_source.SubscriberCount);
            m_flow.Dispose();

            Assert.AreEqual(TransitionOutcome.Cancelled, await _go);
            Assert.AreEqual(1, m_source.UnsubscribeCount);
            Assert.AreEqual(0, m_source.SubscriberCount);
        });

        [UnityTest]
        public IEnumerator Detect_NewRequestDiscardsFailedTransition_UnsubscribedOnce() => UniTask.ToCoroutine(async () => {
            FakeTask _declared = new FakeTask("declared");
            DefineEnterA(true, false, new LoadPhase("load", _declared));

            UniTask<TransitionOutcome> _go = await StartTransition();
            _declared.Fail(new Exception("declared failed"));
            Assert.AreEqual(TransitionOutcome.Failed, await _go);
            Assert.AreEqual(1, m_source.UnsubscribeCount);

            UniTask<TransitionOutcome> _again = m_flow.GoTo<StateA>();
            await TestWait.Until(() => _declared.StartedCount == 2);
            _declared.Complete();
            Assert.AreEqual(TransitionOutcome.Completed, await _again);
            Assert.AreEqual(2, m_source.SubscribeCount);
            Assert.AreEqual(2, m_source.UnsubscribeCount);
        });

        [UnityTest]
        public IEnumerator Detect_ProviderThrows_FailsAndRetryResolvesAgain() => UniTask.ToCoroutine(async () => {
            LogAssert.Expect(LogType.Error, new Regex("Loading failed in"));
            FakeTask _declared = new FakeTask("declared");
            FakeTask _detected = new FakeTask("detected");
            InvalidOperationException _error = new InvalidOperationException("provider failed");
            DefineEnterA(true, false, new LoadPhase("load", _declared));
            Scene _scene = CreateScene();
            FakeProvider _provider = AddProvider(_scene, "p", _detected);
            _provider.Throw = _error;
            LoadFailure _failure = null;
            m_flow.TransitionFailed += (_t, _f) => _failure = _f;

            UniTask<TransitionOutcome> _go = await StartTransition();
            m_source.Raise(_scene);
            _declared.Complete();

            Assert.AreEqual(TransitionOutcome.Failed, await _go);
            Assert.IsNull(_failure.TaskName);
            Assert.AreEqual("Detect", _failure.PhaseName);
            Assert.AreSame(_error, _failure.Exception);
            Assert.AreEqual(1, m_source.UnsubscribeCount);

            _provider.Throw = null;
            UniTask<TransitionOutcome> _retry = m_flow.Retry();
            await TestWait.Until(() => _detected.StartedCount == 1);
            _detected.Complete();

            Assert.AreEqual(TransitionOutcome.Completed, await _retry);
            Assert.AreEqual(2, _provider.CallCount);
            Assert.AreEqual(1, m_source.UnsubscribeCount);
        });

        [UnityTest]
        public IEnumerator Detect_SceneLoadedBetweenFailureAndRetry_NotRegistered() => UniTask.ToCoroutine(async () => {
            FakeTask _declared = new FakeTask("declared");
            FakeTask _detected = new FakeTask("detected");
            DefineEnterA(true, false, new LoadPhase("load", _declared));
            Scene _scene = CreateScene();
            FakeProvider _provider = AddProvider(_scene, "p", _detected);

            UniTask<TransitionOutcome> _go = await StartTransition();
            _declared.Fail(new Exception("declared failed"));
            Assert.AreEqual(TransitionOutcome.Failed, await _go);

            m_source.Raise(_scene);

            UniTask<TransitionOutcome> _retry = m_flow.Retry();
            await TestWait.Until(() => _declared.StartedCount == 2);
            _declared.Complete();

            Assert.AreEqual(TransitionOutcome.Completed, await _retry);
            Assert.AreEqual(0, _provider.CallCount);
            Assert.AreEqual(0, _detected.StartedCount);
            Assert.AreEqual(0, m_source.SubscriberCount);
        });

        [UnityTest]
        public IEnumerator Detect_DisposeWhileFailedAfterRetry_NoSubscribersLeft() => UniTask.ToCoroutine(async () => {
            FakeTask _declared = new FakeTask("declared");
            DefineEnterA(true, false, new LoadPhase("load", _declared));

            UniTask<TransitionOutcome> _go = await StartTransition();
            _declared.Fail(new Exception("first failure"));
            Assert.AreEqual(TransitionOutcome.Failed, await _go);

            UniTask<TransitionOutcome> _retry = m_flow.Retry();
            await TestWait.Until(() => _declared.StartedCount == 2);
            Assert.AreEqual(1, m_source.SubscriberCount);
            _declared.Fail(new Exception("second failure"));
            Assert.AreEqual(TransitionOutcome.Failed, await _retry);

            m_flow.Dispose();
            Assert.AreEqual(0, m_source.SubscriberCount);
            Assert.AreEqual(m_source.SubscribeCount, m_source.UnsubscribeCount);
        });

        [UnityTest]
        public IEnumerator Detect_ProviderReturnsNull_Fails() => UniTask.ToCoroutine(async () => {
            LogAssert.Expect(LogType.Error, new Regex("Loading failed in"));
            FakeTask _declared = new FakeTask("declared");
            DefineEnterA(true, false, new LoadPhase("load", _declared));
            Scene _scene = CreateScene();
            FakeProvider _provider = AddProvider(_scene, "p");
            _provider.ReturnNull = true;
            LoadFailure _failure = null;
            m_flow.TransitionFailed += (_t, _f) => _failure = _f;

            UniTask<TransitionOutcome> _go = await StartTransition();
            m_source.Raise(_scene);
            _declared.Complete();

            Assert.AreEqual(TransitionOutcome.Failed, await _go);
            Assert.IsNull(_failure.TaskName);
            Assert.AreEqual("Detect", _failure.PhaseName);
        });
        #endregion

#if UNITY_EDITOR
        // =================================================
        #region Real scene manager
        [UnityTest]
        public IEnumerator Detect_RealSceneManager_SceneLoadedHooked() => UniTask.ToCoroutine(async () => {
            GameFlow _flow = new GameFlow();
            Scene _loaded = default;
            try {
                FakeTask _declared = new FakeTask("declared");
                _flow.Register(new StateA(m_log));
                _flow.DefineEnter<StateA>(_plan => {
                    _plan.DetectSceneTasks = true;
                    _plan.Phases.Add(new LoadPhase("load", _declared));
                });

                UniTask<TransitionOutcome> _go = _flow.GoTo<StateA>();
                await TestWait.Until(() => _flow.IsTransitioning);
                LoadOperation _operation = _flow.Current.Operation;

                AsyncOperation _load = EditorSceneManager.LoadSceneAsyncInPlayMode(
                    DetectionSceneSetup.ScenePath, new LoadSceneParameters(LoadSceneMode.Additive));
                await _load;
                _loaded = SceneManager.GetSceneByPath(DetectionSceneSetup.ScenePath);
                Assert.IsTrue(_loaded.isLoaded);

                _declared.Complete();
                Assert.AreEqual(TransitionOutcome.Completed, await _go);
                Assert.IsTrue(_operation.TryGetTaskProgress(SceneTestProvider.TaskId, out float _progress));
                Assert.AreEqual(1f, _progress);
            } finally {
                _flow.Dispose();
                if (_loaded.isLoaded) {
                    await SceneManager.UnloadSceneAsync(_loaded);
                }
            }
        });
        #endregion
#endif
    }

#if UNITY_EDITOR
    /// <summary>Creates the temporary scene used by the real scene manager test and deletes it afterwards.</summary>
    public sealed class DetectionSceneSetup : IPrebuildSetup, IPostBuildCleanup {
        // ==================== VARIABLES ===================
        public const string Folder = "Assets/__GameFlowTests__";
        public const string ScenePath = Folder + "/DetectionScene.unity";

        // ==================== METHODS ====================
        public void Setup() {
            if (!AssetDatabase.IsValidFolder(Folder)) {
                AssetDatabase.CreateFolder("Assets", "__GameFlowTests__");
            }
            try {
                Scene _scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                try {
                    GameObject _object = new GameObject("Provider");
                    _object.AddComponent<SceneTestProvider>();
                    SceneManager.MoveGameObjectToScene(_object, _scene);
                    EditorSceneManager.SaveScene(_scene, ScenePath);
                } finally {
                    EditorSceneManager.CloseScene(_scene, true);
                }
                AssetDatabase.Refresh();
            } catch {
                Cleanup();
                throw;
            }
        }

        public void Cleanup() {
            AssetDatabase.DeleteAsset(Folder);
            AssetDatabase.Refresh();
        }
    }
#endif
}
