using System;

namespace HarryTools.InputTool {
    /// <summary> Serializes writes of an asynchronous store: one write in flight, and only the latest snapshot submitted meanwhile is written when it finishes </summary>
    internal sealed class AsyncSaveQueue {
        // ==================== VARIABLES ===================
        #region Variables
        private readonly Action<InputSaveData, Action> startWrite;
        private readonly Action finished;
        private InputSaveData pending;
        private bool inFlight;
        #endregion

        // ==================== CONSTRUCTOR ====================
        /// <param name="_startWrite"> Starts writing the snapshot and must call the given action once the write ends, whether it worked or not </param>
        internal AsyncSaveQueue(Action<InputSaveData, Action> _startWrite) {
            startWrite = _startWrite;
            finished = OnFinished;
        }

        // ==================== METHODS ====================
        #region Methods
        internal void Submit(InputSaveData _data) {
            if (inFlight) {
                pending = _data;
                return;
            }
            Begin(_data);
        }

        private void Begin(InputSaveData _data) {
            inFlight = true;
            startWrite(_data, finished);
        }

        private void OnFinished() {
            inFlight = false;
            if (pending == null) return;
            InputSaveData _next = pending;
            pending = null;
            Begin(_next);
        }
        #endregion
    }
}
