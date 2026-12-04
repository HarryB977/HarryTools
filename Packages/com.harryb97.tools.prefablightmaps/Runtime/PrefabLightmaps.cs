using System.Collections.Generic;
using HarryTools.DomainReload;
using Unity.Profiling;
using UnityEngine;
using Logger = HarryTools.LoggerTool.Logger;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace HarryTools.PrefabLightmaps {
    /// <summary>
    /// Carries the lightmaps baked for a prefab and applies them to the scene when the instance is enabled.
    /// Lightmap entries are shared between instances and released with the last one.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PrefabLightmaps : MonoBehaviour {
        // ==================== VARIABLES ===================
        #region Serialized Variables
        [SerializeField] private PrefabLightmapsBake bake;
        [Tooltip("Applies the baked lightmaps when the component is enabled")]
        [SerializeField] private bool applyOnEnable = true;
#if UNITY_EDITOR
        [SerializeField] private LightingSettings lightingSettings;
        [SerializeField] private SceneAsset bakeEnvironment;
#endif
        #endregion

        #region Private Variables
        private const string Category = "PrefabLightmaps";

        private static readonly ProfilerMarker applyMarker = new ProfilerMarker("PrefabLightmaps.Apply");
        private static readonly ProfilerMarker releaseMarker = new ProfilerMarker("PrefabLightmaps.Release");

        [ClearOnReload(AssignNewInstance = true)] private static HashSet<PrefabLightmaps> appliedInstances = new HashSet<PrefabLightmaps>();

        private int[] globalIndices;
        private bool isApplied;
        private bool warnedMissing;
        #endregion

        // ==================== PROPERTIES ===================
        public bool IsApplied => isApplied;

        public bool HasBakeData => bake != null && !bake.IsEmpty;

        internal PrefabLightmapsBake Bake {
            get => bake;
            set => bake = value;
        }

        // ==================== UNITY CALLBACKS ====================
        private void OnEnable() {
            if (applyOnEnable) Apply();
        }

        private void OnDestroy() {
            Release();
        }

        // ==================== METHODS ====================
        #region Public API
        /// <summary> Adds the baked lightmaps to the scene and points the renderers and lights at them. Does nothing when already applied </summary>
        public void Apply() {
            if (isApplied || !HasBakeData) return;

            using (applyMarker.Auto()) {
                BakedLightmap[] _maps = bake.lightmaps;
                if (globalIndices == null || globalIndices.Length != _maps.Length) globalIndices = new int[_maps.Length];

                if (!LightmapRegistry.TryAcquire(_maps, globalIndices, out bool _arrayWasEmpty)) {
                    if (!warnedMissing) {
                        warnedMissing = true;
                        Logger.LogWarning(Category, $"'{name}' has baked lightmaps whose textures are missing, nothing was applied.");
                    }
                    return;
                }

                isApplied = true;
                AssignRenderers();

                BakedLight[] _lights = bake.lights;
                for (int i = 0; i < _lights.Length; i++) {
                    BakedLight _baked = _lights[i];
                    if (_baked.light == null) continue;

                    _baked.light.bakingOutput = new LightBakingOutput {
                        isBaked = true,
                        lightmapBakeType = _baked.bakeType,
                        mixedLightingMode = _baked.mixedMode,
                        occlusionMaskChannel = _baked.occlusionMaskChannel,
                        probeOcclusionLightIndex = _baked.probeOcclusionLightIndex
                    };
                }

                // Keyed by the bake's first texture, which every instance shares, so the mismatch warning is not repeated per instance
                LightmapRegistry.ApplyMode(bake.mode, _arrayWasEmpty, _maps[0].color.GetInstanceID());
                Register();
            }
        }

        /// <summary> Gives back the lightmap entries this instance holds. Does nothing when not applied </summary>
        public void Release() {
            if (!isApplied) return;

            using (releaseMarker.Auto()) {
                isApplied = false;
                Unregister();
                LightmapRegistry.Release(bake.lightmaps);
            }
        }
        #endregion

        #region Internal
        private void AssignRenderers() {
            BakedRenderer[] _renderers = bake.renderers;
            for (int i = 0; i < _renderers.Length; i++) {
                BakedRenderer _baked = _renderers[i];
                if (_baked.renderer == null) continue;

                _baked.renderer.lightmapIndex = globalIndices[_baked.lightmap];
                _baked.renderer.lightmapScaleOffset = _baked.scaleOffset;
            }
        }

        /// <summary> Re-reads the global indices after the scene array changed. Counts are not touched </summary>
        private void Reapply() {
            if (!isApplied) return;
            if (!LightmapRegistry.TryResolve(bake.lightmaps, globalIndices)) return;
            AssignRenderers();
        }
        #endregion

        #region Instance Tracking
        private void Register() {
            if (!appliedInstances.Add(this)) return;
            if (appliedInstances.Count == 1) LightmapRegistry.Invalidated += OnRegistryInvalidated;
        }

        private void Unregister() {
            if (!appliedInstances.Remove(this)) return;
            if (appliedInstances.Count == 0) LightmapRegistry.Invalidated -= OnRegistryInvalidated;
        }

        private static void OnRegistryInvalidated() {
            foreach (PrefabLightmaps _instance in appliedInstances) _instance.Reapply();
        }
        #endregion
    }
}
