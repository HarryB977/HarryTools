using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading;
using Cysharp.Threading.Tasks;
using HarryTools.LoggerTool;
using UnityEngine.SceneManagement;

namespace HarryTools.GameFlow {
    /// <summary>
    /// A stack of game states. Requests to enter or close a state run as transitions: the plan declared for the
    /// request loads first, then the stack changes. Events and state callbacks run on the main thread.
    /// </summary>
    public sealed class GameFlow : IDisposable {
        // ==================== VARIABLES ===================
        private const string Category = "GameFlow";
        private const string ExitPhasePrefix = "Exit/";
        private const string DetectPhaseName = "Detect";

        private enum RequestType {
            GoTo,
            Close,
            Retry
        }

        #region Events
        public event Action<Transition> TransitionStarted;
        public event Action<Transition, LoadFailure> TransitionFailed;
        public event Action<Transition> TransitionCompleted;
        #endregion

        #region Public Variables
        /// <summary>Active states, from bottom to top.</summary>
        public IReadOnlyList<GameState> Stack => m_stackView;
        public GameState Top => m_stack.Count > 0 ? m_stack[m_stack.Count - 1] : null;
        public bool IsTransitioning { get; private set; }

        /// <summary>The transition in progress, or the last one that failed. Null otherwise.</summary>
        public Transition Current { get; private set; }
        #endregion

        #region Private Variables
        private readonly List<GameState> m_stack = new List<GameState>();
        private readonly ReadOnlyCollection<GameState> m_stackView;
        private readonly Dictionary<Type, GameState> m_states = new Dictionary<Type, GameState>();
        private readonly TransitionTable m_table = new TransitionTable();
        private readonly CancellationTokenSource m_cancellation = new CancellationTokenSource();
        private readonly ISceneLoadSource m_sceneSource;
        private readonly LoopPausing m_loopPausing = new LoopPausing();
        private bool m_disposed;

        // Scenes registered by the transition in progress, or by the last failed one that can still be retried.
        private SceneDetection m_detection;

        // True while a state callback of the stack change (exit, covered, uncovered) runs.
        private bool m_applying;

        // True from the moment the flow is free until the last handler of the finished transition returned.
        private bool m_notifying;
        private PendingRequest m_pending;
        #endregion

        // ==================== METHODS ====================
        #region Registration
        public GameFlow() : this(new UnitySceneLoadSource()) { }

        internal GameFlow(ISceneLoadSource _source) {
            m_sceneSource = _source ?? throw new ArgumentNullException(nameof(_source));
            m_stackView = m_stack.AsReadOnly();
        }

        public void Register(GameState _state) {
            if (_state == null) {
                throw new ArgumentNullException(nameof(_state));
            }

            Type _type = _state.GetType();
            if (m_states.ContainsKey(_type)) {
                throw new ArgumentException($"A state of type {_type.Name} is already registered.", nameof(_state));
            }
            m_states.Add(_type, _state);
        }

        public T GetState<T>() where T : GameState {
            return m_states.TryGetValue(typeof(T), out GameState _state) ? (T)_state : null;
        }

        /// <summary>Defines the transition into <typeparamref name="TTo"/> from any state.</summary>
        public void DefineEnter<TTo>(Func<TransitionRequest, TransitionPlan> _build) where TTo : GameState {
            m_table.DefineEnter(typeof(TTo), _build);
        }

        /// <summary>Defines the transition into <typeparamref name="TTo"/> when <typeparamref name="TFrom"/> is on top.</summary>
        public void DefineEnter<TFrom, TTo>(Func<TransitionRequest, TransitionPlan> _build) where TFrom : GameState where TTo : GameState {
            m_table.DefineEnter(typeof(TFrom), typeof(TTo), _build);
        }

        /// <summary>Defines the transition that closes <typeparamref name="TClosing"/>, whatever state is left below it.</summary>
        public void DefineClose<TClosing>(Func<TransitionRequest, TransitionPlan> _build) where TClosing : GameState {
            m_table.DefineClose(typeof(TClosing), _build);
        }
        #endregion

        #region Requests
        public UniTask<TransitionOutcome> GoTo<T>(object _payload = null) where T : GameState {
            return Execute(typeof(T), _payload, RequestType.GoTo);
        }

        public UniTask<TransitionOutcome> GoTo(Type _state, object _payload = null) {
            if (_state == null) {
                throw new ArgumentNullException(nameof(_state));
            }
            return Execute(_state, _payload, RequestType.GoTo);
        }

        /// <summary>Closes the state on top of the stack. Only states that stack can be closed.</summary>
        public UniTask<TransitionOutcome> Close(object _payload = null) {
            return Execute(null, _payload, RequestType.Close);
        }

        /// <summary>Releases a transition that waits for confirmation. Does nothing otherwise.</summary>
        public void Continue() {
            if (IsTransitioning) {
                Current?.Operation?.Continue();
            }
        }

        /// <summary>
        /// Runs the failed transition again from the phase that failed, with the same request. Ignored when
        /// <see cref="Current"/> is not a failed transition.
        /// </summary>
        public UniTask<TransitionOutcome> Retry() {
            return Execute(null, null, RequestType.Retry);
        }

        /// <summary>Cancels the active transition. Every request made afterwards is ignored.</summary>
        public void Dispose() {
            if (m_disposed) {
                return;
            }
            m_disposed = true;
            m_loopPausing.UncoverAll();
            EndDetection();
            // Cancelled but not disposed: a callback that disposes the flow can still be followed by code reading the token.
            m_cancellation.Cancel();

            PendingRequest _pending = m_pending;
            m_pending = null;
            if (_pending != null) {
                Logger.LogWarning(Category, "Request ignored: the flow was disposed.");
                _pending.Completion.TrySetResult(TransitionOutcome.Ignored);
            }
        }
        #endregion

        #region Transitions
        private async UniTask<TransitionOutcome> Execute(Type _target, object _payload, RequestType _type) {
            await UniTask.SwitchToMainThread();

            if (m_disposed) {
                return Ignore("the flow was disposed");
            }
            if (m_applying) {
                return Ignore("requested while a transition is applying its stack changes");
            }
            if (IsTransitioning) {
                return Ignore("a transition is already running");
            }
            if (m_notifying) {
                if (m_pending != null) {
                    return Ignore("another request is already waiting for the current transition to finish");
                }
                PendingRequest _pending = new PendingRequest(_target, _payload, _type);
                m_pending = _pending;
                return await _pending.Completion.Task;
            }

            if (_type == RequestType.Retry) {
                Transition _failed = Current;
                if (_failed == null) {
                    return Ignore("there is no failed transition to retry");
                }
                LoadStatus _failedStatus = _failed.Operation.Status;
                if (_failedStatus == LoadStatus.Failed) {
                    IsTransitioning = true;
                    m_detection?.Resubscribe();
                    return await Drive(_failed, _failed.Operation.RetryAsync(m_cancellation.Token));
                }
                if (_failedStatus == LoadStatus.NotStarted) {
                    // The transition failed while it was being built and its operation never ran.
                    return await Start(_failed.Request);
                }
                return Ignore("the operation of the failed transition was driven outside the flow");
            }

            if (!TryCreateRequest(_target, _payload, _type == RequestType.Close, out TransitionRequest _request, out string _reason)) {
                return Ignore(_reason);
            }
            return await Start(_request);
        }

        // Builds the transition of a request and runs it from its first phase.
        private async UniTask<TransitionOutcome> Start(TransitionRequest _request) {
            IsTransitioning = true;
            EndDetection();
            Transition _transition;
            LoadOperation _operation = null;
            LoadFailure _buildFailure = null;
            TransitionPlan _plan = null;
            try {
                Func<TransitionRequest, TransitionPlan> _build = m_table.Resolve(_request);
                _plan = (_build != null ? _build(_request) : null) ?? new TransitionPlan();

                List<GameState> _exiting = GetExitingStates(_request);
                List<LoadPhase> _phases = new List<LoadPhase>();
                foreach (GameState _state in _exiting) {
                    _phases.Add(new LoadPhase(ExitPhasePrefix + _state.GetType().Name, _state.GetExitTasks() ?? Array.Empty<ILoadTask>()));
                }
                if (_plan.Phases != null) {
                    _phases.AddRange(_plan.Phases);
                }

                if (_plan.DetectSceneTasks) {
                    SceneDetection _detection = new SceneDetection(m_sceneSource);
                    m_detection = _detection;
                    _phases.Add(LoadPhase.Deferred(DetectPhaseName, _detection.Resolve));
                }

                _operation = new LoadOperation(_phases, new LoadOptions { WaitForContinue = _plan.WaitForContinue });
                _operation.PhaseCompleted += (_index, _name) => {
                    if (_index < _exiting.Count) {
                        ExitState(_exiting[_index]);
                    }
                };
            } catch (Exception _exception) {
                Logger.LogError(Category, $"Building the transition plan failed: {_exception}");
                EndDetection();
                _buildFailure = new LoadFailure(null, -1, null, _exception);
                _plan = null;
            }

            if (_buildFailure != null) {
                _transition = new Transition(_request, null, new LoadOperation(new List<LoadPhase>()));
                Current = _transition;
                IsTransitioning = false;
                return Finish(_transition, TransitionOutcome.Failed, _buildFailure);
            }

            _transition = new Transition(_request, _plan.ScreenKey, _operation);
            Current = _transition;
            Raise(TransitionStarted, nameof(TransitionStarted), _transition);

            return await Drive(_transition, _operation.RunAsync(m_cancellation.Token));
        }

        // Waits for the operation to end and applies what is left of the stack change.
        private async UniTask<TransitionOutcome> Drive(Transition _transition, UniTask<LoadStatus> _run) {
            LoadStatus _status = await _run;
            await UniTask.SwitchToMainThread();
            if (m_disposed) {
                _status = LoadStatus.Cancelled;
            }

            switch (_status) {
                case LoadStatus.Completed:
                    EndDetection();
                    ApplyStack(_transition.Request);
                    Current = null;
                    IsTransitioning = false;
                    m_notifying = true;
                    EnterTarget(_transition.Request);
                    return Finish(_transition, TransitionOutcome.Completed, null);
                case LoadStatus.Failed:
                    m_detection?.Unsubscribe();
                    IsTransitioning = false;
                    return Finish(_transition, TransitionOutcome.Failed, _transition.Operation.Failure);
                default:
                    EndDetection();
                    Current = null;
                    IsTransitioning = false;
                    return TransitionOutcome.Cancelled;
            }
        }

        // Raises the final event with the flow free, then starts the request held while the handlers ran.
        private TransitionOutcome Finish(Transition _transition, TransitionOutcome _outcome, LoadFailure _failure) {
            m_notifying = true;
            if (_outcome == TransitionOutcome.Completed) {
                Raise(TransitionCompleted, nameof(TransitionCompleted), _transition);
            } else {
                Raise(TransitionFailed, nameof(TransitionFailed), _transition, _failure);
            }
            m_notifying = false;

            PendingRequest _pending = m_pending;
            m_pending = null;
            if (_pending != null) {
                RunPending(_pending).Forget();
            }
            return _outcome;
        }

        private async UniTaskVoid RunPending(PendingRequest _pending) {
            TransitionOutcome _outcome;
            try {
                _outcome = await Execute(_pending.Target, _pending.Payload, _pending.Type);
            } catch (Exception _exception) {
                Logger.LogError(Category, $"A held request failed to start: {_exception}");
                IsTransitioning = false;
                _outcome = TransitionOutcome.Failed;
            }
            _pending.Completion.TrySetResult(_outcome);
        }

        private bool TryCreateRequest(Type _target, object _payload, bool _close, out TransitionRequest _request, out string _reason) {
            _request = default;
            _reason = null;
            Type _from = Top?.GetType();

            if (_close) {
                if (m_stack.Count == 0) {
                    _reason = "the stack is empty, there is nothing to close";
                    return false;
                }
                if (Top.Mode == StateMode.Replace) {
                    _reason = $"{_from.Name} replaces the stack and cannot be closed";
                    return false;
                }
                Type _below = m_stack.Count > 1 ? m_stack[m_stack.Count - 2].GetType() : null;
                _request = new TransitionRequest(TransitionKind.Close, _from, _below, _from, _payload);
                return true;
            }

            if (!m_states.TryGetValue(_target, out GameState _state)) {
                _reason = $"{_target.Name} is not registered";
                return false;
            }
            if (_state.Mode == StateMode.Replace) {
                _request = new TransitionRequest(TransitionKind.Replace, _from, _target, null, _payload);
                return true;
            }
            if (m_stack.Count == 0) {
                _reason = $"{_target.Name} stacks and the stack is empty";
                return false;
            }
            if (m_stack.Contains(_state)) {
                _reason = $"{_target.Name} is already in the stack";
                return false;
            }
            _request = new TransitionRequest(TransitionKind.Push, _from, _target, null, _payload);
            return true;
        }

        // Leaving the stack happens at the end of each exit phase: the state gets OnExit, then it is removed.
        private void ExitState(GameState _exiting) {
            GuardApplying(() => _exiting.OnExit(), _exiting, nameof(GameState.OnExit));
            m_stack.Remove(_exiting);
            m_loopPausing.Uncover(_exiting);
        }

        // States that leave the stack, from top to bottom: all of them on a replace, the closing one on a close.
        private List<GameState> GetExitingStates(TransitionRequest _request) {
            List<GameState> _exiting = new List<GameState>();
            switch (_request.Kind) {
                case TransitionKind.Replace:
                    for (int _i = m_stack.Count - 1; _i >= 0; _i--) {
                        _exiting.Add(m_stack[_i]);
                    }
                    break;
                case TransitionKind.Close:
                    _exiting.Add(Top);
                    break;
            }
            return _exiting;
        }

        // The exiting states already left the stack in their exit phases: only the entered state is left to place.
        private void ApplyStack(TransitionRequest _request) {
            switch (_request.Kind) {
                case TransitionKind.Replace:
                    m_stack.Add(m_states[_request.To]);
                    break;
                case TransitionKind.Push:
                    GameState _covered = Top;
                    GuardApplying(() => _covered.OnCovered(), _covered, nameof(GameState.OnCovered));
                    m_loopPausing.Cover(_covered);
                    m_stack.Add(m_states[_request.To]);
                    break;
            }
        }

        private void EnterTarget(TransitionRequest _request) {
            if (_request.Kind == TransitionKind.Close) {
                GameState _uncovered = Top;
                if (_uncovered != null) {
                    m_loopPausing.Uncover(_uncovered);
                    Guard(() => _uncovered.OnUncovered(), _uncovered, nameof(GameState.OnUncovered));
                }
                return;
            }

            GameState _entered = Top;
            Guard(() => _entered.OnEnter(_request.Payload), _entered, nameof(GameState.OnEnter));
        }

        // Stops listening and forgets the registered scenes. Called whenever the transition that owns them ends.
        private void EndDetection() {
            m_detection?.Unsubscribe();
            m_detection = null;
        }

        private TransitionOutcome Ignore(string _reason) {
            Logger.LogWarning(Category, $"Request ignored: {_reason}.");
            return TransitionOutcome.Ignored;
        }
        #endregion

        #region Callbacks
        private void GuardApplying(Action _callback, GameState _state, string _name) {
            m_applying = true;
            try {
                Guard(_callback, _state, _name);
            } finally {
                m_applying = false;
            }
        }

        private static void Guard(Action _callback, GameState _state, string _name) {
            try {
                _callback();
            } catch (Exception _exception) {
                Logger.LogError(Category, $"{_state.GetType().Name}.{_name} threw: {_exception}");
            }
        }

        private static void Raise(Action<Transition> _handler, string _name, Transition _transition) {
            if (_handler == null) {
                return;
            }
            foreach (Delegate _delegate in _handler.GetInvocationList()) {
                try {
                    ((Action<Transition>)_delegate)(_transition);
                } catch (Exception _exception) {
                    Logger.LogError(Category, $"A {_name} subscriber threw: {_exception}");
                }
            }
        }

        private static void Raise(Action<Transition, LoadFailure> _handler, string _name, Transition _transition, LoadFailure _failure) {
            if (_handler == null) {
                return;
            }
            foreach (Delegate _delegate in _handler.GetInvocationList()) {
                try {
                    ((Action<Transition, LoadFailure>)_delegate)(_transition, _failure);
                } catch (Exception _exception) {
                    Logger.LogError(Category, $"A {_name} subscriber threw: {_exception}");
                }
            }
        }
        #endregion

        // Scenes loaded since the transition started, and the scan that turns them into load tasks.
        private sealed class SceneDetection {
            private readonly ISceneLoadSource m_source;
            private readonly List<Scene> m_scenes = new List<Scene>();
            private bool m_subscribed;
            private bool m_resolved;

            public SceneDetection(ISceneLoadSource _source) {
                m_source = _source;
                Subscribe();
            }

            // Listens again for a retried transition. Does nothing once the Detect phase has started resolving.
            public void Resubscribe() {
                if (!m_resolved) {
                    Subscribe();
                }
            }

            private void Subscribe() {
                if (m_subscribed) {
                    return;
                }
                m_subscribed = true;
                m_source.SceneLoaded += OnSceneLoaded;
            }

            public void Unsubscribe() {
                if (!m_subscribed) {
                    return;
                }
                m_subscribed = false;
                m_source.SceneLoaded -= OnSceneLoaded;
            }

            // Resolver of the Detect phase: stops listening, then collects the tasks of the registered scenes.
            public IEnumerable<ILoadTask> Resolve() {
                m_resolved = true;
                Unsubscribe();

                List<ILoadTask> _tasks = new List<ILoadTask>();
                List<ILoadTaskProvider> _providers = new List<ILoadTaskProvider>();
                HashSet<int> _seen = new HashSet<int>();
                foreach (Scene _scene in m_scenes) {
                    if (!_scene.IsValid() || !_scene.isLoaded || !_seen.Add(_scene.handle)) {
                        continue;
                    }
                    foreach (UnityEngine.GameObject _root in _scene.GetRootGameObjects()) {
                        // The search includes the object it starts from even when that object is inactive.
                        if (!_root.activeInHierarchy) {
                            continue;
                        }
                        _providers.Clear();
                        _root.GetComponentsInChildren(false, _providers);
                        foreach (ILoadTaskProvider _provider in _providers) {
                            IEnumerable<ILoadTask> _provided = _provider.GetLoadTasks();
                            if (_provided == null) {
                                throw new InvalidOperationException($"The load task provider {_provider.GetType().Name} returned null.");
                            }
                            _tasks.AddRange(_provided);
                        }
                    }
                }
                return _tasks;
            }

            private void OnSceneLoaded(Scene _scene) {
                m_scenes.Add(_scene);
            }
        }

        private sealed class PendingRequest {
            public readonly Type Target;
            public readonly object Payload;
            public readonly RequestType Type;
            public readonly UniTaskCompletionSource<TransitionOutcome> Completion = new UniTaskCompletionSource<TransitionOutcome>();

            public PendingRequest(Type _target, object _payload, RequestType _type) {
                Target = _target;
                Payload = _payload;
                Type = _type;
            }
        }
    }
}
