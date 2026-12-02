using System;
using UnityEngine.SceneManagement;

namespace HarryTools.GameFlow {
    /// <summary>Scene load notifications from <see cref="SceneManager.sceneLoaded"/>.</summary>
    internal sealed class UnitySceneLoadSource : ISceneLoadSource {
        // ==================== VARIABLES ===================
        private event Action<Scene> m_sceneLoaded;

        public event Action<Scene> SceneLoaded {
            add {
                if (m_sceneLoaded == null) {
                    SceneManager.sceneLoaded += OnSceneLoaded;
                }
                m_sceneLoaded += value;
            }
            remove {
                m_sceneLoaded -= value;
                if (m_sceneLoaded == null) {
                    SceneManager.sceneLoaded -= OnSceneLoaded;
                }
            }
        }

        // ==================== METHODS ====================
        private void OnSceneLoaded(Scene _scene, LoadSceneMode _mode) {
            m_sceneLoaded?.Invoke(_scene);
        }
    }
}
