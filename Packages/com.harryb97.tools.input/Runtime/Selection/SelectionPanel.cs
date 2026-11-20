using UnityEngine;
using UnityEngine.UI;

namespace HarryTools.InputTool {
    /// <summary> Marks a group of selectables. While a gamepad is in use, the newest enabled panel receives the selection: its last element, else its initial one </summary>
    [DisallowMultipleComponent]
    public sealed class SelectionPanel : MonoBehaviour {
        // ==================== VARIABLES ===================
        #region Public Variables
        /// <summary> Selected when the panel has no usable last element </summary>
        public Selectable Initial {
            get => initial;
            set => initial = value;
        }

        /// <summary> The last element of this panel the player hovered, clicked or selected </summary>
        public Selectable LastInteracted { get; internal set; }
        #endregion

        #region Private Variables
        [Tooltip("Selected when a gamepad is in use and the player has not used any element of this panel yet"), SerializeField]
        private Selectable initial;
        #endregion

        // ==================== METHODS ====================
        #region Unity Callbacks
        private void OnEnable() {
            SelectionKeeper.Register(this);
        }

        private void OnDisable() {
            SelectionKeeper.Unregister(this);
        }
        #endregion
    }
}
