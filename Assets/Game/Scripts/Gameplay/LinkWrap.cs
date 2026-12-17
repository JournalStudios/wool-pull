using DG.Tweening;
using UnityEngine;

namespace ThreadPuzzle.Gameplay
{
    /// <summary>
    /// The rope wrapped round a linked spool's waist: a few turns of rope, with the long rope to its partner leaving on
    /// the partner's side. When the rope has snapped the turns drop off and shrink away. Pure view: LinkRope shows /
    /// hides it.
    /// </summary>
    public sealed class LinkWrap : MonoBehaviour
    {
        [Tooltip("Where the long rope leaves the wrap (on the side of a partner to the RIGHT; mirrored for one on the left).")]
        [SerializeField] private Transform _ropePoint;

        [Header("Comes off")]
        [Tooltip("Metres the wrap drops when the rope has snapped.")]
        [SerializeField, Min(0f)] private float _dropHeight = 0.12f;

        [Tooltip("Size it swells to first (1.15 = 15 % bigger): it comes loose.")]
        [SerializeField, Min(1f)] private float _looseScale = 1.18f;

        [Tooltip("Seconds of the swell.")]
        [SerializeField, Min(0.01f)] private float _looseTime = 0.1f;

        [Tooltip("Seconds it takes to drop and shrink away.")]
        [SerializeField, Min(0.01f)] private float _dropTime = 0.22f;

        private Vector3 _restPosition;
        private Vector3 _restScale;
        private Vector3 _restPoint;
        private Sequence _fall;
        private TweenCallback _onGone;
        private bool _captured;

        /// <summary>World point the long rope is tied to.</summary>
        public Vector3 TiePoint => _ropePoint.position;

        private void OnDestroy() => _fall?.Kill();

        /// <summary>Shows the wrap with the rope leaving toward a partner on the right (or mirrored, on the left).</summary>
        public void Show(bool partnerOnRight)
        {
            Capture();
            _fall?.Kill();
            transform.localPosition = _restPosition;
            transform.localScale = _restScale;
            _ropePoint.localPosition = new Vector3(partnerOnRight ? _restPoint.x : -_restPoint.x, _restPoint.y, _restPoint.z);
            gameObject.SetActive(true);
        }

        public void Hide(bool animated)
        {
            _fall?.Kill();
            if (!animated || !gameObject.activeInHierarchy)
            {
                gameObject.SetActive(false);
                return;
            }

            _onGone ??= () => gameObject.SetActive(false);
            _fall = DOTween.Sequence()
                .Append(transform.DOScale(_restScale * _looseScale, _looseTime).SetEase(Ease.OutQuad))
                .Append(transform.DOLocalMoveY(_restPosition.y - _dropHeight, _dropTime).SetEase(Ease.InQuad))
                .Join(transform.DOScale(Vector3.zero, _dropTime).SetEase(Ease.InQuad))
                .OnComplete(_onGone);
        }

        private void Capture()
        {
            if (_captured)
            {
                return;
            }

            _captured = true;
            _restPosition = transform.localPosition;
            _restScale = transform.localScale;
            _restPoint = _ropePoint.localPosition;
        }
    }
}
