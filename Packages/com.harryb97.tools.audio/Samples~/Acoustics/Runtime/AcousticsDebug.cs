using UnityEngine;

namespace HarryTools.Audio.Acoustics {
    /// <summary> A surface that a voice's center ray crossed. </summary>
    internal struct DebugHit {
        public Vector3 Point;
        public AcousticMaterial Material;
    }

    /// <summary> Start point of an occlusion ray and whether it reached the listener. </summary>
    internal struct DebugRay {
        public Vector3 From;
        public bool Open;
    }

    /// <summary> What the module traced for one voice in its last finished batch. Positions are in simulation space. </summary>
    internal struct DebugVoice {
        public bool Valid;
        public Vector3 Source;
        public Vector3 Listener;
        public float Radius;
        public bool Blocked;
        public AcousticResult Result;
        public int HitCount;
        public DebugHit[] Hits;
        public int RayCount;
        public DebugRay[] Rays;
    }

    /// <summary> Scene view gizmos for the acoustic simulation. Drawn by <see cref="AcousticsBootstrap"/> when its debug toggle is on. Every position goes back to world space before it is drawn. </summary>
    internal static class AcousticsDebug {
        // ==================== VARIABLES ===================
        private static readonly Color Free = new Color(0.25f, 0.9f, 0.35f, 1f);
        private static readonly Color Blocked = new Color(0.95f, 0.25f, 0.2f, 1f);
        private static readonly Color Dry = new Color(0.2f, 0.85f, 0.95f, 1f);
        private static readonly Color Wet = new Color(0.95f, 0.25f, 0.85f, 1f);
        private static readonly Color Hit = new Color(1f, 0.85f, 0.2f, 1f);
        private static readonly Color ProbeColor = new Color(0.55f, 0.7f, 1f, 0.55f);
        private static readonly Color Link = new Color(0.55f, 0.7f, 1f, 0.12f);
        private static readonly Color Route = new Color(1f, 0.6f, 0.1f, 1f);
        private static readonly Color Heard = new Color(1f, 0.2f, 0.9f, 1f);

        // ==================== DRAWING ===================
        internal static void Draw(PropagationModule _module) {
            if (_module == null) return;

            AcousticSpace _space = _module.Space;
            DebugVoice[] _voices = _module.DebugVoices;
            Color _previous = Gizmos.color;
            for (int i = 0; i < _voices.Length; i++) {
                if (_voices[i].Valid && _module.IsLive(i)) DrawVoice(_voices[i], _space);
            }
            DrawProbes(_module.Field, _space);
            for (int i = 0; i < _voices.Length; i++) {
                if (_voices[i].Valid) DrawPath(_module, i, _space);
            }
            Gizmos.color = _previous;
        }

        /// <summary> Draws the room cell of each sound, the sphere of its mean free path and a color that goes from dry (cyan) to wet (magenta). </summary>
        internal static void DrawRoom(RoomModule _room) {
            if (_room == null) return;

            AcousticSpace _space = _room.Space;
            Color _previous = Gizmos.color;
            for (int s = 0; s < _room.SlotCount; s++) {
                if (!_room.TryGetDebug(s, out Vector3 _simSource, out Vector3 _simCenter, out RoomEstimate _estimate, out AcousticReverb _reverb)) continue;
                Vector3 _source = _space.ToWorld(_simSource);
                Vector3 _cellCenter = _space.ToWorld(_simCenter);

                Gizmos.color = Color.Lerp(Dry, Wet, Mathf.Clamp01(_reverb.Wet));
                Gizmos.DrawWireCube(_cellCenter, Vector3.one * _room.CellSize);
                Gizmos.DrawWireSphere(_source, _estimate.MeanFreePath);
#if UNITY_EDITOR
                string _text = "decay " + _reverb.DecayTime.ToString("0.00") + " s\nwet " + _reverb.Wet.ToString("0.00") + "\nfree path " + _estimate.MeanFreePath.ToString("0.0") + " m";
                UnityEditor.Handles.Label(_source + Vector3.down * 0.4f, _text);
#endif
            }
            Gizmos.color = _previous;
        }

        /// <summary> Draws the probes as dots and their open connections faintly. Skips blocked and unknown connections. </summary>
        private static void DrawProbes(ProbeField _field, AcousticSpace _space) {
            if (_field == null) return;

            ProbeGraph _graph = _field.Graph;
            for (int p = 0; p < _graph.Capacity; p++) {
                if (!_graph.IsAlive(p)) continue;

                Vector3 _at = _space.ToWorld(_field.PositionOf(p));
                Gizmos.color = ProbeColor;
                Gizmos.DrawSphere(_at, 0.04f);
                Gizmos.color = Link;
                for (int d = 0; d < ProbeGraph.EdgesPerProbe; d++) {
                    int _next = _graph.Neighbor(p, d);
                    if (_next < 0 || _graph.GetEdge(p, d) != EdgeState.Open) continue;
                    Gizmos.DrawLine(_at, _space.ToWorld(_field.PositionOf(_next)));
                }
            }
        }

        /// <summary> Draws the path of a voice in orange from the source's corner to the listener, its anchor and the position it is heard from. </summary>
        private static void DrawPath(PropagationModule _module, int _slot, AcousticSpace _space) {
            if (!_module.TryGetPathDebug(_slot, out Vector3 _simAnchor, out Vector3 _simPerceived, out bool _hasPerceived, out int _walkCount)) return;
            Vector3 _anchor = _space.ToWorld(_simAnchor);
            Vector3 _perceived = _space.ToWorld(_simPerceived);

            Gizmos.color = Route;
            bool _hasLast = false;
            Vector3 _last = default;
            for (int i = 0; i < _walkCount; i++) {
                if (!_module.TryGetWalkPoint(_slot, i, out Vector3 _simPoint)) {
                    _hasLast = false;
                    continue;
                }
                Vector3 _point = _space.ToWorld(_simPoint);
                if (_hasLast) Gizmos.DrawLine(_last, _point);
                _last = _point;
                _hasLast = true;
            }

            Gizmos.DrawWireSphere(_anchor, 0.15f);
            if (!_hasPerceived) return;

            Gizmos.color = Heard;
            Gizmos.DrawSphere(_perceived, 0.12f);
#if UNITY_EDITOR
            UnityEditor.Handles.Label(_perceived + Vector3.up * 0.25f, "heard from here");
#endif
        }

        private static void DrawVoice(in DebugVoice _voice, AcousticSpace _space) {
            Vector3 _source = _space.ToWorld(_voice.Source);
            Vector3 _listener = _space.ToWorld(_voice.Listener);
            Gizmos.color = _voice.Blocked ? Blocked : Free;
            Gizmos.DrawLine(_source, _listener);
            Gizmos.DrawWireSphere(_source, _voice.Radius);

            Vector3 _rayTarget = _listener;
            if (_space.IsPlanar) {
                Vector3 _flat = _voice.Listener;
                _flat.y = 0f;
                _rayTarget = _space.ToWorld(_flat);
            }
            for (int i = 0; i < _voice.RayCount; i++) {
                Gizmos.color = _voice.Rays[i].Open ? Free : Blocked;
                Gizmos.DrawLine(_space.ToWorld(_voice.Rays[i].From), _rayTarget);
            }

            Gizmos.color = Hit;
            for (int i = 0; i < _voice.HitCount; i++) {
                Vector3 _point = _space.ToWorld(_voice.Hits[i].Point);
                Gizmos.DrawSphere(_point, 0.08f);
#if UNITY_EDITOR
                string _name = _voice.Hits[i].Material != null ? _voice.Hits[i].Material.name : "no material";
                UnityEditor.Handles.Label(_point + Vector3.up * 0.2f, _name);
#endif
            }

#if UNITY_EDITOR
            AcousticResult _result = _voice.Result;
            string _text = "volume " + _result.VolumeMultiplier.ToString("0.00") + "\nlow-pass " + _result.LowPassCutoff.ToString("0") + " Hz\nhigh-pass " + _result.HighPassCutoff.ToString("0") + " Hz";
            UnityEditor.Handles.Label(_source + Vector3.up * (_voice.Radius + 0.4f), _text);
#endif
        }
    }
}
