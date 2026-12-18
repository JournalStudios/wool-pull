using DG.Tweening;
using UnityEngine;

namespace ThreadPuzzle.UI
{
    /// <summary>
    /// A toast that rises from below the screen to its resting place, holds, then fades out sliding down (real time, so
    /// it works while a popup pauses the game). Used for "NOT ENOUGH COINS!" on the buy panel (senior designer + artist
    /// pick, 2026-12-18) - ONE prefab (Prefabs/UI/CoinToast) nested on the buy panel, the Fail screen (+1 SLOT) and Out of
    /// Lives (REFILL); each instance only sets its resting place. Spam-safe: a repeat while it shows only punches it and restarts the hold; a repeat while it
    /// leaves snaps it back. Blocks no taps (no raycast targets inside).
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class RiseToast : MonoBehaviour
    {
        private const float Hidden = 0f;
        private const float Visible = 1f;
        private const float HalfHeight = 0.5f;

        [Header("Place")]
        [Tooltip("UI pixels below the bottom of the screen where the toast starts its rise (its centre).")]
        [SerializeField, Min(0f)] private float _startBelow = 80f;

        [Header("Rise")]
        [Tooltip("Seconds of the rise from below the screen to the resting place (real time).")]
        [SerializeField, Min(0.01f)] private float _riseTime = 0.32f;

        [Tooltip("Overshoot of the rise (OutBack). Higher = bigger bounce past the resting place.")]
        [SerializeField, Min(0f)] private float _overshoot = 1.15f;

        [Tooltip("Seconds the toast takes to fade in at the start of the rise.")]
        [SerializeField, Min(0.01f)] private float _fadeInTime = 0.1f;

        [Header("Hold + exit")]
        [Tooltip("Seconds the toast stays fully shown. A repeat tap restarts this.")]
        [SerializeField, Min(0f)] private float _holdTime = 1.6f;

        [Tooltip("Seconds of the exit fade.")]
        [SerializeField, Min(0.01f)] private float _exitTime = 0.22f;

        [Tooltip("UI pixels the toast slides down while it fades out.")]
        [SerializeField] private float _exitDrop = 40f;

        [Header("Repeat tap")]
        [Tooltip("Scale of the punch when the player taps again while the toast shows (1.06 = 6 % bigger).")]
        [SerializeField, Min(1f)] private float _punchScale = 1.06f;

        [Tooltip("Seconds of that punch.")]
        [SerializeField, Min(0.01f)] private float _punchTime = 0.18f;

        private CanvasGroup _group;
        private RectTransform _rect;
        private Vector2 _rest;
        private Sequence _show;
        private Tween _punch;
        private Tween _hold;
        private bool _ready;
        private bool _shown;
        private bool _leaving;
        private TweenCallback _startExit;
        private TweenCallback _finishExit;

        /// <summary>Shows the toast (or, if it is already up, punches it and restarts its hold).</summary>
        public void Show()
        {
            Prepare();
            if (_shown)
            {
                Repeat();
                return;
            }

            _shown = true;
            _leaving = false;
            gameObject.SetActive(true);
            KillAll();
            _rect.localScale = Vector3.one;
            _rect.anchoredPosition = new Vector2(_rest.x, StartY());
            _group.alpha = Hidden;
            _show = DOTween.Sequence().SetUpdate(true)
                .Append(_rect.DOAnchorPos(_rest, _riseTime).SetEase(Ease.OutBack, _overshoot))
                .Insert(0f, _group.DOFade(Visible, _fadeInTime))
                .AppendCallback(StartHold);
        }

        /// <summary>Gone at once (the panel closed).</summary>
        public void HideNow()
        {
            Prepare();
            KillAll();
            _shown = false;
            _leaving = false;
            _group.alpha = Hidden;
            _rect.localScale = Vector3.one;
            _rect.anchoredPosition = _rest;
            gameObject.SetActive(false);
        }

        private void Awake() => Prepare();

        private void OnDestroy() => KillAll();

        /// <summary>Its screen closed: no tween keeps running, and the next Show starts from below again.</summary>
        private void OnDisable()
        {
            if (!_ready)
            {
                return;
            }

            KillAll();
            _shown = false;
            _leaving = false;
            _group.alpha = Hidden;
            _rect.localScale = Vector3.one;
            _rect.anchoredPosition = _rest;
        }

        private void Prepare()
        {
            if (_ready)
            {
                return;
            }

            _ready = true;
            _group = GetComponent<CanvasGroup>();
            _group.blocksRaycasts = false;
            _group.interactable = false;
            _rect = (RectTransform)transform;
            _rest = _rect.anchoredPosition;
            _startExit = StartExit;
            _finishExit = FinishExit;
        }

        /// <summary>Centre y just below the bottom edge of the parent (= the screen for a full-screen canvas).</summary>
        private float StartY()
        {
            RectTransform parent = _rect.parent as RectTransform;
            float bottom = parent != null ? -parent.rect.height * HalfHeight : _rest.y;
            return bottom - (_rect.rect.height * HalfHeight) - _startBelow;
        }

        private void Repeat()
        {
            if (_leaving)
            {
                _show?.Kill();
                _leaving = false;
                _group.alpha = Visible;
                _rect.anchoredPosition = _rest;
            }

            _punch?.Kill();
            _rect.localScale = Vector3.one;
            _punch = _rect.DOPunchScale(Vector3.one * (_punchScale - 1f), _punchTime, 1, 0f).SetUpdate(true);
            if (_show == null || !_show.IsActive() || !_show.IsPlaying())
            {
                StartHold();
            }
        }

        private void StartHold()
        {
            _hold?.Kill();
            _hold = DOVirtual.DelayedCall(_holdTime, _startExit, true);
        }

        private void StartExit()
        {
            _leaving = true;
            _show?.Kill();
            _show = DOTween.Sequence().SetUpdate(true)
                .Append(_group.DOFade(Hidden, _exitTime).SetEase(Ease.InQuad))
                .Join(_rect.DOAnchorPos(_rest + (Vector2.down * _exitDrop), _exitTime).SetEase(Ease.InQuad))
                .AppendCallback(_finishExit);
        }

        private void FinishExit()
        {
            _shown = false;
            _leaving = false;
            _rect.anchoredPosition = _rest;
            gameObject.SetActive(false);
        }

        private void KillAll()
        {
            _show?.Kill();
            _punch?.Kill();
            _hold?.Kill();
            _show = null;
            _punch = null;
            _hold = null;
        }
    }
}
