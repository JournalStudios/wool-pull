using DG.Tweening;
using UnityEngine;

namespace ThreadPuzzle.Gameplay
{
    /// <summary>
    /// One socket of the rack (pooled). Besides sitting still it can slide to a new place when the rack re-centres and drop
    /// in from above when a slot is added: it falls, lands with a squash and then tells its owner (sparkles / haptic there).
    /// </summary>
    public sealed class RackSocket : MonoBehaviour
    {
        [Header("New slot drops in")]
        [Tooltip("Metres above its place where a new socket appears.")]
        [SerializeField, Min(0f)] private float _dropHeight = 1.15f;

        [Tooltip("Seconds of the fall.")]
        [SerializeField, Min(0.01f)] private float _dropTime = 0.3f;

        [Tooltip("Size at the start of the fall (1 = full size); it grows while it falls.")]
        [SerializeField, Range(0.1f, 1f)] private float _dropStartScale = 0.5f;

        [Tooltip("How much it flattens out when it lands (0.2 = 20 % wider for a blink).")]
        [SerializeField, Min(0f)] private float _landSquash = 0.22f;

        [Tooltip("Seconds of the landing wobble.")]
        [SerializeField, Min(0.01f)] private float _landTime = 0.32f;

        private Tween _tween;
        private Vector3 _restScale;
        private bool _captured;

        private void OnDisable() => Rest();

        private void OnDestroy() => _tween?.Kill();

        /// <summary>Puts it in place at once (level start).</summary>
        public void Place(Vector3 position, Quaternion rotation)
        {
            Rest();
            transform.SetPositionAndRotation(position, rotation);
        }

        /// <summary>The rack re-centred: slides over together with the spools.</summary>
        public void SlideTo(Vector3 position, Quaternion rotation, float duration)
        {
            Rest();
            transform.rotation = rotation;
            _tween = transform.DOMove(position, duration).SetEase(Ease.OutQuad);
        }

        /// <summary>A new slot: falls into place and lands with a squash; onLanded fires at the moment it touches down.</summary>
        public void DropIn(Vector3 position, Quaternion rotation, TweenCallback onLanded)
        {
            Rest();
            transform.SetPositionAndRotation(position + (Vector3.up * _dropHeight), rotation);
            transform.localScale = _restScale * _dropStartScale;
            Vector3 squash = new(_restScale.x * _landSquash, 0f, _restScale.z * _landSquash);
            _tween = DOTween.Sequence()
                .Append(transform.DOMove(position, _dropTime).SetEase(Ease.InQuad))
                .Join(transform.DOScale(_restScale, _dropTime).SetEase(Ease.OutQuad))
                .AppendCallback(onLanded)
                .Append(transform.DOPunchScale(squash, _landTime, 5, 0.55f));
        }

        private void Rest()
        {
            if (!_captured)
            {
                _captured = true;
                _restScale = transform.localScale;
            }

            _tween?.Kill();
            _tween = null;
            transform.localScale = _restScale;
        }
    }
}
