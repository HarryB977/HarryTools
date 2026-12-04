using UnityEditor;
using UnityEngine;

namespace HarryTools.PrefabLightmaps.Editor {
    /// <summary> One prefab to bake, with the lighting settings and environment scene to bake it with </summary>
    internal sealed class BakeRequest {
        // ==================== VARIABLES ===================
        public string PrefabPath;
        /// <summary> Null bakes with <see cref="DefaultLightingSettings.Create"/> </summary>
        public LightingSettings Settings;
        /// <summary> Scene copied as the bake environment. Null bakes in an empty scene </summary>
        public SceneAsset Environment;
    }
}
