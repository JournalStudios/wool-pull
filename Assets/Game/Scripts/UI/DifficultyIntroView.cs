using System;
using DG.Tweening;
using ThreadPuzzle.Levels;
using UnityEngine;
using UnityEngine.UI;

namespace ThreadPuzzle.UI
{
    /// <summary>
    /// Hard / Super Hard intro screen, the same as Sand Truck's (developer's choice 2026-12-18; Canvas_DifficultyIntro,
    /// inactive until shown): the level dims, then the ribbon
    /// banner comes down from a huge zoom and SLAMS into place - a squash, a hard shake and a flash of the coloured screen
    /// edges, which then keep blinking - and after a short hold everything zooms away and fades out on its own (~2 s).
    /// Blocks taps while visible. Real time (works while the game is paused). One canvas for both difficulties - the art
    /// comes from <see cref="DifficultyLookConfig"/>.
    /// </summary>
    public sealed class DifficultyIntroView : MonoBehaviour
    {
        private const float Half = 0.5f;
        private const float Opaque = 1f;
        private const float Clear = 0f;
        private const float SettleTime = 0.05f; // back to its spot after the shake
        private const float FlashTime = 0.04f; // edge flash on impact
        private const float ShakeRandomness = 90f;

        [Header("Wiring")]
        [Tooltip("Fades the whole intro (on this canvas root).")]
        [SerializeField] private CanvasGroup _group;

        [Tooltip("Shared Dim (its CanvasGroup sets how dark the level gets behind the banner).")]
        [SerializeField] private CanvasGroup _dim;

        [Tooltip("Full-screen coloured edge glow (sprite set per difficulty).")]
        [SerializeField] private Image _edgeGlow;

        [Tooltip("Ribbon banner (sprite set per difficulty, native size).")]
        [SerializeField] private Image _banner;

        [Header("Look")]
        [Tooltip("How dark the level gets behind the banner (alpha of the Dim, 0-1). The project is in Linear colour space, so UI alpha looks lighter than in the mockup - 1 matches it.")]
        [SerializeField, Range(0f, 1f)] private float _dimAlpha = 1f;

        [Tooltip("Banner scale it slams down from (3 = three times its size, filling the screen).")]
        [SerializeField, Min(1f)] private float _slamFromScale = 3f;

        [Tooltip("Squash on impact: the banner goes this much wider and flatter for a moment (0.15 = 15%).")]
        [SerializeField, Range(0f, 0.5f)] private float _squash = 0.15f;

        [Tooltip("Shake strength on impact, in reference pixels.")]
        [SerializeField, Min(0f)] private float _shakeStrength = 28f;

        [Tooltip("Shake vibrato on impact (how many shakes).")]
        [SerializeField, Min(1)] private int _shakeVibrato = 22;

        [Tooltip("Edge glow alpha at the dim moment of each blink (0-1).")]
        [SerializeField, Range(0f, 1f)] private float _blinkLow = 0.25f;

        [Tooltip("Banner scale it zooms to while fading out at the end.")]
        [SerializeField, Min(0f)] private float _bannerOutScale = 1.25f;

        [Header("Timing (seconds, real time)")]
        [Tooltip("Fade-in of the dim before the banner lands.")]
        [SerializeField, Min(0.01f)] private float _fadeIn = 0.15f;

        [Tooltip("Time the banner takes to come down from the zoom and hit (short = harder slam).")]
        [SerializeField, Min(0.05f)] private float _slamTime = 0.28f;

        [Tooltip("Squash time right after the hit.")]
        [SerializeField, Min(0.05f)] private float _squashTime = 0.3f;

        [Tooltip("Shake time right after the hit.")]
        [SerializeField, Min(0.05f)] private float _shakeTime = 0.35f;

        [Tooltip("Number of edge blinks after the hit.")]
        [SerializeField, Min(1)] private int _blinks = 3;

        [Tooltip("Time of one edge blink (bright -> dim -> bright).")]
        [SerializeField, Min(0.05f)] private float _blinkTime = 0.3f;

        [Tooltip("Total time on screen before it starts fading out.")]
        [SerializeField, Min(0.1f)] private float _hold = 1.8f;

        [Tooltip("Fade-out time.")]
        [SerializeField, Min(0.01f)] private float _fadeOut = 0.3f;

        [Tooltip("Frames to wait before the animation starts. The level-load frame is long; starting right away would skip the first part of the intro.")]
        [SerializeField, Min(0)] private int _startDelayFrames = 2;

        private Sequence _sequence;
        private TweenCallback _onDone;
        private TweenCallback _onImpact;
        private LevelDifficulty _difficulty;
        private int _waitFrames;

        private void Awake() => enabled = false; // Update only runs while waiting to start the intro

        /// <summary>The intro started.</summary>
        public event Action<LevelDifficulty> Shown;

        /// <summary>The banner hit the screen (impact sound / haptic hook; Sand Truck plays nothing there).</summary>
        public event Action<LevelDifficulty> Impact;

        /// <summary>The intro is gone (faded out, or taken away early).</summary>
        public event Action Finished;

        /// <summary>The intro is on screen.</summary>
        public bool IsShowing => gameObject.activeSelf;

        /// <summary>Plays the intro for this look. Spam-safe: a running intro restarts from the beginning.</summary>
        public void Show(DifficultyLookConfig.Look look)
        {
            if (look == null || _group == null || _banner == null)
            {
                return;
            }

            KillTweens();
            gameObject.SetActive(true);
            _difficulty = look.Difficulty;
            RectTransform banner = _banner.rectTransform;
            _banner.sprite = look.Banner;
            _banner.SetNativeSize();
            banner.anchoredPosition = look.BannerPosition;
            banner.localScale = Vector3.one * _slamFromScale;
            SetAlpha(_banner, Clear);
            if (_edgeGlow != null)
            {
                _edgeGlow.sprite = look.EdgeGlow;
                _edgeGlow.enabled = look.EdgeGlow != null;
                SetAlpha(_edgeGlow, Clear);
            }

            if (_dim != null) _dim.alpha = _dimAlpha;
            _group.alpha = Clear;
            _group.blocksRaycasts = true;
            BuildSequence(banner, look.BannerPosition);
            _sequence.Pause();
            _waitFrames = _startDelayFrames;
            enabled = true;
            Shown?.Invoke(_difficulty);
        }

        /// <summary>Waits a couple of frames after the (long) level-load frame, then starts the animation.</summary>
        private void Update()
        {
            if (_waitFrames > 0)
            {
                _waitFrames--;
                return;
            }

            enabled = false;
            _sequence?.Play();
        }

        /// <summary>Off at once (level left / reloaded while it was showing).</summary>
        public void Hide()
        {
            KillTweens();
            if (!gameObject.activeSelf)
            {
                return;
            }

            gameObject.SetActive(false);
            Finished?.Invoke();
        }

        /// <summary>Dim in -> banner zooms down and slams (squash, shake, edge flash) -> edges blink -> zoom away and fade out.</summary>
        private void BuildSequence(RectTransform banner, Vector2 rest)
        {
            _onDone ??= Finish;
            _onImpact ??= RaiseImpact;
            float hit = _fadeIn + _slamTime;
            _sequence = DOTween.Sequence().SetUpdate(true);
            _sequence.Insert(0f, _group.DOFade(Opaque, _fadeIn));

            // The slam: accelerating down from the big zoom, so it lands hard.
            _sequence.Insert(_fadeIn, banner.DOScale(Vector3.one, _slamTime).SetEase(Ease.InCubic));
            _sequence.Insert(_fadeIn, _banner.DOFade(Opaque, _slamTime * Half));
            _sequence.InsertCallback(hit, _onImpact);

            // Impact: wide-and-flat squash that settles back, a hard shake, and the edges flash to full.
            Vector3 squashed = new(Opaque + _squash, Opaque - _squash, Opaque);
            _sequence.Insert(hit, banner.DOScale(squashed, _squashTime * Half).SetEase(Ease.OutQuad));
            _sequence.Insert(hit + _squashTime * Half, banner.DOScale(Vector3.one, _squashTime * Half).SetEase(Ease.OutBack));
            _sequence.Insert(hit, banner.DOShakeAnchorPos(_shakeTime, _shakeStrength, _shakeVibrato, ShakeRandomness, false, true));
            _sequence.Insert(hit + _shakeTime, banner.DOAnchorPos(rest, SettleTime));
            if (_edgeGlow != null) InsertBlinks(hit);

            // The end: zooms away while everything fades out.
            _sequence.Insert(_hold, _group.DOFade(Clear, _fadeOut));
            _sequence.Insert(_hold, banner.DOScale(_bannerOutScale, _fadeOut).SetEase(Ease.InQuad));
            _sequence.OnComplete(_onDone);
        }

        private void InsertBlinks(float hit)
        {
            float half = _blinkTime * Half;
            _sequence.Insert(hit, _edgeGlow.DOFade(Opaque, FlashTime));
            float t = hit + FlashTime;
            for (int i = 0; i < _blinks; i++)
            {
                _sequence.Insert(t, _edgeGlow.DOFade(_blinkLow, half).SetEase(Ease.InOutSine));
                _sequence.Insert(t + half, _edgeGlow.DOFade(Opaque, half).SetEase(Ease.InOutSine));
                t += _blinkTime;
            }
        }

        private void RaiseImpact() => Impact?.Invoke(_difficulty);

        private void Finish()
        {
            _sequence = null;
            gameObject.SetActive(false);
            Finished?.Invoke();
        }

        private void KillTweens()
        {
            enabled = false;
            _sequence?.Kill();
            _sequence = null;
        }

        private static void SetAlpha(Graphic graphic, float alpha)
        {
            Color color = graphic.color;
            color.a = alpha;
            graphic.color = color;
        }

        private void OnDestroy() => KillTweens();
    }
}
