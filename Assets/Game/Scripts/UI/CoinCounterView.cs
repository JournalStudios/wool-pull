using DG.Tweening;
using ThreadPuzzle.Economy;
using TMPro;
using UnityEngine;

namespace ThreadPuzzle.UI
{
    /// <summary>
    /// The shared coin counter (Canvas_Currency, top-left). The number changes only when the balance does, with a
    /// spam-safe punch. While coins fly (CoinFlyEffect) the number is LOCKED and counts up coin by coin instead.
    /// </summary>
    public sealed class CoinCounterView : MonoBehaviour
    {
        [Header("Wiring")]
        [Tooltip("Wallet whose balance is shown.")]
        [SerializeField] private CoinWallet _wallet;

        [Tooltip("Text showing the coin balance.")]
        [SerializeField] private TMP_Text _label;

        [Tooltip("What punches when the number changes (usually the whole pill).")]
        [SerializeField] private RectTransform _punchTarget;

        [Tooltip("The coin picture: flying coins land on it.")]
        [SerializeField] private RectTransform _coinIcon;

        [Header("Feedback")]
        [Tooltip("Scale punch added each time the number changes (0.2 = 20 %).")]
        [SerializeField, Min(0f)] private float _punchScale = 0.2f;

        [Tooltip("Seconds of that punch (real time, also while the game is paused).")]
        [SerializeField, Min(0.01f)] private float _punchDuration = 0.25f;

        private Vector3 _baseScale = Vector3.one;
        private Tween _tween;
        private int _shown = int.MinValue;
        private int _lockedValue;
        private bool _locked;
        private bool _captured;

        /// <summary>Where flying coins land.</summary>
        public RectTransform CoinIcon => _coinIcon != null ? _coinIcon : _punchTarget;

        private void OnEnable()
        {
            Capture();
            if (_wallet == null)
            {
                return;
            }

            _wallet.Changed += HandleChanged;
            Show(_locked ? _lockedValue : _wallet.Coins);
        }

        private void OnDisable()
        {
            if (_wallet != null)
            {
                _wallet.Changed -= HandleChanged;
            }

            ResetTarget();
        }

        private void OnDestroy() => _tween?.Kill();

        /// <summary>Freezes the number on this value (coins earned now will fly in and count it up later).</summary>
        public void LockDisplay(int value)
        {
            _locked = true;
            _lockedValue = value;
            Show(value);
        }

        /// <summary>An in-between value while locked (one more coin has landed), with a punch.</summary>
        public void SetDisplay(int value, bool punch)
        {
            _lockedValue = value;
            Show(value);
            if (punch)
            {
                Punch();
            }
        }

        /// <summary>Shows the real balance again.</summary>
        public void UnlockDisplay()
        {
            _locked = false;
            if (_wallet != null)
            {
                Show(_wallet.Coins);
            }
        }

        public void Punch()
        {
            if (ResetTarget() && isActiveAndEnabled)
            {
                _tween = _punchTarget.DOPunchScale(_baseScale * _punchScale, _punchDuration, 6, 0.6f).SetUpdate(true);
            }
        }

        private void HandleChanged(int coins)
        {
            if (_locked)
            {
                return;
            }

            Show(coins);
            Punch();
        }

        private void Show(int coins)
        {
            if (_label == null || coins == _shown)
            {
                return;
            }

            _shown = coins;
            _label.SetText("{0}", coins);
        }

        private void Capture()
        {
            if (_captured || _punchTarget == null)
            {
                return;
            }

            _captured = true;
            _baseScale = _punchTarget.localScale;
        }

        private bool ResetTarget()
        {
            _tween?.Kill();
            if (_punchTarget == null)
            {
                return false;
            }

            Capture();
            _punchTarget.localScale = _baseScale;
            return true;
        }
    }
}
