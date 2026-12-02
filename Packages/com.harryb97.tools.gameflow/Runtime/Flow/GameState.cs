using System;
using System.Collections.Generic;

namespace HarryTools.GameFlow {
    /// <summary>
    /// Base class of the states of a <see cref="GameFlow"/>. One instance of each state is registered once and reused,
    /// so it keeps its data between visits.
    /// </summary>
    public abstract class GameState {
        // ==================== VARIABLES ===================
        /// <summary>Whether this state replaces the stack or is pushed on top of it.</summary>
        public abstract StateMode Mode { get; }

        /// <summary>Names of the loops paused while this state is covered by another one.</summary>
        public virtual IReadOnlyList<string> LoopsPausedWhileCovered => Array.Empty<string>();

        // ==================== METHODS ====================
        /// <summary>Called synchronously at the end of the transition that enters this state.</summary>
        protected internal virtual void OnEnter(object _payload) { }

        /// <summary>Tasks that run in the exit phase when this state leaves the stack.</summary>
        protected internal virtual IEnumerable<ILoadTask> GetExitTasks() => Array.Empty<ILoadTask>();

        /// <summary>Called after the exit phase of this state completed, when it leaves the stack.</summary>
        protected internal virtual void OnExit() { }

        /// <summary>Called when another state is pushed on top of this one.</summary>
        protected internal virtual void OnCovered() { }

        /// <summary>Called when the state above this one is closed.</summary>
        protected internal virtual void OnUncovered() { }
    }
}
