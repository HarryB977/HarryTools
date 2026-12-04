using UnityEngine;

namespace HarryTools.PrefabLightmaps {
    /// <summary> Access to the scene lightmap array and bake mode, replaceable in tests </summary>
    internal interface ILightmapStore {
        /// <summary> Returns a copy of the current lightmap array </summary>
        LightmapData[] Read();
        void Write(LightmapData[] _maps);
        LightmapsMode Mode { get; set; }
    }
}
