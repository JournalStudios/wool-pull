using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ThreadPuzzle.Boosters
{
    /// <summary>
    /// "Tap any spool" view of the Pick power-up: everything above the tray goes dark (and takes no taps), a bubble points at
    /// the tray and a close button cancels. The tray itself stays bright and free. Runs on unscaled time (the game is paused).
    /// </summary>
    public sealed class PickOverlay : MonoBehaviour
    {
        [Header("Parts")]
        [Tooltip("Fades the whole view in.")]
        [SerializeField] private CanvasGroup _group;

        [Tooltip("Dark area. Its bottom edge is moved to the top of the tray; blocks taps on everything above.")]
        [SerializeField] private RectTransform _dim;

        [Tooltip("Hint bubble; its pivot is the tip that points at the tray.")]
        [SerializeField] private RectTransform _bubble;

        [Tooltip("Power-up picture in the bubble.")]
        [SerializeField] private Image _icon;

        [Tooltip("Power-up name in the bubble.")]
        [SerializeField] private TMP_Text _nameText;

        [Tooltip("The hint, or why a tapped spool can't be picked.")]
        [SerializeField] private TMP_Text _infoText;

        [Tooltip("Closes the view without using the power-up.")]
        [SerializeField] private Button _closeButton;

        [Header("Texts")]
        [Tooltip("What to do.")]
        [SerializeField] private string _hint = "Tap any spool!";

        [Tooltip("Tapped a frozen spool.")]
        [SerializeField] private string _frozenText = "It is frozen!";

        [Tooltip("Tapped a chained spool.")]
        [SerializeField] private string _chainedText = "It is chained!";

        [Tooltip("Tapped a locked spool.")]
        [SerializeField] private string _lockedText = "It is locked!";

        [Tooltip("Tapped one of two linked spools.")]
        [SerializeField] private string _linkedText = "Linked spools can't go!";

        [Header("Motion")]
        [Tooltip("Seconds the view takes to fade in.")]
        [SerializeField, Min(0.01f)] private float _showDuration = 0.2f;

        [Tooltip("Scale the bubble pops in from (1 = no pop).")]
        [SerializeField, Range(0f, 1f)] private float _startScale = 0.7f;

        [Tooltip("Scale punch of the bubble when a spool is refused.")]
        [SerializeField, Min(0f)] private float _refusePunch = 0.1f;

        private const float Visible = 1f;
        private const float Hidden = 0f;

        private RectTransform _canvasRect;
        private Tween _fade;
        private Tween _pop;

        public event Action CloseClicked;

        private void OnDestroy()
        {
            _fade?.Kill();
            _pop?.Kill();
            _closeButton.onClick.RemoveListener(HandleClose);
        }

        /// <summary>Opens the view with its edge and bubble right above the tray.</summary>
        public void Show(BoosterDef def, Camera worldCamera, Vector3 trayTop)
        {
            if (_canvasRect == null)
            {
                _canvasRect = (RectTransform)GetComponentInParent<Canvas>(true).rootCanvas.transform;
                _closeButton.onClick.AddListener(HandleClose);
            }

            gameObject.SetActive(true);
            _icon.sprite = def.Icon;
            _nameText.text = def.DisplayName;
            _infoText.text = _hint;
            PlaceAbove(worldCamera.WorldToScreenPoint(trayTop));

            _fade?.Kill();
            _group.alpha = Hidden;
            _fade = _group.DOFade(Visible, _showDuration).SetUpdate(true);
            _pop?.Kill();
            _bubble.localScale = Vector3.one * _startScale;
            _pop = _bubble.DOScale(Vector3.one, _showDuration).SetEase(Ease.OutBack).SetUpdate(true);
        }

        public void Hide()
        {
            _fade?.Kill();
            _pop?.Kill();
            gameObject.SetActive(false);
        }

        /// <summary>Says why the tapped spool can't be picked (spam-safe punch).</summary>
        public void ShowRefused(Gameplay.PickRefusal reason)
        {
            _infoText.text = reason switch
            {
                Gameplay.PickRefusal.Frozen => _frozenText,
                Gameplay.PickRefusal.Chained => _chainedText,
                Gameplay.PickRefusal.Locked => _lockedText,
                _ => _linkedText
            };
            _pop?.Kill();
            _bubble.localScale = Vector3.one;
            _pop = _bubble.DOPunchScale(Vector3.one * _refusePunch, _showDuration, 6, 0.5f).SetUpdate(true);
        }

        private void PlaceAbove(Vector3 screenPoint)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRect, screenPoint, null, out Vector2 local))
            {
                return;
            }

            float fromBottom = local.y - _canvasRect.rect.yMin;
            Vector2 edge = _dim.offsetMin;
            edge.y = fromBottom;
            _dim.offsetMin = edge;
            Vector2 tip = _bubble.anchoredPosition;
            tip.y = fromBottom;
            _bubble.anchoredPosition = tip;
        }

        private void HandleClose() => CloseClicked?.Invoke();
    }
}
