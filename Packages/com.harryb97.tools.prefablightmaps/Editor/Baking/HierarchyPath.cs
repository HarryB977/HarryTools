using System;
using UnityEngine;

namespace HarryTools.PrefabLightmaps.Editor {
    /// <summary>
    /// Locates a component relative to a root: the sibling indices from the root down to the component's GameObject,
    /// plus the component's index among the components of its type on that GameObject.
    /// Two paths are equal when they hold the same indices.
    /// </summary>
    internal readonly struct HierarchyPath : IEquatable<HierarchyPath> {
        // ==================== VARIABLES ===================
        private readonly int[] siblingIndices;
        private readonly int componentIndex;

        // ==================== CONSTRUCTORS ====================
        private HierarchyPath(int[] _siblingIndices, int _componentIndex) {
            siblingIndices = _siblingIndices;
            componentIndex = _componentIndex;
        }

        // ==================== METHODS ====================
        #region Build And Resolve
        /// <summary> Builds the path of <paramref name="_target"/> relative to <paramref name="_root"/>. The target must be at or below the root </summary>
        public static HierarchyPath Of(Transform _root, Component _target) {
            int _depth = 0;
            for (Transform _t = _target.transform; _t != _root; _t = _t.parent) {
                if (_t == null) throw new ArgumentException("The target is not under the root.", nameof(_target));
                _depth++;
            }

            int[] _indices = new int[_depth];
            Transform _current = _target.transform;
            for (int i = _depth - 1; i >= 0; i--) {
                _indices[i] = _current.GetSiblingIndex();
                _current = _current.parent;
            }

            Component[] _sameType = _target.GetComponents(_target.GetType());
            return new HierarchyPath(_indices, Array.IndexOf(_sameType, _target));
        }

        /// <summary> Finds the component of <paramref name="_type"/> this path points to under <paramref name="_root"/>. Returns null when any step does not exist </summary>
        public Component Resolve(Transform _root, Type _type) {
            Transform _current = _root;
            int[] _indices = siblingIndices ?? Array.Empty<int>();
            for (int i = 0; i < _indices.Length; i++) {
                if (_indices[i] < 0 || _indices[i] >= _current.childCount) return null;
                _current = _current.GetChild(_indices[i]);
            }

            Component[] _components = _current.GetComponents(_type);
            if (componentIndex < 0 || componentIndex >= _components.Length) return null;
            return _components[componentIndex];
        }
        #endregion

        #region Equality
        public bool Equals(HierarchyPath _other) {
            if (componentIndex != _other.componentIndex) return false;
            int[] _a = siblingIndices ?? Array.Empty<int>();
            int[] _b = _other.siblingIndices ?? Array.Empty<int>();
            if (_a.Length != _b.Length) return false;
            for (int i = 0; i < _a.Length; i++) {
                if (_a[i] != _b[i]) return false;
            }
            return true;
        }

        public override bool Equals(object _obj) => _obj is HierarchyPath _other && Equals(_other);

        public override int GetHashCode() {
            int _hash = componentIndex;
            int[] _indices = siblingIndices ?? Array.Empty<int>();
            for (int i = 0; i < _indices.Length; i++) _hash = unchecked(_hash * 31 + _indices[i] + 1);
            return _hash;
        }

        public override string ToString() => "[" + string.Join("/", siblingIndices ?? Array.Empty<int>()) + "]#" + componentIndex;

        public static bool operator ==(HierarchyPath _a, HierarchyPath _b) => _a.Equals(_b);

        public static bool operator !=(HierarchyPath _a, HierarchyPath _b) => !_a.Equals(_b);
        #endregion
    }
}
