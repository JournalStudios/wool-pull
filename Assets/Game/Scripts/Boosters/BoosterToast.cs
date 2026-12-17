using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ThreadPuzzle.Boosters
{
    /// <summary>
    /// Small bubble above a power-up button: its icon, name and why it can't be used (unlock level, rack full, no more slots). One bubble for all
    /// buttons: it moves to the tapped one, stays a moment and fades by itself. Never blocks taps.
    /// </summary>
    public sealed class BoosterToast : MonoBehaviour
    {
        [Header("Parts")]
        [Tooltip("The bubble that moves and pops. Its pivot (bottom middle) is the tip that points at the button.")]
        [SerializeField] private RectTransform _bubble;

        [Tooltip("Fades the bubble in and out.")]
        [SerializeField] private CanvasGroup _group;

        [Tooltip("Picture of the locked power-up.")]
        [SerializeField] private Image _icon;

        [Tooltip("Name of the power-up.")]
        [SerializeField] private TMP_Text _nameText;

        [Tooltip("'Unlocks at Level N'.")]
        [SerializeField] private TMP_Text _infoText;

        [Header("Text")]
        [Tooltip("Message under the name. {0} = the unlock level.")]
        [SerializeField] private string _unlockFormat = "Unlocks at Level {0}";

        [Tooltip("Message when a picked spool would have no free place on the rack.")]
        [SerializeField] private string _rackFullText = "The rack is full!";

        [Tooltip("Message when +1 Slot is tapped but the rack already has as many slots as fit on the screen.")]
        [SerializeField] private string _maxSlotsText = "No more slots fit!";

        [Header("Motion")]
        [Tooltip("Seconds the bubble takes to pop in.")]
        [SerializeField, Min(0.01f)] private float _showDuration = 0.22f;

        [Tooltip("Seconds it stays readable before it fades.")]
        [SerializeField, Min(0f)] private float _holdDuration = 1.6f;

        [Tooltip("Seconds it takes to fade out.")]
        [SerializeField, Min(0.01f)] private float _hideDuration = 0.2f;

        [Tooltip("Scale it pops in from (1 = no pop).")]
        [SerializeField, Range(0f, 1f)] private float _startScale = 0.6f;

        private const float Visible = 1f;
        private const float Hidden = 0f;

        [Tooltip("Where a message-only line sits in the bubble (from the bubble's pivot, canvas pixels).")]
        [SerializeField] private Vector2 _messagePlace = new(0f, 12f);

        [Tooltip("Canvas pixels kept free left + right of a message-only line.")]
        [SerializeField, Min(0f)] private float _messageMargin = 70f;

        private Vector2 _infoPlace;
        private Vector2 _infoSize;
        private TextAlignmentOptions _infoAlignment;
        private bool _layoutKept;
        private Sequence _sequence;
        private TweenCallback _onHidden;

        private void Awake()
        {
            _onHidden = HideNow;
            HideNow();
        }

        private void OnDisable() => HideNow();

        private void OnDestroy() => _sequence?.Kill();

        /// <summary>Shows when this power-up unlocks, above its button. Tapping again restarts it (spam-safe).</summary>
        public void ShowUnlock(BoosterDef def, RectTransform button)
        {
            if (def == null || button == null)
            {
                return;
            }

            _infoText.SetText(_unlockFormat, def.UnlockLevel);
            Pop(def, button);
        }

        /// <summary>The power-up can't be used now because the rack has no free place.</summary>
        public void ShowRackFull(BoosterDef def, RectTransform button)
        {
            if (def == null || button == null)
            {
                return;
            }

            _infoText.text = _rackFullText;
            Pop(def, button);
        }

        /// <summary>+1 Slot can't add another slot: the rack is as wide as it gets.</summary>
        public void ShowMaxSlots(BoosterDef def, RectTransform button)
        {
            if (def == null || button == null)
            {
                return;
            }

            Pop(def, button);
            SetMessageOnly(_maxSlotsText);
        }

        /// <summary>No picture, no name: one line in the middle of the bubble.</summary>
        private void SetMessageOnly(string message)
        {
            _icon.gameObject.SetActive(false);
            _nameText.gameObject.SetActive(false);
            RectTransform info = _infoText.rectTransform;
            info.anchoredPosition = _messagePlace;
            info.sizeDelta = new Vector2(_bubble.rect.width - _messageMargin, info.sizeDelta.y);
            _infoText.alignment = TextAlignmentOptions.Center;
            _infoText.text = message;
        }

        private void Pop(BoosterDef def, RectTransform button)
        {
            if (!_layoutKept)
            {
                _layoutKept = true;
                _infoPlace = _infoText.rectTransform.anchoredPosition;
                _infoSize = _infoText.rectTransform.sizeDelta;
                _infoAlignment = _infoText.alignment;
            }

            _icon.gameObject.SetActive(true);
            _nameText.gameObject.SetActive(true);
            _infoText.rectTransform.anchoredPosition = _infoPlace;
            _infoText.rectTransform.sizeDelta = _infoSize;
            _infoText.alignment = _infoAlignment;
            _icon.sprite = def.Icon;
            _nameText.text = def.DisplayName;
            Vector2 place = _bubble.anchoredPosition;
            place.x = button.anchoredPosition.x;
            _bubble.anchoredPosition = place;

            _sequence?.Kill();
            _bubble.gameObject.SetActive(true);
            _bubble.localScale = Vector3.one * _startScale;
            _group.alpha = Hidden;
            _sequence = DOTween.Sequence()
                .Append(_bubble.DOScale(Vector3.one, _showDuration).SetEase(Ease.OutBack))
                .Join(_group.DOFade(Visible, _showDuration * 0.5f))
                .AppendInterval(_holdDuration)
                .Append(_group.DOFade(Hidden, _hideDuration))
                .SetUpdate(true)
                .OnComplete(_onHidden);
        }

        /// <summary>Gone at once (level change, or it has faded).</summary>
        public void HideNow()
        {
            _sequence?.Kill();
            _sequence = null;
            if (_bubble != null)
            {
                _bubble.gameObject.SetActive(false);
            }
        }
    }
}
