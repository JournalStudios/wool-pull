using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace ThreadPuzzle.UI
{
    /// <summary>Canvas_Win: "Level Complete!" + Next, with a confetti burst from pre-made pieces (no instantiating).</summary>
    public sealed class WinScreen : UIScreen
    {
        [Header("Win")]
        [Tooltip("Loads the next level.")]
        [SerializeField] private Button _nextButton;

        [Header("Confetti")]
        [Tooltip("Pre-made confetti pieces (UI images). They burst out from Burst Origin on every show.")]
        [SerializeField] private RectTransform[] _confetti = Array.Empty<RectTransform>();

        [Tooltip("Where the confetti bursts from (canvas units, relative to the confetti parent).")]
        [SerializeField] private Vector2 _burstOrigin = new(0f, 250f);

        [Tooltip("How far pieces fly out (canvas units).")]
        [SerializeField] private Vector2 _burstRadius = new(520f, 420f);

        [Tooltip("How far pieces fall after the burst (canvas units).")]
        [SerializeField, Min(0f)] private float _fallDistance = 900f;

        [Tooltip("Seconds of the burst + fall.")]
        [SerializeField, Min(0.1f)] private float _confettiDuration = 1.6f;

        [Tooltip("Colours picked for the pieces.")]
        [SerializeField] private Color[] _confettiColors = { Color.red, Color.yellow, Color.cyan, Color.magenta, Color.green };

        [Header("Stars")]
        [Tooltip("Stars that pop in one after the other (left to right) when the screen opens. Empty = no stars.")]
        [SerializeField] private RectTransform[] _stars = Array.Empty<RectTransform>();

        [Tooltip("Seconds before the first star pops in (lets the screen open first).")]
        [SerializeField, Min(0f)] private float _starDelay = 0.2f;

        [Tooltip("Seconds between two stars.")]
        [SerializeField, Min(0f)] private float _starStep = 0.14f;

        [Tooltip("Seconds one star takes to pop in.")]
        [SerializeField, Min(0.01f)] private float _starDuration = 0.35f;

        private Sequence _confettiSequence;
        private Sequence _starSequence;
        private Image[] _confettiImages = Array.Empty<Image>();

        public event Action NextPressed;

        private void Awake()
        {
            _nextButton.onClick.AddListener(HandleNext);
            _confettiImages = new Image[_confetti.Length];
            for (int i = 0; i < _confetti.Length; i++)
            {
                _confettiImages[i] = _confetti[i].GetComponent<Image>();
            }
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            _confettiSequence?.Kill();
            _starSequence?.Kill();
            _nextButton.onClick.RemoveListener(HandleNext);
        }

        public void Show()
        {
            ShowScreen();
            PlayConfetti();
            PlayStars();
        }

        private void PlayStars()
        {
            _starSequence?.Kill();
            _starSequence = DOTween.Sequence().SetUpdate(true);
            for (int i = 0; i < _stars.Length; i++)
            {
                _stars[i].localScale = Vector3.zero;
                _starSequence.Insert(_starDelay + (i * _starStep), _stars[i].DOScale(Vector3.one, _starDuration).SetEase(Ease.OutBack));
            }
        }

        private void PlayConfetti()
        {
            _confettiSequence?.Kill();
            _confettiSequence = DOTween.Sequence().SetUpdate(true);
            for (int i = 0; i < _confetti.Length; i++)
            {
                RectTransform piece = _confetti[i];
                Image image = _confettiImages[i];
                Color color = _confettiColors.Length > 0 ? _confettiColors[i % _confettiColors.Length] : Color.white;
                image.color = color;
                piece.anchoredPosition = _burstOrigin;
                piece.localRotation = Quaternion.identity;
                piece.localScale = Vector3.one;

                float angle = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                Vector2 burst = _burstOrigin + new Vector2(Mathf.Cos(angle) * _burstRadius.x, Mathf.Sin(angle) * _burstRadius.y)
                    * UnityEngine.Random.Range(0.4f, 1f);
                float burstTime = _confettiDuration * 0.3f;
                float fallTime = _confettiDuration - burstTime;

                _confettiSequence.Insert(0f, piece.DOAnchorPos(burst, burstTime).SetEase(Ease.OutCubic));
                _confettiSequence.Insert(burstTime, piece.DOAnchorPosY(burst.y - _fallDistance, fallTime).SetEase(Ease.InQuad));
                _confettiSequence.Insert(0f, piece.DOLocalRotate(new Vector3(0f, 0f, UnityEngine.Random.Range(-720f, 720f)), _confettiDuration, RotateMode.FastBeyond360));
                _confettiSequence.Insert(burstTime + (fallTime * 0.5f), image.DOFade(0f, fallTime * 0.5f));
            }
        }

        private void HandleNext() => NextPressed?.Invoke();
    }
}
