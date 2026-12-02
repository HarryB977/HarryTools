using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using HarryTools.LoggerTool;

namespace HarryTools.GameFlow {
    /// <summary>
    /// A stack of game states. Requests to enter or close a state run as transitions: the plan declared for the
    /// request loads first, then the stack changes. Events and state callbacks run on the main thread.
    /// </summary>
    public sealed class GameFlow : IDisposable {
        // ==================== VARIABLES ===================
        private const string Category = "GameFlow";

        #region Events
        public event Action<Transition> TransitionStarted;
        public event Action<Transition, LoadFailure> TransitionFailed;
        public event Action<Transition> TransitionCompleted;
        #endregion

        #region Public Variables
        /// <summary>Active states, from bottom to top.</summary>
        public IReadOnlyList<GameState> Stack => m_stack;
        public GameState Top => m_stack.Count > 0 ? m_stack[m_stack.Count - 1] : null;
        public bool IsTransitioning { get; private set; }

        /// <summary>The transition in progress, or the last one that failed. Null otherwise.</summary>
        public Transition Current { get; private set; }
        #endregion

        #region Private Variables
        private readonly List<GameState> m_stack = new List<GameState>();
        private readonly Dictionary<Type, GameState> m_states = new Dictionary<Type, GameState>();
        private readonly TransitionTable m_table = new TransitionTable();
        private readonly CancellationTokenSource m_cancellation = new CancellationTokenSource();
        private bool m_disposed;

        // True from the moment the flow is free until the last handler of the finished transition returned.
        private bool m_notifying;
        private PendingRequest m_pending;
        #endregion

        // ==================== METHODS ====================
        #region Registration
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
            return Execute(typeof(T), _payload, false);
        }

        public UniTask<TransitionOutcome> GoTo(Type _state, object _payload = null) {
            if (_state == null) {
                throw new ArgumentNullException(nameof(_state));
            }
            return Execute(_state, _payload, false);
        }

        /// <summary>Closes the state on top of the stack. Only states that stack can be closed.</summary>
        public UniTask<TransitionOutcome> Close(object _payload = null) {
            return Execute(null, _payload, true);
        }

        /// <summary>Releases a transition that waits for confirmation. Does nothing otherwise.</summary>
        public void Continue() {
            if (IsTransitioning) {
                Current?.Operation?.Continue();
            }
        }

        /// <summary>Runs the failed phase again. Not available yet: always <see cref="TransitionOutcome.Ignored"/>.</summary>
        public UniTask<TransitionOutcome> Retry() {
            Logger.LogWarning(Category, "Retry request ignored: retrying a failed transition is not supported yet.");
            return UniTask.FromResult(TransitionOutcome.Ignored);
        }

        /// <summary>Cancels the active transition. Every request made afterwards is ignored.</summary>
        public void Dispose() {
            if (m_disposed) {
                return;
            }
            m_disposed = true;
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
        private async UniTask<TransitionOutcome> Execute(Type _target, object _payload, bool _close) {
            await UniTask.SwitchToMainThread();

            if (m_disposed) {
                return Ignore("the flow was disposed");
            }
            if (IsTransitioning) {
                return Ignore("a transition is already running");
            }
            if (m_notifying) {
                if (m_pending != null) {
                    return Ignore("another request is already waiting for the current transition to finish");
                }
                PendingRequest _pending = new PendingRequest(_target, _payload, _close);
                m_pending = _pending;
                return await _pending.Completion.Task;
            }

            if (!TryCreateRequest(_target, _payload, _close, out TransitionRequest _request, out string _reason)) {
                return Ignore(_reason);
            }

            IsTransitioning = true;
            Transition _transition;
            LoadOperation _operation = null;
            LoadFailure _buildFailure = null;
            TransitionPlan _plan = null;
            try {
                Func<TransitionRequest, TransitionPlan> _build = m_table.Resolve(_request);
                _plan = (_build != null ? _build(_request) : null) ?? new TransitionPlan();
                _operation = new LoadOperation(_plan.Phases ?? new List<LoadPhase>(), new LoadOptions { WaitForContinue = _plan.WaitForContinue });
            } catch (Exception _exception) {
                Logger.LogError(Category, $"Building the transition plan failed: {_exception}");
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

            LoadStatus _status = await _operation.RunAsync(m_cancellation.Token);
            await UniTask.SwitchToMainThread();

            switch (_status) {
                case LoadStatus.Completed:
                    ApplyStack(_request);
                    Current = null;
                    IsTransitioning = false;
                    m_notifying = true;
                    EnterTarget(_request);
                    return Finish(_transition, TransitionOutcome.Completed, null);
                case LoadStatus.Failed:
                    IsTransitioning = false;
                    return Finish(_transition, TransitionOutcome.Failed, _operation.Failure);
                default:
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
            TransitionOutcome _outcome = await Execute(_pending.Target, _pending.Payload, _pending.IsClose);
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

        private void ApplyStack(TransitionRequest _request) {
            switch (_request.Kind) {
                case TransitionKind.Replace:
                    while (m_stack.Count > 0) {
                        GameState _exiting = m_stack[m_stack.Count - 1];
                        Guard(() => _exiting.OnExit(), _exiting, nameof(GameState.OnExit));
                        m_stack.RemoveAt(m_stack.Count - 1);
                    }
                    m_stack.Add(m_states[_request.To]);
                    break;
                case TransitionKind.Push:
                    GameState _covered = Top;
                    Guard(() => _covered.OnCovered(), _covered, nameof(GameState.OnCovered));
                    m_stack.Add(m_states[_request.To]);
                    break;
                case TransitionKind.Close:
                    GameState _closing = Top;
                    Guard(() => _closing.OnExit(), _closing, nameof(GameState.OnExit));
                    m_stack.RemoveAt(m_stack.Count - 1);
                    break;
            }
        }

        private void EnterTarget(TransitionRequest _request) {
            if (_request.Kind == TransitionKind.Close) {
                GameState _uncovered = Top;
                if (_uncovered != null) {
                    Guard(() => _uncovered.OnUncovered(), _uncovered, nameof(GameState.OnUncovered));
                }
                return;
            }

            GameState _entered = Top;
            Guard(() => _entered.OnEnter(_request.Payload), _entered, nameof(GameState.OnEnter));
        }

        private TransitionOutcome Ignore(string _reason) {
            Logger.LogWarning(Category, $"Request ignored: {_reason}.");
            return TransitionOutcome.Ignored;
        }
        #endregion

        #region Callbacks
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

        private sealed class PendingRequest {
            public readonly Type Target;
            public readonly object Payload;
            public readonly bool IsClose;
            public readonly UniTaskCompletionSource<TransitionOutcome> Completion = new UniTaskCompletionSource<TransitionOutcome>();

            public PendingRequest(Type _target, object _payload, bool _isClose) {
                Target = _target;
                Payload = _payload;
                IsClose = _isClose;
            }
        }
    }
}
