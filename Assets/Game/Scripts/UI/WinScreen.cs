using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace ThreadPuzzle.UI
{
    /// <summary>
    /// Canvas_Win: "WELL DONE!" + Continue, played as a small show (all real time): light rays turn slowly behind the
    /// spools, the stars pop in one by one with a sparkle each, two confetti cannons fire from the bottom corners, then a
    /// few fireworks burst up high. Every beat raises an event; sounds and haptics are GameFeedback's job.
    /// </summary>
    public sealed class WinScreen : UIScreen
    {
        private const float Up = 90f;
        private const float HalfTurn = 180f;
        private const float FullTurn = 360f;
        private const int Forever = -1;

        [Header("Win")]
        [Tooltip("Loads the next level.")]
        [SerializeField] private Button _nextButton;

        [Tooltip("Shows the coins won, e.g. '+20'. Empty = no reward line.")]
        [SerializeField] private TMPro.TMP_Text _rewardText;

        [Tooltip("The coin picture of the reward line: on CONTINUE the coins fly from here into the coin bar.")]
        [SerializeField] private RectTransform _rewardIcon;

        [Header("Light rays")]
        [Tooltip("Big rays behind the spools.")]
        [SerializeField] private RectTransform _raysBig;

        [Tooltip("Seconds the big rays take for one full turn. Higher = calmer.")]
        [SerializeField, Min(1f)] private float _raysBigPeriod = 26f;

        [Tooltip("Thin rays on top; they turn the other way so the light shimmers.")]
        [SerializeField] private RectTransform _raysSmall;

        [Tooltip("Seconds the thin rays take for one full turn (the other way).")]
        [SerializeField, Min(1f)] private float _raysSmallPeriod = 17f;

        [Tooltip("Soft light right behind the spools; it breathes.")]
        [SerializeField] private RectTransform _glow;

        [Tooltip("Size of the soft light at the top of a breath (1 = no breathing).")]
        [SerializeField, Min(1f)] private float _glowBreath = 1.1f;

        [Tooltip("Seconds of one breath in.")]
        [SerializeField, Min(0.1f)] private float _glowPeriod = 1.6f;

        [Header("Stars")]
        [Tooltip("Stars that pop in one after the other (left to right) when the screen opens. Empty = no stars.")]
        [SerializeField] private RectTransform[] _stars = Array.Empty<RectTransform>();

        [Tooltip("Seconds before the first star pops in (lets the screen open first).")]
        [SerializeField, Min(0f)] private float _starDelay = 0.3f;

        [Tooltip("Seconds between two stars.")]
        [SerializeField, Min(0f)] private float _starStep = 0.24f;

        [Tooltip("Seconds one star takes to pop in.")]
        [SerializeField, Min(0.01f)] private float _starDuration = 0.35f;

        [Tooltip("Sparkle around a star as it lands.")]
        [SerializeField] private ConfettiStyle _starSparkle = new();

        [Tooltip("Colours of the star sparkles (gold / cream).")]
        [SerializeField] private Color[] _sparkleColors = { new(1f, 0.86f, 0.3f), new(1f, 0.97f, 0.82f) };

        [Header("Celebration")]
        [Tooltip("Draws every party piece (one graphic).")]
        [SerializeField] private UiConfetti _party;

        [Tooltip("Yarn colours of the confetti and fireworks.")]
        [SerializeField] private Color[] _partyColors = { Color.magenta, Color.cyan, Color.yellow };

        [Tooltip("Paper shot by each cannon.")]
        [SerializeField] private ConfettiStyle _cannon = new();

        [Tooltip("Seconds after the screen opens when the cannons fire (right after the last star).")]
        [SerializeField, Min(0f)] private float _cannonDelay = 1.05f;

        [Tooltip("Times this screen's own cannons fire in a row. 0 = none: the HUD already fired the confetti at the moment of the win.")]
        [SerializeField, Range(0, 3)] private int _cannonVolleys;

        [Tooltip("Seconds between two volleys.")]
        [SerializeField, Min(0.05f)] private float _cannonVolleyStep = 0.3f;

        [Tooltip("Left cannon's mouth, canvas pixels from the screen centre. The right one is mirrored.")]
        [SerializeField] private Vector2 _cannonOrigin = new(-470f, -760f);

        [Tooltip("Angle the left cannon shoots at, degrees above the ground (90 = straight up). The right one is mirrored.")]
        [SerializeField, Range(30f, 90f)] private float _cannonAngle = 72f;

        [Tooltip("Sparks of one firework.")]
        [SerializeField] private ConfettiStyle _firework = new();

        [Tooltip("Where the fireworks burst, canvas pixels from the screen centre, in firing order.")]
        [SerializeField] private Vector2[] _fireworkPoints = { new(-300f, 830f), new(310f, 880f), new(0f, 930f) };

        [Tooltip("Seconds after the screen opens when the first firework bursts.")]
        [SerializeField, Min(0f)] private float _fireworkDelay = 1.6f;

        [Tooltip("Seconds between two fireworks.")]
        [SerializeField, Min(0.05f)] private float _fireworkStep = 0.55f;

        private Sequence _show;
        private Tween _bigTurn;
        private Tween _smallTurn;
        private Tween _breath;

        public event Action NextPressed;

        /// <summary>A star landed (0 = first). Sound / haptic hook.</summary>
        public event Action<int> StarPopped;

        /// <summary>The confetti cannons fired (once per volley). Sound / haptic hook.</summary>
        public event Action ConfettiFired;

        /// <summary>A firework burst (0 = first). Sound hook.</summary>
        public event Action<int> FireworkBurst;

        private void Awake() => _nextButton.onClick.AddListener(HandleNext);

        protected override void OnDestroy()
        {
            base.OnDestroy();
            StopShow();
            _nextButton.onClick.RemoveListener(HandleNext);
        }

        // Hide() only switches the canvas off: nothing may keep turning behind a closed screen.
        private void OnDisable() => StopShow();

        /// <summary>Coins this win paid (set before Show).</summary>
        public void SetReward(int coins)
        {
            if (_rewardText != null)
            {
                _rewardText.SetText("+{0}", coins);
            }
        }

        /// <summary>Where the won coins start their flight (the reward line's coin).</summary>
        public RectTransform RewardSource => _rewardIcon != null ? _rewardIcon : (RectTransform)_nextButton.transform;

        /// <summary>CONTINUE was pressed and the coins fly: the reward line goes (it turned into the coins), the button waits.</summary>
        public void BeginCoinFly()
        {
            _nextButton.interactable = false;
            SetRewardVisible(false);
        }

        private void SetRewardVisible(bool value)
        {
            if (_rewardText != null)
            {
                _rewardText.gameObject.SetActive(value);
            }

            if (_rewardIcon != null)
            {
                _rewardIcon.gameObject.SetActive(value);
            }
        }

        public void Show()
        {
            _nextButton.interactable = true;
            SetRewardVisible(true);
            ShowScreen();
            StopShow();
            StartLight();
            _show = DOTween.Sequence().SetUpdate(true);
            for (int i = 0; i < _stars.Length; i++)
            {
                int index = i;
                RectTransform star = _stars[i];
                star.localScale = Vector3.zero;
                float at = _starDelay + (i * _starStep);
                _show.Insert(at, star.DOScale(Vector3.one, _starDuration).SetEase(Ease.OutBack));
                _show.InsertCallback(at + (_starDuration * 0.5f), () => PopStar(index));
            }

            if (_party == null)
            {
                return;
            }

            for (int i = 0; i < _cannonVolleys; i++)
            {
                _show.InsertCallback(_cannonDelay + (i * _cannonVolleyStep), FireCannons);
            }

            for (int i = 0; i < _fireworkPoints.Length; i++)
            {
                int index = i;
                _show.InsertCallback(_fireworkDelay + (i * _fireworkStep), () => BurstFirework(index));
            }
        }

        private void StartLight()
        {
            if (_raysBig != null)
            {
                _bigTurn = Turn(_raysBig, -FullTurn, _raysBigPeriod);
            }

            if (_raysSmall != null)
            {
                _smallTurn = Turn(_raysSmall, FullTurn, _raysSmallPeriod);
            }

            if (_glow != null)
            {
                _glow.localScale = Vector3.one;
                _breath = _glow.DOScale(Vector3.one * _glowBreath, _glowPeriod).SetEase(Ease.InOutSine).SetLoops(Forever, LoopType.Yoyo).SetUpdate(true);
            }
        }

        private static Tween Turn(RectTransform rays, float degrees, float period)
        {
            rays.localRotation = Quaternion.identity;
            return rays.DOLocalRotate(new Vector3(0f, 0f, degrees), period, RotateMode.FastBeyond360)
                .SetEase(Ease.Linear).SetLoops(Forever, LoopType.Restart).SetUpdate(true);
        }

        private void StopShow()
        {
            _show?.Kill();
            _bigTurn?.Kill();
            _smallTurn?.Kill();
            _breath?.Kill();
            _show = null;
            _bigTurn = _smallTurn = _breath = null;
            if (_party != null)
            {
                _party.Clear();
            }
        }

        private void PopStar(int index)
        {
            if (_party != null)
            {
                _party.Emit(_starSparkle, PartyPoint(_stars[index].position), Up, _sparkleColors, 0, _sparkleColors.Length);
            }

            StarPopped?.Invoke(index);
        }

        private void FireCannons()
        {
            _party.Emit(_cannon, _cannonOrigin, _cannonAngle, _partyColors, 0, _partyColors.Length);
            _party.Emit(_cannon, new Vector2(-_cannonOrigin.x, _cannonOrigin.y), HalfTurn - _cannonAngle, _partyColors, 0, _partyColors.Length);
            ConfettiFired?.Invoke();
        }

        /// <summary>Each firework is one yarn colour: the next in the list.</summary>
        private void BurstFirework(int index)
        {
            _party.Emit(_firework, _fireworkPoints[index], Up, _partyColors, index, 1);
            FireworkBurst?.Invoke(index);
        }

        /// <summary>A world point (a star) in the party graphic's own space.</summary>
        private Vector2 PartyPoint(Vector3 world) => _party.rectTransform.InverseTransformPoint(world);

        private void HandleNext() => NextPressed?.Invoke();
    }
}
