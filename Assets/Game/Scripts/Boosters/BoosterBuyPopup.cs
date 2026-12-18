using System;
using DG.Tweening;
using ThreadPuzzle.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ThreadPuzzle.Boosters
{
    /// <summary>
    /// Canvas_BoosterBuy: ONE buy panel for every power-up, filled from the BoosterCatalog entry that opened it (picture,
    /// name, how many, price) plus the player's coins. It only reports the clicks; BoosterController pays and closes it.
    /// </summary>
    public sealed class BoosterBuyPopup : UIScreen
    {
        [Header("Content")]
        [Tooltip("Big picture of the power-up.")]
        [SerializeField] private Image _picture;

        [Tooltip("Name and amount, e.g. 'Pick x1'.")]
        [SerializeField] private TMP_Text _nameText;

        [Tooltip("Price on the buy button.")]
        [SerializeField] private TMP_Text _priceText;

        [Tooltip("The player's coins. Empty = no balance line (the coin bar at the top already shows them - developer 2026-12-18).")]
        [SerializeField] private TMP_Text _balanceText;

        [Tooltip("Old red line shown when the coins are not enough - only used when there is no Toast below. Empty = none.")]
        [SerializeField] private TMP_Text _message;

        [Tooltip("'NOT ENOUGH COINS!' toast that rises from the bottom when the player can't pay (replaces the red line).")]
        [SerializeField] private RiseToast _toast;

        [Tooltip("Buys.")]
        [SerializeField] private Button _buyButton;

        [Tooltip("Closes without buying.")]
        [SerializeField] private Button _closeButton;

        [Header("Texts")]
        [Tooltip("Name line. {0} = power-up name, {1} = amount.")]
        [SerializeField] private string _nameFormat = "{0} x{1}";

        [Tooltip("Coins line. {0} = the player's coins.")]
        [SerializeField] private string _balanceFormat = "You have {0}";

        [Tooltip("Shown on the old red line when the player can't pay (only without a Toast).")]
        [SerializeField] private string _tooPoor = "Not enough coins - win levels to earn more!";

        [Tooltip("Scale punch of the buy button when the player can't pay.")]
        [SerializeField, Min(0f)] private float _refusePunch = 0.12f;

        private Tween _punch;
        private bool _listening;

        /// <summary>The power-up shown right now (null while closed).</summary>
        public BoosterDef Def { get; private set; }

        public event Action<BoosterDef> BuyPressed;
        public event Action Closed;

        public void Show(BoosterDef def, int coins)
        {
            if (!_listening)
            {
                _listening = true;
                _buyButton.onClick.AddListener(HandleBuy);
                _closeButton.onClick.AddListener(HandleClose);
            }

            Def = def;
            _picture.sprite = def.Picture;
            _picture.SetNativeSize();
            _nameText.text = string.Format(_nameFormat, def.DisplayName, def.BuyAmount);
            _priceText.SetText("{0}", def.Price);
            if (_balanceText != null)
            {
                _balanceText.text = string.Format(_balanceFormat, coins);
            }
            if (_message != null)
            {
                _message.gameObject.SetActive(false);
            }

            if (_toast != null)
            {
                _toast.HideNow();
            }

            ShowScreen();
        }

        /// <summary>The player can't pay: the button shakes its head and the toast rises to say why (spam-safe).</summary>
        public void Refuse()
        {
            if (_toast != null)
            {
                _toast.Show();
            }
            else if (_message != null)
            {
                _message.text = _tooPoor;
                _message.gameObject.SetActive(true);
            }

            _punch?.Kill();
            _buyButton.transform.localScale = Vector3.one;
            _punch = _buyButton.transform.DOPunchScale(Vector3.one * _refusePunch, 0.3f, 8, 0.6f).SetUpdate(true);
        }

        public void Close()
        {
            _punch?.Kill();
            if (_toast != null)
            {
                _toast.HideNow();
            }

            Def = null;
            Hide();
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            _punch?.Kill();
            if (_listening)
            {
                _buyButton.onClick.RemoveListener(HandleBuy);
                _closeButton.onClick.RemoveListener(HandleClose);
            }
        }

        private void HandleBuy()
        {
            if (Def != null)
            {
                BuyPressed?.Invoke(Def);
            }
        }

        private void HandleClose() => Closed?.Invoke();
    }
}
