#if HARRYTOOLS_ACOUSTICS_PHYSICS2D
using System;
using System.Collections.Generic;
using UnityEngine;

namespace HarryTools.Audio.Acoustics {
    /// <summary>
    /// Acoustic geometry backed by 2D physics. Rays and hits are in simulation space (<see cref="AcousticSpace.Planar2D"/>).
    /// Each ray is projected onto the world XY plane and traced on the main thread when scheduled. Its hits are reported on a later frame,
    /// with distances along the full simulation segment.
    /// </summary>
    internal sealed class PhysicsGeometry2D : IAcousticGeometry {
        // ==================== VARIABLES ===================
        private const int MinSweepCount = 64;
        private const float MinPlanarLength = 1e-5f;

        private static readonly AcousticSpace Space = AcousticSpace.Planar2D;

        private readonly Dictionary<int, Batch> active = new Dictionary<int, Batch>();
        private readonly Stack<Batch> free = new Stack<Batch>();
        private readonly Dictionary<int, Collider2D> colliders = new Dictionary<int, Collider2D>();
        private readonly List<int> destroyedIds = new List<int>();

        private RaycastHit2D[] buffer = Array.Empty<RaycastHit2D>();
        private ContactFilter2D filter;
        private MaterialResolver resolver;
        private int nextBatchId = 1;
        private int nextSweepCount = MinSweepCount;
        private bool disposed;

        // ==================== PROPERTIES ===================
        internal int AllocatedBatches => active.Count + free.Count;
        internal int CachedColliderCount => colliders.Count;

        // ==================== INITIALIZATION ===================
        public PhysicsGeometry2D() {
            filter = MakeFilter(Physics2D.DefaultRaycastLayers);
        }

        // ==================== PUBLIC API ===================
        public void Configure(AcousticProfile _profile) {
            resolver = _profile != null ? new MaterialResolver(_profile) : null;
            filter = MakeFilter(_profile != null ? (int)_profile.Geometry : Physics2D.DefaultRaycastLayers);
        }

        /// <summary> Traces the rays now, on the main thread. Their hits become available on the next frame. </summary>
        public int Schedule(ReadOnlySpan<AcousticRay> _rays, int _maxHits) {
            if (disposed) throw new ObjectDisposedException(nameof(PhysicsGeometry2D));

            Batch _batch = free.Count > 0 ? free.Pop() : new Batch();
            _batch.Begin(_rays.Length, Mathf.Max(0, _maxHits));

            if (_batch.MaxHits > 0) {
                // One extra slot for a hit that is dropped because the ray starts inside its collider.
                if (buffer.Length < _batch.MaxHits + 1) buffer = new RaycastHit2D[_batch.MaxHits + 1];
                for (int i = 0; i < _rays.Length; i++) _batch.HitCounts[i] = Trace(_rays[i], _batch.HitBuffer, i * _batch.MaxHits, _batch.MaxHits);
            }

            int _id = nextBatchId++;
            active.Add(_id, _batch);
            return _id;
        }

        public bool TryGetResults(int _batch, out ReadOnlySpan<AcousticHit> _hits, out ReadOnlySpan<int> _hitCounts) {
            _hits = default;
            _hitCounts = default;
            if (!active.TryGetValue(_batch, out Batch _rayBatch) || !_rayBatch.IsReady) return false;

            SweepIfDue();
            _hits = _rayBatch.Hits;
            _hitCounts = _rayBatch.Counts;
            return true;
        }

        public void Release(int _batch) {
            if (active.Remove(_batch, out Batch _rayBatch)) free.Push(_rayBatch);
        }

        public AcousticMaterial MaterialOf(int _colliderId) {
            if (resolver == null) return null;
            if (colliders.TryGetValue(_colliderId, out Collider2D _collider)) {
                if (_collider != null) return resolver.Resolve(_collider);
                Forget(_colliderId);
            }
            return resolver.Resolve(null);
        }

        /// <summary> True when the point, projected onto the plane, is inside the collider. Always false for edges and outlines without an edge radius, which have no inside. </summary>
        public bool ContainsPoint(int _colliderId, Vector3 _point) {
            if (!TryGetLiveCollider(_colliderId, out Collider2D _collider)) return false;
            return Contains(_collider, Space.ToWorld(_point));
        }

        /// <summary> Bounds of the collider in simulation space. </summary>
        public bool TryGetColliderBounds(int _colliderId, out Bounds _bounds) {
            _bounds = default;
            if (!TryGetLiveCollider(_colliderId, out Collider2D _collider)) return false;
            Bounds _world = _collider.bounds;
            _bounds = new Bounds(Space.ToSim(_world.center), Space.ToSim(_world.size));
            return true;
        }

        public void Dispose() {
            if (disposed) return;
            disposed = true;

            active.Clear();
            free.Clear();
            colliders.Clear();
            buffer = Array.Empty<RaycastHit2D>();
            resolver = null;
        }

        // ==================== HELPERS ===================
        private static ContactFilter2D MakeFilter(int _layerMask) {
            ContactFilter2D _filter = new ContactFilter2D { useTriggers = false };
            _filter.SetLayerMask(_layerMask);
            return _filter;
        }

        // Writes the hits of one ray at _start, nearest first, and returns how many there are.
        private int Trace(in AcousticRay _ray, AcousticHit[] _hits, int _start, int _maxHits) {
            Vector2 _origin = Space.ToWorld(_ray.From);
            Vector2 _planar = (Vector2)Space.ToWorld(_ray.To) - _origin;
            float _planarLength = _planar.magnitude;
            float _length = (_ray.To - _ray.From).magnitude;
            // The negated comparisons also catch NaN.
            if (!(_planarLength >= MinPlanarLength) || !(_length < float.PositiveInfinity)) return 0;

            Vector2 _direction = _planar / _planarLength;
            while (true) {
                int _found = Physics2D.Raycast(_origin, _direction, filter, buffer, _planarLength);
                int _count = 0;
                bool _dropped = false;
                for (int i = 0; i < _found && _count < _maxHits; i++) {
                    RaycastHit2D _result = buffer[i];
                    Collider2D _collider = _result.collider;
                    if (_collider == null) continue;
                    // A ray that starts inside a solid collider does not see that collider, as in 3D.
                    if (_result.fraction == 0f && Contains(_collider, _origin)) {
                        _dropped = true;
                        continue;
                    }

                    float _t = Mathf.Clamp01(_result.distance / _planarLength);
                    int _id = _collider.GetInstanceID();
                    _hits[_start + _count] = new AcousticHit { Distance = _t * _length, Point = Vector3.Lerp(_ray.From, _ray.To, _t), ColliderId = _id };
                    _count++;
                    colliders.TryAdd(_id, _collider);
                }

                // The query lists the colliders around the origin first and cuts the list at the buffer length,
                // so with several of them the hits beyond may not fit. A larger buffer is kept for later rays.
                if (_found < buffer.Length || !_dropped || _count >= _maxHits) {
                    RayBatch.SortByDistance(_hits, _start, _count);
                    return _count;
                }
                buffer = new RaycastHit2D[buffer.Length * 2];
            }
        }

        // Edges and outline composites without a radius have no inside, but OverlapPoint is true on the line itself.
        private static bool Contains(Collider2D _collider, Vector2 _worldPoint) {
            if (_collider is EdgeCollider2D _edge && _edge.edgeRadius <= 0f) return false;
            if (_collider is CompositeCollider2D _composite && _composite.geometryType == CompositeCollider2D.GeometryType.Outlines && _composite.edgeRadius <= 0f) return false;
            return _collider.OverlapPoint(_worldPoint);
        }

        private bool TryGetLiveCollider(int _colliderId, out Collider2D _collider) {
            if (!colliders.TryGetValue(_colliderId, out _collider) || _collider == null) return false;
            return _collider.enabled && _collider.gameObject.activeInHierarchy;
        }

        private void Forget(int _colliderId) {
            colliders.Remove(_colliderId);
            resolver?.Forget(_colliderId);
        }

        // A collider destroyed after its last hit is never asked about again, so MaterialOf alone would keep it forever.
        private void SweepIfDue() {
            if (colliders.Count < nextSweepCount) return;

            destroyedIds.Clear();
            foreach (KeyValuePair<int, Collider2D> _entry in colliders) {
                if (_entry.Value == null) destroyedIds.Add(_entry.Key);
            }
            for (int i = 0; i < destroyedIds.Count; i++) Forget(destroyedIds[i]);
            nextSweepCount = Mathf.Max(MinSweepCount, colliders.Count * 2);
        }

        // ==================== BATCH ===================
        /// <summary> Reusable hit storage of one batch. </summary>
        private sealed class Batch {
            private AcousticHit[] hits = Array.Empty<AcousticHit>();
            private int[] hitCounts = Array.Empty<int>();
            private int rayCount;
            private int scheduledFrame;

            public int MaxHits { get; private set; }
            public bool IsReady => Time.frameCount > scheduledFrame;
            public AcousticHit[] HitBuffer => hits;
            public int[] HitCounts => hitCounts;
            public ReadOnlySpan<AcousticHit> Hits => new ReadOnlySpan<AcousticHit>(hits, 0, rayCount * MaxHits);
            public ReadOnlySpan<int> Counts => new ReadOnlySpan<int>(hitCounts, 0, rayCount);

            public void Begin(int _rayCount, int _maxHits) {
                rayCount = _rayCount;
                MaxHits = _maxHits;
                scheduledFrame = Time.frameCount;

                int _hitCapacity = rayCount * MaxHits;
                if (hitCounts.Length < rayCount) hitCounts = new int[Mathf.Max(rayCount, hitCounts.Length * 2)];
                if (hits.Length < _hitCapacity) hits = new AcousticHit[Mathf.Max(_hitCapacity, hits.Length * 2)];
                Array.Clear(hitCounts, 0, rayCount);
            }
        }
    }
}
#endif
