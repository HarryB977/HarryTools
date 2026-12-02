using System;

namespace HarryTools.InputTool {
    /// <summary> A cursor mode held above the map mode until released. Releasing twice is safe </summary>
    public sealed class CursorRequest : IDisposable {
        // ==================== VARIABLES ===================
        #region Public Variables
        public MapCursorStyle Mode => mode;

        /// <summary> False once released, or when the controller that made it was reset </summary>
        public bool IsActive => owner != null;
        #endregion

        #region Private Variables
        private readonly MapCursorStyle mode;
        private CursorController owner;
        #endregion

        // ==================== CONSTRUCTOR ====================
        internal CursorRequest(CursorController _owner, MapCursorStyle _mode) {
            owner = _owner;
            mode = _mode;
        }

        // ==================== METHODS ====================
        #region Public Methods
        /// <summary> Same as <see cref="Dispose"/> </summary>
        public void Release() {
            Dispose();
        }

        /// <summary> Gives the cursor back to the previous request or to the map mode </summary>
        public void Dispose() {
            if (owner == null) return;
            CursorController _owner = owner;
            owner = null;
            _owner.Remove(this);
        }
        #endregion

        // ==================== INTERNAL ====================
        #region Internal
        /// <summary> Forgets the controller without touching the cursor </summary>
        internal void Detach() {
            owner = null;
        }
        #endregion
    }
}
