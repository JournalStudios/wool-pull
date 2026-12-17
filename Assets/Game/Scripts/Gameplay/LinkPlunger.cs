using DG.Tweening;
using UnityEngine;

namespace ThreadPuzzle.Gameplay
{
    /// <summary>
    /// Red rubber plunger stuck on a linked spool's top disc, on the side of its partner; the rope is tied to its top. When
    /// the rope has snapped it pops off and shrinks away. Pure view: LinkRope shows / hides it.
    /// </summary>
    public sealed class LinkPlunger : MonoBehaviour
    {
        [Tooltip("Where the rope is tied: the very top of the plunger.")]
        [SerializeField] private Transform _ropePoint;

        [Tooltip("Rope knot around the plunger's top (gets the rope's colour).")]
        [SerializeField] private Renderer[] _knot;

        [Header("Pop off")]
        [Tooltip("Metres it jumps up when the rope has snapped.")]
        [SerializeField, Min(0f)] private float _popHeight = 0.16f;

        [Tooltip("Seconds of that jump (it swells a little meanwhile).")]
        [SerializeField, Min(0.01f)] private float _popTime = 0.14f;

        [Tooltip("Size at the top of the jump (1.25 = 25 % bigger).")]
        [SerializeField, Min(1f)] private float _popScale = 1.25f;

        [Tooltip("Seconds it takes to shrink away after the jump.")]
        [SerializeField, Min(0.01f)] private float _shrinkTime = 0.18f;

        private Vector3 _restPosition;
        private Vector3 _restAngles;
        private Vector3 _restScale;
        private Sequence _pop;
        private TweenCallback _onGone;
        private bool _captured;

        /// <summary>World point the rope is tied to.</summary>
        public Vector3 TiePoint => _ropePoint.position;

        private void OnDestroy() => _pop?.Kill();

        /// <summary>Sticks it on the disc, on the right side (partner to the right) or mirrored on the left side.</summary>
        public void Show(bool partnerOnRight)
        {
            Capture();
            _pop?.Kill();
            float side = partnerOnRight ? 1f : -1f;
            transform.localPosition = new Vector3(_restPosition.x * side, _restPosition.y, _restPosition.z);
            transform.localEulerAngles = new Vector3(_restAngles.x, _restAngles.y * side, _restAngles.z * side);
            transform.localScale = _restScale;
            gameObject.SetActive(true);
        }

        public void Hide(bool animated)
        {
            _pop?.Kill();
            if (!animated || !gameObject.activeInHierarchy)
            {
                gameObject.SetActive(false);
                return;
            }

            _onGone ??= () => gameObject.SetActive(false);
            _pop = DOTween.Sequence()
                .Append(transform.DOLocalMoveY(transform.localPosition.y + _popHeight, _popTime).SetEase(Ease.OutQuad))
                .Join(transform.DOScale(_restScale * _popScale, _popTime).SetEase(Ease.OutBack))
                .Append(transform.DOScale(Vector3.zero, _shrinkTime).SetEase(Ease.InBack))
                .OnComplete(_onGone);
        }

        public void PaintKnot(MaterialPropertyBlock color)
        {
            for (int i = 0; i < _knot.Length; i++)
            {
                _knot[i].SetPropertyBlock(color);
            }
        }

        /// <summary>The pose set in the Spool prefab is the one for a partner on the right.</summary>
        private void Capture()
        {
            if (_captured)
            {
                return;
            }

            _captured = true;
            _restPosition = transform.localPosition;
            _restAngles = transform.localEulerAngles;
            _restScale = transform.localScale;
        }
    }
}
