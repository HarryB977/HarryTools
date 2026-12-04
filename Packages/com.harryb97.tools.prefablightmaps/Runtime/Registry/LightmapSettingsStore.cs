using UnityEngine;

namespace HarryTools.PrefabLightmaps {
    /// <summary> <see cref="ILightmapStore"/> backed by <see cref="LightmapSettings"/> </summary>
    internal sealed class LightmapSettingsStore : ILightmapStore {
        // ==================== METHODS ====================
        public LightmapData[] Read() {
            return LightmapSettings.lightmaps;
        }

        public void Write(LightmapData[] _maps) {
            LightmapSettings.lightmaps = _maps;
        }

        public LightmapsMode Mode {
            get => LightmapSettings.lightmapsMode;
            set => LightmapSettings.lightmapsMode = value;
        }
    }
}
