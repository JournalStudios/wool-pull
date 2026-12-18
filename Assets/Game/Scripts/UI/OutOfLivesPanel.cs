using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ThreadPuzzle.UI
{
    /// <summary>
    /// Canvas_OutOfLives (ported from Sand Truck): broken heart with 0, time to the next life, FULL LIVES for coins and
    /// a close X. No rewarded-ad button yet (the game has no ads). View only - <see cref="Lives.LivesController"/>.
    /// </summary>
    public sealed class OutOfLivesPanel : UIScreen
    {
        private const int SecondsPerMinute = 60;
        private const int ShakeVibrato = 14;

        [Header("Out of lives")]
        [Tooltip("Lives on the heart (0 here).")]
        [SerializeField] private TMP_Text _heartLabel;

        [Tooltip("Countdown to the next life (mm:ss).")]
        [SerializeField] private TMP_Text _timerLabel;

        [Tooltip("FULL LIVES button (coins).")]
        [SerializeField] private Button _fullButton;

        [Tooltip("Price on the FULL LIVES button.")]
        [SerializeField] private TMP_Text _priceLabel;

        [Tooltip("Close (X) button.")]
        [SerializeField] private Button _closeButton;

        [Tooltip("'NOT ENOUGH COINS!' toast (CoinToast prefab) that rises from the bottom when REFILL can't be paid. Empty = shake only.")]
        [SerializeField] private RiseToast _coinToast;

        [Tooltip("UI pixels FULL LIVES shakes when the player cannot afford it.")]
        [SerializeField] private float _shakeStrength = 18f;

        [Tooltip("Seconds of the cannot-afford shake.")]
        [SerializeField, Min(0.01f)] private float _shakeDuration = 0.35f;

        private Tween _shake;
        private Vector2 _fullHome;
        private int _shownSeconds = -1;
        private bool _listening;

        public event Action FullClicked;
        public event Action CloseClicked;

        public void Show(int lives, int price)
        {
            Listen();
            if (_heartLabel != null) _heartLabel.SetText("{0}", lives);
            if (_priceLabel != null) _priceLabel.SetText("{0}", price);
            _shownSeconds = -1;
            ShowScreen();
        }

        public void Close()
        {
            _shake?.Kill();
            if (_fullButton != null && _listening) ((RectTransform)_fullButton.transform).anchoredPosition = _fullHome;
            Hide();
        }

        /// <summary>Countdown text; rebuilt only when the whole second changes.</summary>
        public void SetTimer(float secondsLeft)
        {
            int seconds = Mathf.CeilToInt(secondsLeft);
            if (_timerLabel == null || seconds == _shownSeconds)
            {
                return;
            }

            _shownSeconds = seconds;
            _timerLabel.SetText("{0:00}:{1:00}", seconds / SecondsPerMinute, seconds % SecondsPerMinute);
        }

        public void SetButtonsInteractable(bool interactable)
        {
            if (_fullButton != null) _fullButton.interactable = interactable;
        }

        /// <summary>"Not enough coins" on FULL LIVES (spam-safe).</summary>
        public void PlayCannotAfford()
        {
            if (_fullButton == null)
            {
                return;
            }

            RectTransform button = (RectTransform)_fullButton.transform;
            _shake?.Kill();
            button.anchoredPosition = _fullHome;
            _shake = button.DOShakeAnchorPos(_shakeDuration, new Vector2(_shakeStrength, 0f), ShakeVibrato).SetUpdate(true);
            if (_coinToast != null)
            {
                _coinToast.Show();
            }
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            _shake?.Kill();
            if (_listening)
            {
                if (_fullButton != null) _fullButton.onClick.RemoveListener(HandleFull);
                if (_closeButton != null) _closeButton.onClick.RemoveListener(HandleClose);
            }
        }

        private void Listen()
        {
            if (_listening)
            {
                return;
            }

            _listening = true;
            if (_fullButton != null)
            {
                _fullHome = ((RectTransform)_fullButton.transform).anchoredPosition;
                _fullButton.onClick.AddListener(HandleFull);
            }

            if (_closeButton != null) _closeButton.onClick.AddListener(HandleClose);
        }

        private void HandleFull() => FullClicked?.Invoke();

        private void HandleClose() => CloseClicked?.Invoke();
    }
}
