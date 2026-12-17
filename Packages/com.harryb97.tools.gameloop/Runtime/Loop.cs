namespace HarryTools.GameLoop {
    public class Loop : ILoopable {
        // ==================== VARIABLES ===================
        #region Public Variables
        public string LoopID { get; }
        public bool IsPaused { get; set; }

        public LoopSystem.LoopDelegate Update { get; private set; }
        public LoopSystem.LoopDelegate FixedUpdate { get; private set; }
        public LoopSystem.LoopDelegate LateUpdate { get; private set; }
        #endregion

        // ==================== START ====================
        public Loop(string _loopId) {
            LoopID = _loopId;
        }

        // ==================== METHODS ====================
        public void AddUpdateListener(LoopSystem.LoopDelegate _listener) {
            Update += _listener;
        }

        public void AddFixedUpdateListener(LoopSystem.LoopDelegate _listener) {
            FixedUpdate += _listener;
        }

        public void AddLateUpdateListener(LoopSystem.LoopDelegate _listener) {
            LateUpdate += _listener;
        }

        // =================================================

        public void RemoveUpdateListener(LoopSystem.LoopDelegate _listener) {
            Update -= _listener;
        }

        public void RemoveFixedUpdateListener(LoopSystem.LoopDelegate _listener) {
            FixedUpdate -= _listener;
        }

        public void RemoveLateUpdateListener(LoopSystem.LoopDelegate _listener) {
            LateUpdate -= _listener;
        }
    }
}