using System;
using UnityEngine;

namespace HarryTools.PrefabLightmaps {
    /// <summary> A light and the baked settings it needs to be applied to an instance </summary>
    [Serializable]
    public struct BakedLight {
        // ==================== VARIABLES ===================
        public Light light;
        public LightmapBakeType bakeType;
        public MixedLightingMode mixedMode;
        public int occlusionMaskChannel;
        public int probeOcclusionLightIndex;
    }
}
