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
        private const int PunchVibrato = 6;
        private Tween _shake;
        private Tween _pricePunchTween;
        private float _labelFontSize;
        private bool _labelSizeKept;
        private Vector2 _reviveHome;
        private bool _homeKept;

        [Tooltip("Texts when the rack is full: title, line, revive button.")]
        [SerializeField] private string[] _rackFull = { "OUT OF SPACE!", "THE RACK IS FULL!", "+1 SLOT" };

        [Tooltip("Texts when nothing can move any more: title, line, revive button.")]
        [SerializeField] private string[] _stuck = { "NO MOVES!", "NOTHING CAN MOVE!", "+1 SLOT" };

        [Header("MAKE ROOM revive (rack already full width)")]
        [Tooltip("Revive button label once the rack can't grow and the newest racked spools go back to the tray. {0} = how many go back (developer 2026-12-18: '+2 SPACE', like '+1 SLOT').")]
        [SerializeField] private string _makeRoomLabel = "+{0} SPACE";

        [Tooltip("Font size of that label (same as '+1 SLOT'; it still shrinks if the group would not fit the button).")]
        [SerializeField, Min(1f)] private float _makeRoomFontSize = 60f;

        [Header("Revive button layout (label + coin + price as one centred group)")]
        [Tooltip("UI pixels the label + coin + price may use inside the revive button (its width minus the rim and stitch). The label font shrinks until the group fits.")]
        [SerializeField, Min(1f)] private float _reviveContentWidth = 460f;

        [Tooltip("UI pixels between the label and the coin, and between the coin and the price.")]
        [SerializeField, Min(0f)] private float _reviveGap = 10f;

        [Tooltip("Smallest label font size when it has to shrink to fit.")]
        [SerializeField, Min(1f)] private float _reviveMinFontSize = 30f;

        [Tooltip("The coin image on the revive button (sits between the label and the price).")]
        [SerializeField] private RectTransform _reviveCoin;

        [Tooltip("Scale punch of the price when it went up since the last revive in this level (0.25 = 25 % bigger).")]
        [SerializeField, Min(0f)] private float _pricePunch = 0.25f;

        [Tooltip("Seconds of that price punch.")]
        [SerializeField, Min(0.01f)] private float _pricePunchTime = 0.4f;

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
            _pricePunchTween?.Kill();
            _retryButton.onClick.RemoveListener(HandleRetry);
            _reviveButton.onClick.RemoveListener(HandleRevive);
        }

        public void Show(bool canRevive, FailReason reason = FailReason.RackFull) => Show(canRevive, 0, 0, false, reason);

        /// <summary>
        /// Shows the screen; the revive button carries only its current coin price (never the next one), reads
        /// '+1 SLOT' or '+N SPACE' (sendBack = N spools go back to the tray, 0 = a slot), and the price punches when it
        /// went up since the last revive in this level.
        /// </summary>
        public void Show(bool canRevive, int revivePrice, int sendBack, bool priceRose, FailReason reason = FailReason.RackFull)
        {
            if (_revivePrice != null)
            {
                _revivePrice.SetText("{0}", revivePrice);
                _revivePrice.ForceMeshUpdate();
            }

            string[] texts = reason == FailReason.Rush ? _rush : reason == FailReason.Stuck ? _stuck : _rackFull;
            SetText(_title, texts, 0);
            SetText(_subtitle, texts, 1);
            SetText(_reviveLabel, texts, 2);
            SetReviveMode(sendBack);
            _reviveButton.gameObject.SetActive(canRevive);
            ShowScreen();
            if (canRevive && priceRose)
            {
                PunchPrice();
            }
        }

        private void SetReviveMode(int sendBack)
        {
            bool makeRoom = sendBack > 0;
            if (_reviveLabel == null)
            {
                return;
            }

            if (!_labelSizeKept)
            {
                _labelSizeKept = true;
                _labelFontSize = _reviveLabel.fontSize;
            }

            _reviveLabel.fontSize = makeRoom ? _makeRoomFontSize : _labelFontSize;
            if (makeRoom)
            {
                _reviveLabel.SetText(_makeRoomLabel, sendBack);
            }

            LayoutReviveContent();
        }

        private const float FontStep = 2f;

        /// <summary>
        /// Label, coin and price stand as ONE group centred on the button (the y of each stays as placed in the prefab);
        /// the label font steps down until the group fits Revive Content Width, so no text ever leaves the button.
        /// </summary>
        private void LayoutReviveContent()
        {
            if (_reviveLabel == null || _revivePrice == null || _reviveCoin == null)
            {
                return;
            }

            float coin = _reviveCoin.rect.width * _reviveCoin.localScale.x;
            float price = _revivePrice.GetPreferredValues(_revivePrice.text).x;
            float label = _reviveLabel.GetPreferredValues(_reviveLabel.text).x;
            while (label + coin + price + (2f * _reviveGap) > _reviveContentWidth && _reviveLabel.fontSize > _reviveMinFontSize)
            {
                _reviveLabel.fontSize = Mathf.Max(_reviveMinFontSize, _reviveLabel.fontSize - FontStep);
                label = _reviveLabel.GetPreferredValues(_reviveLabel.text).x;
            }

            float x = -(label + coin + price + (2f * _reviveGap)) * 0.5f;
            Place(_reviveLabel.rectTransform, x, label);
            x += label + _reviveGap;
            Place(_reviveCoin, x, coin);
            x += coin + _reviveGap;
            Place(_revivePrice.rectTransform, x, price);
        }

        /// <summary>Puts a centre-pivoted child so its left edge is at 'left' (x only) and, for text, its box is as wide as the text.</summary>
        private static void Place(RectTransform rect, float left, float width)
        {
            if (rect.TryGetComponent(out TMP_Text _))
            {
                rect.sizeDelta = new Vector2(width, rect.sizeDelta.y);
            }

            rect.anchoredPosition = new Vector2(left + (width * 0.5f), rect.anchoredPosition.y);
        }

        /// <summary>The price went up: it punches once (spam-safe: back to scale 1 first).</summary>
        private void PunchPrice()
        {
            if (_revivePrice == null)
            {
                return;
            }

            Transform price = _revivePrice.transform;
            _pricePunchTween?.Kill();
            price.localScale = Vector3.one;
            _pricePunchTween = price.DOPunchScale(Vector3.one * _pricePunch, _pricePunchTime, PunchVibrato, 0.5f).SetUpdate(true);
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
