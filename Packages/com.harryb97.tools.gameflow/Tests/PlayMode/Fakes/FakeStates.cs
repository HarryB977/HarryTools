using System;
using System.Collections.Generic;
using System.Threading;

namespace HarryTools.GameFlow.Tests {
    /// <summary>State that writes each callback into a shared log, as "Name.Callback".</summary>
    public abstract class RecordingState : GameState {
        // ==================== VARIABLES ===================
        public object LastPayload { get; private set; }
        public int EnterThreadId { get; private set; }
        public Action<LoadPlan> LoadHook;
        public Action<LoadSteps> UnloadHook;
        public Action EnterHook;
        public Action ExitHook;
        public Action CoveredHook;
        public Action UncoveredHook;
        public readonly List<ILoadTask> ExitTasks = new List<ILoadTask>();

        private readonly string m_name;
        private readonly List<string> m_log;

        // ==================== METHODS ====================
        protected RecordingState(string _name, List<string> _log) {
            m_name = _name;
            m_log = _log;
        }

        protected internal override void OnEnter(object _payload) {
            LastPayload = _payload;
            EnterThreadId = Thread.CurrentThread.ManagedThreadId;
            m_log.Add(m_name + ".Enter");
            EnterHook?.Invoke();
        }

        protected internal override void OnLoad(LoadPlan _plan) {
            LoadHook?.Invoke(_plan);
        }

        protected internal override void OnUnload(LoadSteps _steps) {
            if (ExitTasks.Count > 0) {
                _steps.Then(ExitTasks.ToArray());
            }
            UnloadHook?.Invoke(_steps);
        }

        protected internal override void OnExit() {
            m_log.Add(m_name + ".Exit");
            ExitHook?.Invoke();
        }

        protected internal override void OnCovered() {
            m_log.Add(m_name + ".Covered");
            CoveredHook?.Invoke();
        }

        protected internal override void OnUncovered() {
            m_log.Add(m_name + ".Uncovered");
            UncoveredHook?.Invoke();
        }
    }

    public sealed class StateA : RecordingState {
        public override StateMode Mode => StateMode.Replace;
        public StateA(List<string> _log) : base("A", _log) { }
    }

    public sealed class StateB : RecordingState {
        public override StateMode Mode => StateMode.Replace;
        public StateB(List<string> _log) : base("B", _log) { }
    }

    public sealed class StateC : RecordingState {
        public override StateMode Mode => StateMode.Replace;
        public StateC(List<string> _log) : base("C", _log) { }
    }

    public sealed class StateP : RecordingState {
        public override StateMode Mode => StateMode.Stack;
        public StateP(List<string> _log) : base("P", _log) { }
    }

    public sealed class StateQ : RecordingState {
        public override StateMode Mode => StateMode.Stack;
        public StateQ(List<string> _log) : base("Q", _log) { }
    }
}
