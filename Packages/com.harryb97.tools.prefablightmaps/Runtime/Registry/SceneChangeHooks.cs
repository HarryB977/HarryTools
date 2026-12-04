using UnityEngine;
using UnityEngine.SceneManagement;

namespace HarryTools.PrefabLightmaps {
    /// <summary> Asks the registry to revalidate its entries whenever the scene setup changes </summary>
    internal static class SceneChangeHooks {
        // ==================== METHODS ====================
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Register() {
            // Unsubscribe first so a disabled domain reload never subscribes twice
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneUnloaded -= OnSceneUnloaded;
            SceneManager.activeSceneChanged -= OnActiveSceneChanged;

            SceneManager.sceneLoaded += OnSceneLoaded;
            SceneManager.sceneUnloaded += OnSceneUnloaded;
            SceneManager.activeSceneChanged += OnActiveSceneChanged;
        }

        private static void OnSceneLoaded(Scene _scene, LoadSceneMode _mode) => LightmapRegistry.Revalidate();

        private static void OnSceneUnloaded(Scene _scene) => LightmapRegistry.Revalidate();

        private static void OnActiveSceneChanged(Scene _previous, Scene _next) => LightmapRegistry.Revalidate();
    }
}
