using System;
using UnityEngine;

namespace HarryTools.PrefabLightmaps {
    /// <summary> One lightmap set produced by a bake: color, optional directional map and optional shadowmask </summary>
    [Serializable]
    public struct BakedLightmap {
        // ==================== VARIABLES ===================
        public Texture2D color;
        public Texture2D direction;
        public Texture2D shadowMask;
    }
}
