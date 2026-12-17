using System;
using DG.Tweening;
using ThreadPuzzle.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ThreadPuzzle.Boosters
{
    /// <summary>
    /// "Tap any spool" view of the Pick power-up: the whole screen goes dark (and takes no taps) except a soft spotlight on
    /// the tray; a bubble points at it and a close button cancels. Spools that can be picked glow there (PickGlow), the
    /// others are faded. Runs on unscaled time (the game is paused).
    /// </summary>
    public sealed class PickOverlay : MonoBehaviour
    {
        [Header("Parts")]
        [Tooltip("Fades the whole view in.")]
        [SerializeField] private CanvasGroup _group;

        [Tooltip("Full-screen dark layer with the spotlight on the tray; blocks every tap outside it.")]
        [SerializeField] private SpotlightDim _spotlight;

        [Tooltip("Half size of one spool as seen from the front (metres): the spotlight reaches this far beyond the outer spools' middles.")]
        [SerializeField] private Vector3 _spoolHalfSize = new(0.3f, 0.36f, 0.26f);

        [Tooltip("Canvas pixels between the top of the spotlight and the tip of the bubble.")]
        [SerializeField, Min(0f)] private float _bubbleGap = 18f;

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
        private const float Half = 0.5f;
        private const int BoxCorners = 8;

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

        /// <summary>Opens the view: spotlight around the tray spools (their world box), bubble right above it.</summary>
        public void Show(BoosterDef def, Camera worldCamera, Bounds tray)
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
            Light(worldCamera, tray);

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

        /// <summary>Fits the spotlight to the tray as the camera sees it and puts the bubble's tip on top of it.</summary>
        private void Light(Camera worldCamera, Bounds tray)
        {
            Vector2 min = new(float.MaxValue, float.MaxValue);
            Vector2 max = new(float.MinValue, float.MinValue);
            Vector3 reach = tray.extents + _spoolHalfSize;
            for (int i = 0; i < BoxCorners; i++)
            {
                Vector3 corner = tray.center + new Vector3((i & 1) == 0 ? -reach.x : reach.x, (i & 2) == 0 ? -reach.y : reach.y, (i & 4) == 0 ? -reach.z : reach.z);
                if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRect, worldCamera.WorldToScreenPoint(corner), null, out Vector2 point))
                {
                    return;
                }

                min = Vector2.Min(min, point);
                max = Vector2.Max(max, point);
            }

            _spotlight.Clear();
            _spotlight.AddHole((min + max) * Half, (max - min) * Half);
            _spotlight.Open();
            Vector2 tip = _bubble.anchoredPosition;
            tip.y = max.y + _spotlight.Padding.y + _bubbleGap - _canvasRect.rect.yMin;
            _bubble.anchoredPosition = tip;
        }

        private void HandleClose() => CloseClicked?.Invoke();
    }
}
