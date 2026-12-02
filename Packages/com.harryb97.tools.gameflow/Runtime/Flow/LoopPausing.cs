#if HARRYTOOLS_GAMEFLOW_GAMELOOP
using System.Collections.Generic;
using HarryTools.GameLoop;
#endif

namespace HarryTools.GameFlow {
    /// <summary>
    /// Pauses the loops a state declares while it is covered and resumes them afterwards. It resumes only the loops it
    /// paused itself. Without the gameloop package it does nothing.
    /// </summary>
    internal sealed class LoopPausing {
#if HARRYTOOLS_GAMEFLOW_GAMELOOP
        // ==================== VARIABLES ===================
        private readonly Dictionary<GameState, List<string>> m_paused = new Dictionary<GameState, List<string>>();

        // ==================== METHODS ====================
        /// <summary>Pauses the declared loops that are running. Missing loops are skipped.</summary>
        public void Cover(GameState _state) {
            IReadOnlyList<string> _declared = _state.LoopsPausedWhileCovered;
            if (_declared == null || _declared.Count == 0) {
                return;
            }

            List<string> _pausedByFlow = new List<string>();
            foreach (string _name in _declared) {
                if (_name != null && LoopSystem.TryGetLoop(_name, out ILoopable _loop) && !_loop.IsPaused) {
                    _loop.IsPaused = true;
                    _pausedByFlow.Add(_name);
                }
            }

            if (_pausedByFlow.Count > 0) {
                m_paused[_state] = _pausedByFlow;
            }
        }

        /// <summary>Resumes the loops paused for the state. Used when it is uncovered and when it leaves the stack.</summary>
        public void Uncover(GameState _state) {
            if (!m_paused.Remove(_state, out List<string> _names)) {
                return;
            }
            Resume(_names);
        }

        /// <summary>Resumes every loop paused for any state.</summary>
        public void UncoverAll() {
            foreach (List<string> _names in m_paused.Values) {
                Resume(_names);
            }
            m_paused.Clear();
        }

        private static void Resume(List<string> _names) {
            foreach (string _name in _names) {
                if (LoopSystem.TryGetLoop(_name, out ILoopable _loop)) {
                    _loop.IsPaused = false;
                }
            }
        }
#else
        // ==================== METHODS ====================
        public void Cover(GameState _state) { }

        public void Uncover(GameState _state) { }

        public void UncoverAll() { }
#endif
    }
}
