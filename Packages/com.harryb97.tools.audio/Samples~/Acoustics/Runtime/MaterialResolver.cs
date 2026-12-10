using System.Collections.Generic;
using UnityEngine;

namespace HarryTools.Audio.Acoustics {
    /// <summary> Finds the acoustic material of a collider and caches it per collider. </summary>
    internal sealed class MaterialResolver {
        // ==================== VARIABLES ===================
        private readonly AcousticProfile profile;
        private readonly Dictionary<int, AcousticMaterial> cache = new Dictionary<int, AcousticMaterial>();

        // ==================== INITIALIZATION ===================
        public MaterialResolver(AcousticProfile _profile) {
            profile = _profile;
        }

        // ==================== PUBLIC API ===================
        /// <summary> AcousticSurface on the collider or a parent, then the mapped physics material, then the profile default. Takes a Collider or a Collider2D. </summary>
        public AcousticMaterial Resolve(Component _collider) {
            if (_collider == null) return profile.DefaultMaterial;

            int _id = _collider.GetInstanceID();
            if (cache.TryGetValue(_id, out AcousticMaterial _cached)) return _cached;

            AcousticMaterial _material = null;
            AcousticSurface _surface = _collider.GetComponentInParent<AcousticSurface>();
            if (_surface != null) _material = _surface.Material;

            if (_material == null) _material = FromColliderMaterial(_collider);
            if (_material == null) _material = profile.DefaultMaterial;

            cache[_id] = _material;
            return _material;
        }

        public void Forget(int _colliderInstanceId) {
            cache.Remove(_colliderInstanceId);
        }

        public void Clear() {
            cache.Clear();
        }

        // ==================== HELPERS ===================
        private AcousticMaterial FromColliderMaterial(Component _collider) {
            if (_collider is Collider _collider3D) return FromPhysicsMaterial(_collider3D.sharedMaterial);
#if HARRYTOOLS_ACOUSTICS_PHYSICS2D
            if (_collider is Collider2D _collider2D) {
                // A 2D collider without a material uses the one of its rigidbody.
                PhysicsMaterial2D _physics = _collider2D.sharedMaterial;
                if (_physics == null && _collider2D.attachedRigidbody != null) _physics = _collider2D.attachedRigidbody.sharedMaterial;
                return FromPhysicsMaterial2D(_physics);
            }
#endif
            return null;
        }

        private AcousticMaterial FromPhysicsMaterial(PhysicsMaterial _physics) {
            if (_physics == null || profile.PhysicsMaterials == null) return null;
            for (int i = 0; i < profile.PhysicsMaterials.Count; i++) {
                PhysicsMaterialMapping _mapping = profile.PhysicsMaterials[i];
                if (_mapping.Physics == _physics && _mapping.Acoustic != null) return _mapping.Acoustic;
            }
            return null;
        }

#if HARRYTOOLS_ACOUSTICS_PHYSICS2D
        private AcousticMaterial FromPhysicsMaterial2D(PhysicsMaterial2D _physics) {
            if (_physics == null || profile.PhysicsMaterials2D == null) return null;
            for (int i = 0; i < profile.PhysicsMaterials2D.Count; i++) {
                PhysicsMaterial2DMapping _mapping = profile.PhysicsMaterials2D[i];
                if (_mapping.Physics == _physics && _mapping.Acoustic != null) return _mapping.Acoustic;
            }
            return null;
        }
#endif
    }
}
