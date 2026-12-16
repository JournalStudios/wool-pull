using DG.Tweening;
using UnityEngine;

namespace ThreadPuzzle.Tutorial
{
    /// <summary>
    /// Pointing hand on the HUD that follows a 3D target (spool / cube) on screen and taps up and down. Runs only while
    /// shown; the object starts inactive in the scene.
    /// </summary>
    public sealed class TutorialHand : MonoBehaviour
    {
        [Tooltip("The hand image that bobs (child of this object; its fingertip sits on this object's pivot).")]
        [SerializeField] private RectTransform _hand;

        [Tooltip("Pixels the hand moves while tapping.")]
        [SerializeField, Min(0f)] private float _bob = 28f;

        [Tooltip("Seconds per tap.")]
        [SerializeField, Min(0.05f)] private float _bobPeriod = 0.55f;

        private RectTransform _rect;
        private RectTransform _canvasRect;
        private Camera _camera;
        private Transform _target;
        private Tween _bobTween;
        private Vector2 _handRest;

        private void Awake()
        {
            _rect = (RectTransform)transform;
            Canvas canvas = GetComponentInParent<Canvas>();
            _canvasRect = canvas != null ? (RectTransform)canvas.transform : null;
            _handRest = _hand.anchoredPosition;
        }

        private void OnDestroy() => _bobTween?.Kill();

        public void Point(Transform target, Camera worldCamera)
        {
            _target = target;
            _camera = worldCamera;
            gameObject.SetActive(true);
            Follow();
            _bobTween?.Kill();
            _hand.anchoredPosition = _handRest;
            _bobTween = _hand.DOAnchorPos(_handRest + new Vector2(_bob, -_bob), _bobPeriod * 0.5f)
                .SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo);
        }

        public void Hide()
        {
            _bobTween?.Kill();
            _bobTween = null;
            _target = null;
            gameObject.SetActive(false);
        }

        private void LateUpdate() => Follow();

        private void Follow()
        {
            if (_target == null || _camera == null || _canvasRect == null || !_target.gameObject.activeInHierarchy)
            {
                return;
            }

            Vector3 screen = _camera.WorldToScreenPoint(_target.position);
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRect, screen, null, out Vector2 local))
            {
                _rect.anchoredPosition = local;
            }
        }
    }
}
