using UnityEngine;

namespace HarryTools.PrefabLightmaps.Editor {
    /// <summary> The lighting settings a prefab is baked with when it has none of its own </summary>
    internal static class DefaultLightingSettings {
        // ==================== METHODS ====================
        /// <summary> A new in-memory instance. The caller destroys it when the bake is over </summary>
        public static LightingSettings Create() {
            return new LightingSettings {
                name = "PrefabLightmaps Default",
                hideFlags = HideFlags.DontSave,
                bakedGI = true,
                realtimeGI = false,
                // Unity falls back to the CPU lightmapper when no suitable GPU is available
                lightmapper = LightingSettings.Lightmapper.ProgressiveGPU,
                mixedBakeMode = MixedLightingMode.Shadowmask,
                directionalityMode = LightmapsMode.CombinedDirectional,
                lightmapResolution = 20,
                lightmapMaxSize = 1024,
                lightmapCompression = LightmapCompression.NormalQuality
            };
        }
    }
}
