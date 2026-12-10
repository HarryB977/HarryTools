using System;
using System.Collections.Generic;
using UnityEngine;

namespace HarryTools.Audio.Acoustics {
    /// <summary> Links a Unity physics material to an acoustic material. </summary>
    [Serializable]
    public struct PhysicsMaterialMapping {
        public PhysicsMaterial Physics;
        public AcousticMaterial Acoustic;
    }

#if HARRYTOOLS_ACOUSTICS_PHYSICS2D
    /// <summary> Links a Unity 2D physics material to an acoustic material. </summary>
    [Serializable]
    public struct PhysicsMaterial2DMapping {
        public PhysicsMaterial2D Physics;
        public AcousticMaterial Acoustic;
    }
#endif

    /// <summary> Profile to use on one platform instead of the base profile. </summary>
    [Serializable]
    public struct PlatformProfile {
        public RuntimePlatform Platform;
        public AcousticProfile Profile;
    }

    /// <summary> Quality and tuning settings of the acoustic simulation. </summary>
    [CreateAssetMenu(menuName = "HarryTools/Audio/Acoustics/Profile")]
    public sealed class AcousticProfile : ScriptableObject {
        // ==================== VARIABLES ===================
        [Header("Features")]
        [Tooltip("Muffle sounds whose line to the listener is blocked.")]
        public bool Occlusion = true;
        [Tooltip("Let part of the sound through thin or light surfaces.")]
        public bool Transmission = true;
        [Tooltip("Dull distant sounds as they travel through air.")]
        public bool AirAbsorption = true;

        [Header("Quality")]
        [Tooltip("Points on the source sphere traced to the listener, besides the center.")]
        public int OcclusionRays = 8;
        [Tooltip("Seconds between evaluations of one voice.")]
        public float UpdateInterval = 0.1f;
        [Tooltip("Maximum surfaces counted along one ray.")]
        public int MaxHitsPerRay = 8;
        [Tooltip("Rays launched per frame across all voices.")]
        public int RayBudgetPerFrame = 256;
        [Tooltip("Milliseconds of main thread time per frame. Voices left over wait for the next frame.")]
        public float MainThreadBudgetMs = 0.5f;

        [Tooltip("Longest wall thickness in meters counted for transmission. Stops one mesh that forms several walls from measuring everything between them.")]
        [Min(0.01f)]
        public float MaxWallThickness = 0.6f;

        [Header("Geometry")]
        [Tooltip("Physics engine traced for sound. Physics2D traces 2D colliders in the world XY plane and needs the Physics 2D module.")]
        public AcousticGeometryMode Space = AcousticGeometryMode.Physics3D;
        [Tooltip("Layers that block sound. Triggers never count.")]
        public LayerMask Geometry = ~(1 << 2);
        [Tooltip("Material for colliders with no AcousticSurface and no mapped physics material.")]
        public AcousticMaterial DefaultMaterial;
        [Tooltip("Acoustic material per physics material, used when a collider has no AcousticSurface.")]
        public List<PhysicsMaterialMapping> PhysicsMaterials = new List<PhysicsMaterialMapping>();
#if HARRYTOOLS_ACOUSTICS_PHYSICS2D
        [Tooltip("Acoustic material per 2D physics material, used when a 2D collider has no AcousticSurface.")]
        public List<PhysicsMaterial2DMapping> PhysicsMaterials2D = new List<PhysicsMaterial2DMapping>();
#endif

        [Header("Output")]
        [Tooltip("Volume floor in dB for a fully blocked sound.")]
        public float FloorDb = -30f;
        [Tooltip("Lowest low-pass cutoff in Hz.")]
        public float MinLowPass = 1000f;
        [Tooltip("Highest high-pass cutoff in Hz.")]
        public float MaxHighPass = 500f;
        [Tooltip("High band loss per meter of air, in dB.")]
        public float AirHighDbPerMeter = 0.02f;
        [Tooltip("Mid band loss per meter of air, in dB.")]
        public float AirMidDbPerMeter = 0.004f;

        [Header("Reverb")]
        [Tooltip("Estimate the room around each sound and give it matching reverb.")]
        public bool Reverb = true;
        [Tooltip("Rays stored per room cell.")]
        public int RoomRays = 32;
        [Tooltip("New rays traced per cell on each update.")]
        public int RoomRaysPerUpdate = 8;
        [Tooltip("Rays that travel farther than this count as escaping the room.")]
        public float RoomMaxDistance = 30f;
        [Tooltip("Size in meters of a cell that shares one room estimate.")]
        public float RoomCellSize = 2f;
        [Tooltip("Overall reverb amount. Multiplies each source's reverb send.")]
        public float ReverbWet = 1f;

        [Header("Pathing")]
        [Tooltip("Let blocked sounds reach the listener around obstacles, through doors and openings.")]
        public bool Pathing = true;
        [Tooltip("Horizontal radius in meters of the probe region around the listener.")]
        public float ProbeRadius = 32f;
        [Tooltip("Distance in meters between probes.")]
        public float ProbeSpacing = 1.5f;
        [Tooltip("Meters above and below the listener covered by probes. Ignored with Space = Physics2D, where probes lie in one layer on the plane.")]
        public float ProbeVerticalExtent = 6f;
        [Tooltip("Maximum number of probes. Far probes are dropped first.")]
        public int MaxProbes = 4096;
        [Tooltip("Rays per frame the path search may use.")]
        public int PathRaysPerFrame = 96;
        [Tooltip("Open fraction of the direct line from which a sound no longer uses a path.")]
        public float PathMaxOpen = 0.75f;
        [Tooltip("Mid band loss per meter of detour, in dB.")]
        public float PathMidDbPerMeter = 0.03f;
        [Tooltip("High band loss per meter of detour, in dB.")]
        public float PathHighDbPerMeter = 0.12f;

        [Header("Platforms")]
        [Tooltip("Profiles that replace this one on specific platforms.")]
        public List<PlatformProfile> PlatformOverrides = new List<PlatformProfile>();

        // ==================== PUBLIC API ===================
        /// <summary> Returns the first override for <paramref name="_platform"/>, or this profile. </summary>
        public AcousticProfile Resolve(RuntimePlatform _platform) {
            if (PlatformOverrides == null) return this;
            for (int i = 0; i < PlatformOverrides.Count; i++) {
                PlatformProfile _entry = PlatformOverrides[i];
                if (_entry.Platform == _platform && _entry.Profile != null) return _entry.Profile;
            }
            return this;
        }
    }
}
