using UnityEngine;

namespace HarryTools.Audio.Acoustics {
    /// <summary> Physics engine that the acoustic simulation traces against. </summary>
    public enum AcousticGeometryMode {
        /// <summary> 3D physics colliders, in the whole world volume. </summary>
        Physics3D,
        /// <summary> 2D physics colliders, in the world XY plane with Z as depth. </summary>
        Physics2D
    }

    /// <summary>
    /// Maps world positions to simulation positions. The simulation treats its Y axis as vertical, so in planar mode
    /// world (x, y, z) becomes simulation (x, z, y): the world XY plane lies flat and the world depth is the height.
    /// Swapping two axes keeps every distance.
    /// </summary>
    internal readonly struct AcousticSpace {
        // ==================== VARIABLES ===================
        public static readonly AcousticSpace World3D = new AcousticSpace(false);
        public static readonly AcousticSpace Planar2D = new AcousticSpace(true);

        // ==================== PROPERTIES ===================
        public bool IsPlanar { get; }

        // ==================== INITIALIZATION ===================
        private AcousticSpace(bool _planar) {
            IsPlanar = _planar;
        }

        // ==================== PUBLIC API ===================
        public Vector3 ToSim(Vector3 _world) {
            return IsPlanar ? new Vector3(_world.x, _world.z, _world.y) : _world;
        }

        public Vector3 ToWorld(Vector3 _sim) {
            return IsPlanar ? new Vector3(_sim.x, _sim.z, _sim.y) : _sim;
        }

        public static AcousticSpace For(AcousticGeometryMode _mode) {
            return _mode == AcousticGeometryMode.Physics2D ? Planar2D : World3D;
        }
    }
}
