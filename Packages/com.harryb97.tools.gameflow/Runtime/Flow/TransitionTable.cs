using System;
using System.Collections.Generic;

namespace HarryTools.GameFlow {
    /// <summary>Stores the transition definitions and resolves the one that matches a request.</summary>
    internal sealed class TransitionTable {
        // ==================== VARIABLES ===================
        private readonly Dictionary<(Type, Type), Func<TransitionRequest, TransitionPlan>> m_exact = new Dictionary<(Type, Type), Func<TransitionRequest, TransitionPlan>>();
        private readonly Dictionary<Type, Func<TransitionRequest, TransitionPlan>> m_any = new Dictionary<Type, Func<TransitionRequest, TransitionPlan>>();
        private readonly Dictionary<Type, Func<TransitionRequest, TransitionPlan>> m_close = new Dictionary<Type, Func<TransitionRequest, TransitionPlan>>();

        // ==================== METHODS ====================
        public void DefineEnter(Type _from, Type _to, Func<TransitionRequest, TransitionPlan> _build) {
            Check(_build);
            m_exact[(_from, _to)] = _build;
        }

        public void DefineEnter(Type _to, Func<TransitionRequest, TransitionPlan> _build) {
            Check(_build);
            m_any[_to] = _build;
        }

        public void DefineClose(Type _closing, Func<TransitionRequest, TransitionPlan> _build) {
            Check(_build);
            m_close[_closing] = _build;
        }

        /// <summary>Exact (from, to), then (any, to). Close requests use the closing state. Null when nothing matches.</summary>
        public Func<TransitionRequest, TransitionPlan> Resolve(TransitionRequest _request) {
            Func<TransitionRequest, TransitionPlan> _build;
            if (_request.Kind == TransitionKind.Close) {
                return m_close.TryGetValue(_request.Closing, out _build) ? _build : null;
            }
            if (_request.From != null && m_exact.TryGetValue((_request.From, _request.To), out _build)) {
                return _build;
            }
            return m_any.TryGetValue(_request.To, out _build) ? _build : null;
        }

        private static void Check(Func<TransitionRequest, TransitionPlan> _build) {
            if (_build == null) {
                throw new ArgumentNullException(nameof(_build));
            }
        }
    }
}
