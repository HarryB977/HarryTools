using System;
using UnityEngine;

namespace HarryTools.PrefabLightmaps {
    /// <summary> Result of baking a prefab: its lightmaps and the renderers and lights that use them </summary>
    [Serializable]
    public sealed class PrefabLightmapsBake {
        // ==================== VARIABLES ===================
        public BakedLightmap[] lightmaps = Array.Empty<BakedLightmap>();
        public BakedRenderer[] renderers = Array.Empty<BakedRenderer>();
        public BakedLight[] lights = Array.Empty<BakedLight>();
        public LightmapsMode mode;
        public Hash128 fingerprint;

        // ==================== PROPERTIES ===================
        /// <summary> True when the bake holds no lightmaps </summary>
        public bool IsEmpty => lightmaps == null || lightmaps.Length == 0;
    }
}
