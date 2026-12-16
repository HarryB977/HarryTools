using UnityEngine;
using UnityEngine.EventSystems;

namespace HarryTools.Dialogue {
    /// <summary> Added to each button of a <see cref="ChoiceView"/>. Pointing at the button, or reaching it with the UI navigation, selects its option </summary>
    [AddComponentMenu("")]
    internal sealed class ChoiceOptionButton : MonoBehaviour, IPointerEnterHandler, ISelectHandler {
        // ==================== VARIABLES ===================
        internal ChoiceView View;
        internal int Index;

        // ==================== METHODS ====================
        public void OnPointerEnter(PointerEventData _event) => View.SelectOption(Index);

        public void OnSelect(BaseEventData _event) => View.SelectOption(Index);
    }
}
