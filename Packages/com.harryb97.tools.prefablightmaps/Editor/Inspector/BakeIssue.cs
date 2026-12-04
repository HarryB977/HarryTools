using UnityEngine;

namespace HarryTools.PrefabLightmaps.Editor {
    internal enum BakeIssueKind {
        NotInPrefab,
        NoBake,
        Outdated,
        MissingTextures,
        MissingLightmapUVs,
        NoContributeGI,
        BatchingStatic
    }

    /// <summary> A problem found on a <see cref="PrefabLightmaps"/>. <see cref="Context"/> is the offending object </summary>
    internal readonly struct BakeIssue {
        // ==================== VARIABLES ===================
        public readonly BakeIssueKind Kind;
        public readonly string Message;
        public readonly Object Context;

        // ==================== CONSTRUCTORS ===================
        public BakeIssue(BakeIssueKind _kind, string _message, Object _context) {
            Kind = _kind;
            Message = _message;
            Context = _context;
        }
    }
}
