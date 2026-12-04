using System.Collections.Generic;
using HarryTools.DomainReload;
using UnityEditor;

namespace HarryTools.PrefabLightmaps.Editor {
    /// <summary> The outcome of baking one prefab. The last one of each prefab is kept in memory for the inspector </summary>
    internal sealed class BakeReport {
        // ==================== VARIABLES ===================
        #region Public Variables
        public string PrefabPath;
        public bool Succeeded;
        /// <summary> True when the bake was cancelled before it wrote anything </summary>
        public bool Cancelled;
        public readonly List<string> Warnings = new List<string>();
        /// <summary> Why the bake failed, or null </summary>
        public string Error;
        #endregion

        #region Private Variables
        [ClearOnReload(AssignNewInstance = true)] private static Dictionary<string, BakeReport> lastByGuid = new Dictionary<string, BakeReport>();
        #endregion

        // ==================== METHODS ====================
        /// <summary> The last report of the prefab with this GUID in this Editor session, or null </summary>
        public static BakeReport LastFor(string _prefabGuid) {
            if (string.IsNullOrEmpty(_prefabGuid)) return null;
            return lastByGuid.TryGetValue(_prefabGuid, out BakeReport _report) ? _report : null;
        }

        internal static void Store(BakeReport _report) {
            if (string.IsNullOrEmpty(_report.PrefabPath)) return;
            string _guid = AssetDatabase.AssetPathToGUID(_report.PrefabPath);
            if (!string.IsNullOrEmpty(_guid)) lastByGuid[_guid] = _report;
        }
    }
}
