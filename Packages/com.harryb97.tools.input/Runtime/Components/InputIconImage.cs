using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace HarryTools.InputTool {
    /// <summary> Shows the icon of an action on an Image, following the device in use and the bindings </summary>
    [RequireComponent(typeof(Image))]
    [AddComponentMenu("HarryTools/Input/Input Icon Image")]
    public sealed class InputIconImage : MonoBehaviour {
        // ==================== VARIABLES ===================
        #region Public Variables
        public InputActionReference action {
            get => actionReference;
            set {
                actionReference = value;
                if (isActiveAndEnabled) Refresh();
            }
        }

        /// <summary> Part of a composite binding. Empty for the whole binding </summary>
        public string part {
            get => partName;
            set {
                partName = value;
                if (isActiveAndEnabled) Refresh();
            }
        }
        #endregion

        #region Private Variables
        [Tooltip("Action whose icon is shown"), SerializeField]
        private InputActionReference actionReference;

        [Tooltip("Part of a composite binding. Empty for the whole binding"), SerializeField]
        private string partName;

        private Image image;
        private Action onChanged;
        private InputIcons subscribedTo;
        private bool hiddenByRefresh;
        #endregion

        // ==================== UNITY ====================
        #region Unity
        private void OnEnable() {
            if (onChanged == null) onChanged = Refresh;
            subscribedTo = GameInput.Icons;
            subscribedTo.Changed += onChanged;
            Refresh();
        }

        private void OnDisable() {
            if (subscribedTo != null) subscribedTo.Changed -= onChanged;
            subscribedTo = null;
        }
        #endregion

        // ==================== METHODS ====================
        #region Public Methods
        /// <summary> Sets the Image sprite from the current binding and device </summary>
        public void Refresh() {
            if (actionReference == null) return;
            if (image == null) image = GetComponent<Image>();

            InputAction _action = GameInput.Resolve(actionReference);
            Sprite _sprite = GameInput.Icons.GetSprite(_action, string.IsNullOrEmpty(partName) ? null : partName);
            if (_sprite != null) {
                image.sprite = _sprite;
                if (hiddenByRefresh) {
                    image.enabled = true;
                    hiddenByRefresh = false;
                }
            } else {
                image.sprite = null;
                image.enabled = false;
                hiddenByRefresh = true;
            }
        }
        #endregion
    }
}
