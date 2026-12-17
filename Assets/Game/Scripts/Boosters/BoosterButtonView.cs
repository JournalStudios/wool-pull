using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ThreadPuzzle.Boosters
{
    /// <summary>
    /// One round power-up button (same layout for every power-up, filled from the catalog): icon, red count badge,
    /// green "+" when empty, lock + "LVL N" before it unlocks. Dimmed (alpha + not clickable) while any power-up runs.
    /// </summary>
    public sealed class BoosterButtonView : MonoBehaviour
    {
        [Header("Parts")]
        [Tooltip("The round button.")]
        [SerializeField] private Button _button;

        [Tooltip("Fades the whole button while another power-up is busy.")]
        [SerializeField] private CanvasGroup _group;

        [Tooltip("Button background (swapped to the grey sprite while locked).")]
        [SerializeField] private Image _background;

        [Tooltip("Power-up icon (from the catalog).")]
        [SerializeField] private Image _icon;

        [Tooltip("Red badge with the count (shown when unlocked and the player has some).")]
        [SerializeField] private GameObject _countBadge;

        [Tooltip("Number inside the count badge.")]
        [SerializeField] private TMP_Text _countText;

        [Tooltip("Green '+' badge shown when the player has none left.")]
        [SerializeField] private GameObject _plusBadge;

        [Tooltip("Lock icon + level label shown until the unlock level.")]
        [SerializeField] private GameObject _lockGroup;

        [Tooltip("'LVL N' label under the lock.")]
        [SerializeField] private TMP_Text _lockText;

        [Header("Look")]
        [Tooltip("Purple background when unlocked.")]
        [SerializeField] private Sprite _unlockedSprite;

        private bool _unlocked;

        [Tooltip("Grey background while locked.")]
        [SerializeField] private Sprite _lockedSprite;

        [Tooltip("Alpha of the button while another power-up is running (0-1).")]
        [SerializeField, Range(0f, 1f)] private float _busyAlpha = 0.45f;

        [Tooltip("Scale punch when the button is pressed but can't be used right now.")]
        [SerializeField, Min(0f)] private float _refusePunch = 0.12f;

        [Tooltip("Seconds of that refuse punch.")]
        [SerializeField, Min(0.01f)] private float _refuseDuration = 0.25f;

        private const float FullAlpha = 1f;
        private const string LevelFormat = "LVL {0}";

        private Tween _punch;
        private Vector3 _baseScale;
        private int _shownCount = -1;

        /// <summary>The catalog entry this button shows. Runtime state.</summary>
        public BoosterDef Def { get; private set; }

        public event Action<BoosterButtonView> Clicked;

        private void Awake()
        {
            _baseScale = transform.localScale;
            _button.onClick.AddListener(HandleClick);
        }

        private void OnDestroy()
        {
            _punch?.Kill();
            _button.onClick.RemoveListener(HandleClick);
        }

        public void Bind(BoosterDef def)
        {
            Def = def;
            _icon.sprite = def.Icon;
            _lockText.SetText(LevelFormat, def.UnlockLevel);
        }

        /// <summary>Level colour (hard = red, super hard = violet): the box of an unlocked button takes this picture.</summary>
        public void SetBox(Sprite box)
        {
            if (box == null || box == _unlockedSprite)
            {
                return;
            }

            _unlockedSprite = box;
            if (_unlocked)
            {
                _background.sprite = box;
            }
        }

        /// <summary>Shows locked / count / empty, and dims the button while another power-up is busy.</summary>
        public void Refresh(bool unlocked, int count, bool busy)
        {
            _unlocked = unlocked;
            _background.sprite = unlocked ? _unlockedSprite : _lockedSprite;
            _icon.enabled = unlocked;
            _lockGroup.SetActive(!unlocked);
            _countBadge.SetActive(unlocked && count > 0);
            _plusBadge.SetActive(unlocked && count <= 0);
            if (count != _shownCount)
            {
                _shownCount = count;
                _countText.SetText("{0}", count);
            }

            _group.alpha = busy ? _busyAlpha : FullAlpha;
            _group.interactable = !busy;
        }

        /// <summary>Pressed but not usable now (locked, none left, nothing to do): a small spam-safe punch.</summary>
        public void PlayRefused()
        {
            _punch?.Kill();
            transform.localScale = _baseScale;
            _punch = transform.DOPunchScale(_baseScale * _refusePunch, _refuseDuration, 6, 0.5f);
        }

        private void HandleClick() => Clicked?.Invoke(this);
    }
}
