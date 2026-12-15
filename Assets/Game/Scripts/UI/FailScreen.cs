using System;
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
            _retryButton.onClick.RemoveListener(HandleRetry);
            _reviveButton.onClick.RemoveListener(HandleRevive);
        }

        public void Show(bool canRevive)
        {
            _reviveButton.gameObject.SetActive(canRevive);
            ShowScreen();
        }

        private void HandleRetry() => RetryPressed?.Invoke();

        private void HandleRevive() => RevivePressed?.Invoke();
    }
}
