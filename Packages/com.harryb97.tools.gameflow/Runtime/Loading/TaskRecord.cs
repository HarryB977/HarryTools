using System;

namespace HarryTools.GameFlow {
    /// <summary>
    /// Thread-safe progress and text key of one task inside an operation.
    /// </summary>
    internal sealed class TaskRecord {
        // ==================== VARIABLES ===================
        public readonly ILoadTask Task;

        private readonly object m_lock = new object();
        private float m_progress;
        private string m_textKey;
        private bool m_completed;

        public float Progress {
            get { lock (m_lock) { return m_progress; } }
        }

        public string TextKey {
            get { lock (m_lock) { return m_textKey; } }
        }

        /// <summary>True once a run of the task finished without error. Completed tasks are not run again on retry.</summary>
        public bool IsCompleted {
            get { lock (m_lock) { return m_completed; } }
        }

        // ==================== METHODS ====================
        public TaskRecord(ILoadTask _task) {
            Task = _task;
        }

        public void ReportProgress(float _progress) {
            if (float.IsNaN(_progress)) {
                return;
            }

            float _clamped = Math.Min(Math.Max(_progress, 0f), 1f);
            lock (m_lock) {
                if (_clamped > m_progress) {
                    m_progress = _clamped;
                }
            }
        }

        public void SetTextKey(string _key) {
            lock (m_lock) {
                m_textKey = _key;
            }
        }

        public void MarkCompleted() {
            lock (m_lock) {
                m_progress = 1f;
                m_completed = true;
            }
        }
    }
}
