using System;
using ThreadPuzzle.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ThreadPuzzle.Tutorial
{
    /// <summary>"NEW!" feature popup: one canvas filled per feature from the catalog (icon, title, text, OK).</summary>
    public sealed class TutorialPopup : UIScreen
    {
        [Header("Content")]
        [Tooltip("Feature icon on the card.")]
        [SerializeField] private Image _icon;

        [Tooltip("Feature name.")]
        [SerializeField] private TMP_Text _title;

        [Tooltip("Short explanation.")]
        [SerializeField] private TMP_Text _body;

        [Tooltip("Closes the popup (then the hand shows where to look).")]
        [SerializeField] private Button _okButton;

        private bool _listening;

        public event Action Closed;

        public void Show(FeatureTutorial tutorial)
        {
            if (!_listening)
            {
                _listening = true;
                _okButton.onClick.AddListener(HandleOk);
            }

            _icon.sprite = tutorial.Icon;
            _icon.enabled = tutorial.Icon != null;
            _title.SetText(tutorial.Title);
            _body.SetText(tutorial.Body);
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
