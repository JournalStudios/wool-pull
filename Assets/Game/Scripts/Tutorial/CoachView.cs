using System;
using DG.Tweening;
using ThreadPuzzle.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ThreadPuzzle.Tutorial
{
    /// <summary>
    /// Canvas_Coach (inactive until shown): the screen dims with a breathing spotlight fitted to one spool
    /// (<see cref="SpotlightDim"/>), a hand taps on it with a ripple under the fingertip and a banner above says what to do.
    /// Only taps inside the spotlight reach the game. Follows the spool on screen while shown. Zero allocation per frame.
    /// </summary>
    public sealed class CoachView : MonoBehaviour
    {
        private const float Hidden = 0f;
        private const float Visible = 1f;
        private const float Half = 0.5f;
        private const int Forever = -1;
        private const int BoxCorners = 8;

        [Header("Wiring")]
        [Tooltip("This canvas' own RectTransform: hand, banner and spotlight are placed in its space.")]
        [SerializeField] private RectTransform _canvasRect;

        [Tooltip("Full-screen dim that cuts the spotlight.")]
        [SerializeField] private SpotlightDim _dim;

        [Tooltip("Fades the hand + banner in and out together.")]
        [SerializeField] private CanvasGroup _group;

        [Tooltip("Moved onto the spool every frame; the hand and ripple are its children.")]
        [SerializeField] private RectTransform _pointer;

        [Tooltip("The hand image (child of Pointer). Its pivot is the fingertip.")]
        [SerializeField] private RectTransform _hand;

        [Tooltip("Ring that spreads from the fingertip on each tap (child of Pointer).")]
        [SerializeField] private Graphic _ripple;

        [Tooltip("Banner (speech bubble); its pivot is the tip of its tail.")]
        [SerializeField] private RectTransform _banner;

        [Tooltip("Text on the banner.")]
        [SerializeField] private TMP_Text _label;

        [Header("Spotlight (spool-local units)")]
        [Tooltip("Centre of the box around the spool, in the spool's own space. The spotlight is fitted to this box as the camera sees it.")]
        [SerializeField] private Vector3 _boxCentre = Vector3.zero;

        [Tooltip("Half size of that box (metres). Make the spotlight wider with the Dim's Padding instead.")]
        [SerializeField] private Vector3 _boxExtents = new(0.26f, 0.265f, 0.26f);

        [Header("Placement")]
        [Tooltip("Where the fingertip lands, from the spool's centre, in the spool's own space (metres). Lower = the number on top stays readable.")]
        [SerializeField] private Vector3 _fingerOffset = new(0.04f, 0.02f, 0f);

        [Tooltip("Canvas pixels between the top of the spotlight and the tip of the banner's tail.")]
        [SerializeField, Min(0f)] private float _bannerGap = 36f;

        [Tooltip("Canvas pixels the banner keeps from the left / right screen edge.")]
        [SerializeField, Min(0f)] private float _screenMargin = 24f;

        [Header("Animation (real time)")]
        [Tooltip("Seconds the hand + banner take to fade in / out.")]
        [SerializeField, Min(0.01f)] private float _fadeTime = 0.25f;

        [Tooltip("Banner scale at the start of its pop-in.")]
        [SerializeField, Range(0.3f, 1f)] private float _bannerPopScale = 0.8f;

        [Tooltip("Canvas pixels the hand pulls back between two taps.")]
        [SerializeField, Min(0f)] private float _tapDistance = 44f;

        [Tooltip("Hand scale at the bottom of a tap (1 = no squash). Lower = stronger press feel.")]
        [SerializeField, Range(0.5f, 1f)] private float _tapScale = 0.88f;

        [Tooltip("Seconds of the press (down). The release takes the same.")]
        [SerializeField, Min(0.05f)] private float _tapTime = 0.28f;

        [Tooltip("Seconds the hand rests between two taps.")]
        [SerializeField, Min(0f)] private float _tapPause = 0.5f;

        [Tooltip("Seconds the ripple takes to spread and fade.")]
        [SerializeField, Min(0.05f)] private float _rippleTime = 0.5f;

        [Tooltip("Ripple size at the start (x its sprite size).")]
        [SerializeField, Min(0f)] private float _rippleStartScale = 0.2f;

        [Tooltip("Ripple size when it has faded (x its sprite size).")]
        [SerializeField, Min(0f)] private float _rippleEndScale = 0.72f;

        [Tooltip("Ripple opacity at the start.")]
        [SerializeField, Range(0f, 1f)] private float _rippleAlpha = 0.9f;

        private static readonly Vector2 PullBack = new Vector2(1f, -1f).normalized;

        private Transform _target;
        private RectTransform _button;
        private readonly Vector3[] _corners = new Vector3[4];
        private Camera _camera;
        private Tween _fade;
        private Tween _pop;
        private Tween _tap;
        private TweenCallback<float> _setTap;
        private Action _onDimClosed;
        private string _shownText;

        public bool IsShown => _target != null || _button != null;

        private void Awake()
        {
            _setTap = SetTap;
            _onDimClosed = HandleDimClosed;
        }

        private void OnDestroy()
        {
            _fade?.Kill();
            _pop?.Kill();
            _tap?.Kill();
        }

        /// <summary>Dims the screen, lights the spool and starts the tapping hand under the banner.</summary>
        public void Show(Transform spool, Camera worldCamera, string text)
        {
            if (spool == null || worldCamera == null)
            {
                return;
            }

            _target = spool;
            _button = null;
            _camera = worldCamera;
            Begin(text);
        }

        private void Begin(string text)
        {
            gameObject.SetActive(true);
            if (_shownText != text)
            {
                _shownText = text;
                _label.SetText(text);
            }

            Place();
            _dim.Open();
            KillTweens();
            _group.alpha = Hidden;
            _fade = _group.DOFade(Visible, _fadeTime).SetUpdate(true);
            _banner.localScale = Vector3.one * _bannerPopScale;
            _pop = _banner.DOScale(Vector3.one, _fadeTime + _fadeTime).SetEase(Ease.OutBack).SetUpdate(true);
            SetTap(0f);
            float cycle = _tapTime + _tapTime + Mathf.Max(_tapPause, _rippleTime - _tapTime);
            _tap = DOVirtual.Float(0f, cycle, cycle, _setTap).SetEase(Ease.Linear).SetLoops(Forever).SetUpdate(true);
        }

        /// <summary>Same show on a button of another canvas (a power-up): spotlight on it, hand tapping it, banner above.</summary>
        public void ShowOnButton(RectTransform button, string text)
        {
            if (button == null)
            {
                return;
            }

            _target = null;
            _button = button;
            Begin(text);
        }

        /// <summary>The player did it: everything fades away (taps already pass through). instant = gone at once (level unloaded).</summary>
        public void Hide(bool instant)
        {
            if (!gameObject.activeSelf)
            {
                return;
            }

            KillTweens();
            if (instant || !IsShown)
            {
                HandleDimClosed();
                return;
            }

            _fade = _group.DOFade(Hidden, _fadeTime).SetUpdate(true);
            _dim.Close(_onDimClosed);
        }

        private void HandleDimClosed()
        {
            KillTweens();
            _target = null;
            _button = null;
            gameObject.SetActive(false);
        }

        private void KillTweens()
        {
            _fade?.Kill();
            _pop?.Kill();
            _tap?.Kill();
            _fade = _pop = _tap = null;
        }

        private void LateUpdate() => Place();

        /// <summary>Fits the spotlight to the spool as the camera sees it and puts the hand and banner on it.</summary>
        private void Place()
        {
            if (_button != null)
            {
                PlaceOnButton();
                return;
            }

            if (_target == null || _camera == null)
            {
                return;
            }

            Vector2 min = new(float.MaxValue, float.MaxValue);
            Vector2 max = new(float.MinValue, float.MinValue);
            for (int i = 0; i < BoxCorners; i++)
            {
                Vector3 corner = _boxCentre + new Vector3(
                    (i & 1) == 0 ? -_boxExtents.x : _boxExtents.x,
                    (i & 2) == 0 ? -_boxExtents.y : _boxExtents.y,
                    (i & 4) == 0 ? -_boxExtents.z : _boxExtents.z);
                if (!TryToCanvas(_target.TransformPoint(corner), out Vector2 point))
                {
                    return;
                }

                min = Vector2.Min(min, point);
                max = Vector2.Max(max, point);
            }

            Vector2 centre = (min + max) * Half;
            _dim.Clear();
            _dim.AddHole(centre, (max - min) * Half);

            if (TryToCanvas(_target.TransformPoint(_fingerOffset), out Vector2 finger))
            {
                _pointer.anchoredPosition = finger;
            }

            float reach = Mathf.Max(0f, (_canvasRect.rect.width * Half) - (_banner.rect.width * Half) - _screenMargin);
            _banner.anchoredPosition = new Vector2(Mathf.Clamp(centre.x, -reach, reach), max.y + _dim.Padding.y + _bannerGap);
        }

        /// <summary>The button's own rectangle is the spotlight; the fingertip lands on its middle.</summary>
        private void PlaceOnButton()
        {
            _button.GetWorldCorners(_corners); // an overlay canvas: world corners are screen pixels
            Vector2 min = new(float.MaxValue, float.MaxValue);
            Vector2 max = new(float.MinValue, float.MinValue);
            for (int i = 0; i < _corners.Length; i++)
            {
                if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRect, _corners[i], null, out Vector2 point))
                {
                    return;
                }

                min = Vector2.Min(min, point);
                max = Vector2.Max(max, point);
            }

            Vector2 centre = (min + max) * Half;
            _dim.Clear();
            _dim.AddHole(centre, (max - min) * Half);
            _pointer.anchoredPosition = centre;
            float reach = Mathf.Max(0f, (_canvasRect.rect.width * Half) - (_banner.rect.width * Half) - _screenMargin);
            _banner.anchoredPosition = new Vector2(Mathf.Clamp(centre.x, -reach, reach), max.y + _dim.Padding.y + _bannerGap);
        }

        private bool TryToCanvas(Vector3 world, out Vector2 local)
        {
            Vector3 screen = _camera.WorldToScreenPoint(world);
            return RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRect, screen, null, out local);
        }

        /// <summary>One tap cycle by its clock (seconds): press, ripple + release, rest. Pure maths, so nothing stacks or allocates.</summary>
        private void SetTap(float time)
        {
            float press = time < _tapTime
                ? EaseOut(time / _tapTime)
                : 1f - EaseInOut(Mathf.Clamp01((time - _tapTime) / _tapTime));
            _hand.anchoredPosition = PullBack * (_tapDistance * (1f - press));
            _hand.localScale = Vector3.one * Mathf.Lerp(1f, _tapScale, press);

            float spread = Mathf.Clamp01((time - _tapTime) / _rippleTime);
            bool rippling = time >= _tapTime && spread < 1f;
            _ripple.transform.localScale = Vector3.one * Mathf.Lerp(_rippleStartScale, _rippleEndScale, EaseOut(spread));
            Color color = _ripple.color;
            color.a = rippling ? _rippleAlpha * (1f - spread) : Hidden;
            _ripple.color = color;
        }

        private static float EaseOut(float t) => 1f - ((1f - t) * (1f - t));

        private static float EaseInOut(float t) => t * t * (3f - (2f * t));
    }
}
