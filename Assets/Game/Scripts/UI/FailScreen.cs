using System;
using DG.Tweening;
using ThreadPuzzle.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ThreadPuzzle.UI
{
    /// <summary>Canvas_Fail: "Out of Space!" + Retry, and "+1 Slot" revive while one is left.</summary>
    public sealed class FailScreen : UIScreen
    {
        [Header("Fail")]
        [Tooltip("Restarts the same level.")]
        [SerializeField] private Button _retryButton;

        [Tooltip("Adds one rack slot and continues. Hidden when no revive is left.")]
        [SerializeField] private Button _reviveButton;

        [Header("Why it failed")]
        [Tooltip("Big line on the plate, e.g. 'OUT OF SPACE!'.")]
        [SerializeField] private TMP_Text _title;

        [Tooltip("Small line under the picture, e.g. 'THE RACK IS FULL!'.")]
        [SerializeField] private TMP_Text _subtitle;

        [Tooltip("Label of the revive button.")]
        [SerializeField] private TMP_Text _reviveLabel;

        [Tooltip("Coin price on the revive button (the revive costs coins, like Sand Truck's road-jam offer).")]
        [SerializeField] private TMP_Text _revivePrice;

        [Tooltip("'NOT ENOUGH COINS!' toast (CoinToast prefab) that rises from the bottom when the revive can't be paid. Empty = shake only.")]
        [SerializeField] private RiseToast _coinToast;

        [Tooltip("UI pixels the revive button shakes when the player cannot afford it.")]
        [SerializeField] private float _shakeStrength = 18f;

        [Tooltip("Seconds of the cannot-afford shake.")]
        [SerializeField, Min(0.01f)] private float _shakeDuration = 0.35f;

        private const int ShakeVibrato = 14;
        private Tween _shake;
        private Vector2 _reviveHome;
        private bool _homeKept;

        [Tooltip("Texts when the rack is full: title, line, revive button.")]
        [SerializeField] private string[] _rackFull = { "OUT OF SPACE!", "THE RACK IS FULL!", "+1 SLOT" };

        [Tooltip("Texts when nothing can move any more: title, line, revive button.")]
        [SerializeField] private string[] _stuck = { "NO MOVES!", "NOTHING CAN MOVE!", "+1 SLOT" };

        [Tooltip("Texts when a bomb spool went off: title, line, revive button.")]
        [SerializeField] private string[] _rush = { "BOOM!", "A BOMB WENT OFF!", "+3 MOVES" };

        public event Action RetryPressed;
        public event Action RevivePressed;

        private void Awake()
        {
            _retryButton.onClick.AddListener(HandleRetry);
            _reviveButton.onClick.AddListener(HandleRevive);
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            _shake?.Kill();
            _retryButton.onClick.RemoveListener(HandleRetry);
            _reviveButton.onClick.RemoveListener(HandleRevive);
        }

        public void Show(bool canRevive, FailReason reason = FailReason.RackFull) => Show(canRevive, 0, reason);

        /// <summary>Shows the screen; the revive button carries its coin price.</summary>
        public void Show(bool canRevive, int revivePrice, FailReason reason = FailReason.RackFull)
        {
            if (_revivePrice != null)
            {
                _revivePrice.SetText("{0}", revivePrice);
            }

            string[] texts = reason == FailReason.Rush ? _rush : reason == FailReason.Stuck ? _stuck : _rackFull;
            SetText(_title, texts, 0);
            SetText(_subtitle, texts, 1);
            SetText(_reviveLabel, texts, 2);
            _reviveButton.gameObject.SetActive(canRevive);
            ShowScreen();
        }

        private static void SetText(TMP_Text label, string[] texts, int index)
        {
            if (label != null && texts != null && index < texts.Length)
            {
                label.SetText(texts[index]);
            }
        }

        /// <summary>Not enough coins for the revive: the button shakes (spam-safe: back to its place first).</summary>
        public void PlayCannotAfford()
        {
            RectTransform button = (RectTransform)_reviveButton.transform;
            if (!_homeKept)
            {
                _homeKept = true;
                _reviveHome = button.anchoredPosition;
            }

            _shake?.Kill();
            button.anchoredPosition = _reviveHome;
            _shake = button.DOShakeAnchorPos(_shakeDuration, new Vector2(_shakeStrength, 0f), ShakeVibrato).SetUpdate(true);
            if (_coinToast != null)
            {
                _coinToast.Show();
            }
        }

        private void HandleRetry() => RetryPressed?.Invoke();

        private void HandleRevive() => RevivePressed?.Invoke();
    }
}
