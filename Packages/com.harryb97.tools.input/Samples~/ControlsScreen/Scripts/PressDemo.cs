using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
#if HARRYTOOLS_INPUT_SAMPLE_TEXTEFFECTS
using HarryTools.TextEffects;
#endif

namespace HarryTools.InputTool.Samples {
    /// <summary> Shows the three kinds of press: hold (bar), mash (bar) and timed (ring), each restarting a moment after it ends </summary>
    public sealed class PressDemo : MonoBehaviour {
        // ==================== VARIABLES ===================
        #region Private Variables
        [SerializeField] private InputActionReference holdAction;
        [SerializeField] private InputActionReference mashAction;
        [SerializeField] private InputActionReference timedAction;

        [SerializeField] private Image holdFill;
        [SerializeField] private Image mashFill;
        [SerializeField] private Image timedFill;
        [SerializeField] private TMP_Text holdStatus;
        [SerializeField] private TMP_Text mashStatus;
        [SerializeField] private TMP_Text timedStatus;

        [Tooltip("Shows the movement of the look action, which the sensitivity and inversion settings change"), SerializeField]
        private InputActionReference lookAction;
        [SerializeField] private TMP_Text lookReadout;

        [Tooltip("Where the text with effects is created when the Text Effects package is installed"), SerializeField]
        private RectTransform effectTextParent;

        [SerializeField] private float holdDuration = 1.5f;
        [SerializeField] private float mashPerPress = 0.12f;
        [SerializeField] private float mashDecayPerSecond = 0.25f;
        [SerializeField] private float mashTimeLimit = 6f;
        [SerializeField] private float timedDuration = 2f;
        [SerializeField] private float timedPerfectWindow = 0.2f;
        [SerializeField] private float timedGoodWindow = 0.5f;
        [SerializeField] private float restartDelay = 1.2f;

        private HoldPress hold;
        private MashPress mash;
        private TimedPress timed;
        private InputAction look;
        private Coroutine[] restarts;
        #endregion

        // ==================== UNITY ====================
        #region Unity
        private void OnEnable() {
            restarts = new Coroutine[3];
            hold = new HoldPress(GameInput.Resolve(holdAction), holdDuration);
            mash = new MashPress(GameInput.Resolve(mashAction), mashPerPress, mashDecayPerSecond, mashTimeLimit);
            timed = new TimedPress(GameInput.Resolve(timedAction), timedDuration, timedPerfectWindow, timedGoodWindow);
            look = lookAction != null ? GameInput.Resolve(lookAction) : null;

            hold.Completed += HandleHoldCompleted;
            mash.Won += HandleMashWon;
            mash.Lost += HandleMashLost;
            timed.Finished += HandleTimedFinished;

            StartHold();
            StartMash();
            StartTimed();
            CreateEffectText();
        }

        private void OnDisable() {
            hold.Completed -= HandleHoldCompleted;
            mash.Won -= HandleMashWon;
            mash.Lost -= HandleMashLost;
            timed.Finished -= HandleTimedFinished;
            hold.Stop();
            mash.Stop();
            timed.Stop();
            StopAllCoroutines();
        }

        private void Update() {
            holdFill.fillAmount = hold.Progress;
            mashFill.fillAmount = mash.Progress;
            timedFill.fillAmount = Mathf.Clamp01(timed.Elapsed / timedDuration);

            if (look != null && lookReadout != null) {
                Vector2 _look = look.ReadValue<Vector2>();
                lookReadout.SetText("Look: {0:1} {1:1}", _look.x, _look.y);
            }
        }
        #endregion

        // ==================== PRESSES ====================
        #region Presses
        private void StartHold() {
            holdStatus.text = "Hold";
            hold.Start();
        }

        private void StartMash() {
            mashStatus.text = "Mash";
            mash.Start();
        }

        private void StartTimed() {
            timedStatus.text = "Press at half";
            timed.Start();
        }

        private void HandleHoldCompleted() {
            holdStatus.text = "Done";
            Restart(0, StartHold);
        }

        private void HandleMashWon() {
            mashStatus.text = "Won";
            Restart(1, StartMash);
        }

        private void HandleMashLost() {
            mashStatus.text = "Time out";
            Restart(1, StartMash);
        }

        private void HandleTimedFinished(TimedResult _result) {
            timedStatus.text = _result.ToString();
            Restart(2, StartTimed);
        }

        private void Restart(int _slot, System.Action _start) {
            if (restarts[_slot] != null) StopCoroutine(restarts[_slot]);
            restarts[_slot] = StartCoroutine(RestartAfterDelay(_slot, _start));
        }

        private IEnumerator RestartAfterDelay(int _slot, System.Action _start) {
            yield return new WaitForSecondsRealtime(restartDelay);
            restarts[_slot] = null;
            _start();
        }
        #endregion

        // ==================== TEXT EFFECTS ====================
        #region Text Effects
        /// <summary> A typed line whose tag is replaced with the icon of the action. Only when the Text Effects package is installed </summary>
        private void CreateEffectText() {
#if HARRYTOOLS_INPUT_SAMPLE_TEXTEFFECTS
            if (effectTextParent == null || effectTextParent.childCount > 0) return;

            GameObject _object = new GameObject("Effect Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            _object.transform.SetParent(effectTextParent, false);
            RectTransform _rect = (RectTransform)_object.transform;
            _rect.anchorMin = Vector2.zero;
            _rect.anchorMax = Vector2.one;
            _rect.offsetMin = Vector2.zero;
            _rect.offsetMax = Vector2.zero;

            TextMeshProUGUI _label = _object.GetComponent<TextMeshProUGUI>();
            _label.fontSize = 28f;
            _label.alignment = TextAlignmentOptions.Left;

            EffectText _effectText = _object.AddComponent<EffectText>();
            _effectText.SetText("Hold <input=Hold> to charge, then press <input=Timed> in time.", false);
            _effectText.Show();
#endif
        }
        #endregion
    }
}
