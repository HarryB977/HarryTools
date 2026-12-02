using System;
using UnityEngine.SceneManagement;

namespace HarryTools.GameFlow.Tests {
    /// <summary>Scene load source driven from the test. Counts subscriptions and unsubscriptions.</summary>
    internal sealed class FakeSceneSource : ISceneLoadSource {
        // ==================== VARIABLES ===================
        public int SubscribeCount { get; private set; }
        public int UnsubscribeCount { get; private set; }
        public int SubscriberCount => m_sceneLoaded == null ? 0 : m_sceneLoaded.GetInvocationList().Length;

        private Action<Scene> m_sceneLoaded;

        public event Action<Scene> SceneLoaded {
            add {
                SubscribeCount++;
                m_sceneLoaded += value;
            }
            remove {
                UnsubscribeCount++;
                m_sceneLoaded -= value;
            }
        }

        // ==================== METHODS ====================
        public void Raise(Scene _scene) {
            m_sceneLoaded?.Invoke(_scene);
        }
    }
}
