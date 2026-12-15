using DG.Tweening;
using ThreadPuzzle.Core;
using UnityEngine;

namespace ThreadPuzzle.UI
{
    /// <summary>
    /// Base for a full-screen popup canvas. The canvas GameObject stays INACTIVE until shown.
    /// Show fades the dim in and pops the panel; Hide switches the canvas off.
    /// </summary>
    public abstract class UIScreen : MonoBehaviour
    {
        private const float HiddenAlpha = 0f;
        private const float ShownAlpha = 1f;

        [Header("Screen")]
        [Tooltip("Fades the whole screen in and blocks input while hidden/animating.")]
        [SerializeField] private CanvasGroup _group;

        [Tooltip("Panel that pops in (scaled from Pop Start Scale to 1).")]
        [SerializeField] private RectTransform _panel;

        [Tooltip("Show-animation timing.")]
        [SerializeField] private GameConfig _config;

        [Tooltip("Optional header text (e.g. the ribbon 'Level 7'). Empty = no header.")]
        [SerializeField] private TMPro.TMP_Text _header;

        [Tooltip("Panel scale at the start of the pop-in.")]
        [SerializeField, Range(0f, 1f)] private float _popStartScale = 0.85f;

        private Sequence _showSequence;

        public bool IsShown => gameObject.activeSelf;

        /// <summary>Raised when the screen starts popping in (sound / haptics hook).</summary>
        public event System.Action Shown;

        protected virtual void OnDestroy() => _showSequence?.Kill();

        /// <summary>Sets the header text (only touched when it changes).</summary>
        public void SetHeader(string text)
        {
            if (_header != null && _header.text != text)
            {
                _header.text = text;
            }
        }

        protected void ShowScreen()
        {
            _showSequence?.Kill();
            gameObject.SetActive(true);
            Shown?.Invoke();
            _group.alpha = HiddenAlpha;
            _group.interactable = false;
            _panel.localScale = Vector3.one * _popStartScale;

            float duration = _config.ScreenShowDuration;
            _showSequence = DOTween.Sequence()
                .SetUpdate(true)
                .Append(_group.DOFade(ShownAlpha, duration))
                .Join(_panel.DOScale(Vector3.one, duration).SetEase(Ease.OutBack))
                .OnComplete(() => _group.interactable = true);
        }

        public void Hide()
        {
            _showSequence?.Kill();
            _showSequence = null;
            gameObject.SetActive(false);
        }
    }
}
