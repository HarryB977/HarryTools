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
        /// <summary>
        /// Declares what has to load before this state is entered. It only fills the plan: the work runs later, once the
        /// previous state has left. Not called when the flow has a definition for the transition.
        /// </summary>
        protected internal virtual void OnLoad(LoadPlan _plan) { }

        /// <summary>Called when everything has loaded and this state becomes the active one.</summary>
        protected internal virtual void OnEnter(object _payload) { }

        /// <summary>Declares the work that has to finish before this state leaves the stack.</summary>
        protected internal virtual void OnUnload(LoadSteps _steps) { }

        /// <summary>Called when the work of <see cref="OnUnload"/> has finished and this state leaves the stack.</summary>
        protected internal virtual void OnExit() { }

        /// <summary>Called when another state is pushed on top of this one.</summary>
        protected internal virtual void OnCovered() { }

        /// <summary>Called when the state above this one is closed.</summary>
        protected internal virtual void OnUncovered() { }
    }
}
