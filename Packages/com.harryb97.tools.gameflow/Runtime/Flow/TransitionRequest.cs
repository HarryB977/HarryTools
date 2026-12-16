using System;

namespace HarryTools.GameFlow {
    /// <summary>What was asked to the flow: the kind of change, its states and its payload.</summary>
    public readonly struct TransitionRequest {
        // ==================== VARIABLES ===================
        public TransitionKind Kind { get; }

        /// <summary>State on top of the stack before the transition. Null when the stack is empty.</summary>
        public Type From { get; }

        /// <summary>Target state. For <see cref="TransitionKind.Close"/>, the state left on top (null when none).</summary>
        public Type To { get; }

        /// <summary>The state being closed. Only set for <see cref="TransitionKind.Close"/>.</summary>
        public Type Closing { get; }

        public object Payload { get; }

        // ==================== METHODS ====================
        public TransitionRequest(TransitionKind _kind, Type _from, Type _to, Type _closing, object _payload) {
            Kind = _kind;
            From = _from;
            To = _to;
            Closing = _closing;
            Payload = _payload;
        }
    }
}
