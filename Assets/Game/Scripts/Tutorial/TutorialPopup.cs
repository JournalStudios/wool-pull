using System;
using ThreadPuzzle.Boosters;
using ThreadPuzzle.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ThreadPuzzle.Tutorial
{
    /// <summary>"NEW!" intro panel: one canvas filled per level feature or power-up (banner, icon, title, text, OK).</summary>
    public sealed class TutorialPopup : UIScreen
    {
        [Header("Content")]
        [Tooltip("Ribbon at the top; its picture holds the words.")]
        [SerializeField] private Image _banner;

        [Tooltip("Ribbon for a level feature ('NEW FEATURE!').")]
        [SerializeField] private Sprite _featureBanner;

        [Tooltip("Ribbon for a power-up ('NEW BOOSTER!').")]
        [SerializeField] private Sprite _boosterBanner;

        [Tooltip("Feature icon on the card.")]
        [SerializeField] private Image _icon;

        [Tooltip("Feature name.")]
        [SerializeField] private TMP_Text _title;

        [Tooltip("Short explanation.")]
        [SerializeField] private TMP_Text _body;

        [Tooltip("Closes the panel.")]
        [SerializeField] private Button _okButton;

        private bool _listening;

        public event Action Closed;

        public void Show(FeatureTutorial tutorial) => Show(_featureBanner, tutorial.Icon, tutorial.Title, tutorial.Body);

        public void Show(BoosterDef booster) => Show(_boosterBanner, booster.Picture, booster.DisplayName, booster.IntroText);

        private void Show(Sprite banner, Sprite icon, string title, string body)
        {
            if (!_listening)
            {
                _listening = true;
                _okButton.onClick.AddListener(HandleOk);
            }

            if (_banner != null && banner != null)
            {
                _banner.sprite = banner;
            }

            _icon.sprite = icon;
            _icon.enabled = icon != null;
            if (icon != null)
            {
                _icon.SetNativeSize(); // never stretched: a stretched picture looks soft
            }
            _title.SetText(title);
            _body.SetText(body);
            ShowScreen();
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            if (_listening)
            {
                _okButton.onClick.RemoveListener(HandleOk);
            }
        }

        private void HandleOk()
        {
            Hide();
            Closed?.Invoke();
        }
    }
}
