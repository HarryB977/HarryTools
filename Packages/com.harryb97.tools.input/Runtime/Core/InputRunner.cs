using System;
using HarryTools.DomainReload;
using UnityEngine;

namespace HarryTools.InputTool {
    /// <summary> Hidden per-frame driver created on demand. Other pieces subscribe to <see cref="Ticked"/> instead of owning a component </summary>
    internal sealed class InputRunner : MonoBehaviour {
        // ==================== VARIABLES ===================
        #region Variables
        [ClearOnReload] private static InputRunner instance;

        /// <summary> Raised once per frame from Update </summary>
        internal event Action Ticked;

        /// <summary> The live runner, or null before <see cref="Ensure"/> ran or outside Play mode </summary>
        internal static InputRunner Instance => instance;
        #endregion

        // ==================== METHODS ====================
        #region Methods
        /// <summary> Returns the runner, creating it when needed. Null outside Play mode </summary>
        internal static InputRunner Ensure() {
            if (!Application.isPlaying) return null;
            if (instance != null) return instance;

            GameObject _go = new GameObject("HarryTools Input Runner") { hideFlags = HideFlags.HideInHierarchy };
            DontDestroyOnLoad(_go);
            instance = _go.AddComponent<InputRunner>();
            return instance;
        }
        #endregion

        #region Unity Callbacks
        private void Update() {
            Ticked?.Invoke();
        }

        private void OnDestroy() {
            if (instance == this) instance = null;
        }
        #endregion
    }
}
