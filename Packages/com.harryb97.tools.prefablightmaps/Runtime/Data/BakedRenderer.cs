using System;
using UnityEngine;

namespace HarryTools.PrefabLightmaps {
    /// <summary> A renderer and the lightmap region it samples </summary>
    [Serializable]
    public struct BakedRenderer {
        // ==================== VARIABLES ===================
        public Renderer renderer;
        /// <summary> Index into <see cref="PrefabLightmapsBake.lightmaps"/> </summary>
        public int lightmap;
        public Vector4 scaleOffset;
    }
}
