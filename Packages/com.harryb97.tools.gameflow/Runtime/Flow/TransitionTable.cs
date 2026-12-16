using System;
using System.Collections.Generic;

namespace HarryTools.GameFlow {
    /// <summary>Stores the transition definitions and resolves the one that matches a request.</summary>
    internal sealed class TransitionTable {
        // ==================== VARIABLES ===================
        private readonly Dictionary<(Type, Type), Action<LoadPlan>> m_exact = new Dictionary<(Type, Type), Action<LoadPlan>>();
        private readonly Dictionary<Type, Action<LoadPlan>> m_any = new Dictionary<Type, Action<LoadPlan>>();
        private readonly Dictionary<Type, Action<LoadPlan>> m_close = new Dictionary<Type, Action<LoadPlan>>();

        // ==================== METHODS ====================
        public void DefineEnter(Type _from, Type _to, Action<LoadPlan> _define) {
            Check(_define);
            m_exact[(_from, _to)] = _define;
        }

        public void DefineEnter(Type _to, Action<LoadPlan> _define) {
            Check(_define);
            m_any[_to] = _define;
        }

        public void DefineClose(Type _closing, Action<LoadPlan> _define) {
            Check(_define);
            m_close[_closing] = _define;
        }

        /// <summary>Exact (from, to), then (any, to). Close requests use the closing state. Null when nothing matches.</summary>
        public Action<LoadPlan> Resolve(TransitionRequest _request) {
            Action<LoadPlan> _define;
            if (_request.Kind == TransitionKind.Close) {
                return m_close.TryGetValue(_request.Closing, out _define) ? _define : null;
            }
            if (_request.From != null && m_exact.TryGetValue((_request.From, _request.To), out _define)) {
                return _define;
            }
            return m_any.TryGetValue(_request.To, out _define) ? _define : null;
        }

        private static void Check(Action<LoadPlan> _define) {
            if (_define == null) {
                throw new ArgumentNullException(nameof(_define));
            }
        }
    }
}
