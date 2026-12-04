using System.Collections.Generic;
using UnityEngine;

namespace HarryTools.PrefabLightmaps.Editor {
    /// <summary> The bake results that belong to one <see cref="PrefabLightmaps"/> owner, keyed by hierarchy path relative to the owner </summary>
    internal sealed class CollectedBake {
        // ==================== VARIABLES ===================
        public HierarchyPath OwnerPath;
        /// <summary> <c>lightmap</c> is the index into <see cref="SourceMaps"/> </summary>
        public readonly List<(HierarchyPath path, int lightmap, Vector4 scaleOffset)> Renderers = new List<(HierarchyPath path, int lightmap, Vector4 scaleOffset)>();
        public readonly List<(HierarchyPath path, LightBakingOutput output)> Lights = new List<(HierarchyPath path, LightBakingOutput output)>();
        /// <summary> Scene lightmaps this owner uses, without duplicates </summary>
        public readonly List<LightmapData> SourceMaps = new List<LightmapData>();
        public LightmapsMode Mode;
    }
}
