using DG.Tweening;
using UnityEngine;

namespace ThreadPuzzle.Gameplay
{
    /// <summary>
    /// Dark "?" shroud over a mystery spool: hides its colour and count while it waits in the tray. When the spool
    /// reaches the front of its column the shroud flies off like a cloth (rises, twists, narrows and stretches,
    /// then vanishes). Lives on the spool root (not the spinning part); one per spool prefab.
    /// </summary>
    public sealed class MysteryCover : MonoBehaviour
    {
        [Header("Fly Off")]
        [Tooltip("Metres the cover rises (spool local up) as it flies off.")]
        [SerializeField] private float _rise = 0.6f;

        [Tooltip("Seconds the fly-off takes.")]
        [SerializeField, Min(0.01f)] private float _duration = 0.42f;

        [Tooltip("Degrees the cover twists around the spool axis while flying off (cloth whipping away).")]
        [SerializeField] private float _twist = 70f;

        [Tooltip("Width (X/Z scale) the cover shrinks to as it leaves - small = it gathers up like cloth.")]
        [SerializeField, Min(0f)] private float _endWidth = 0.15f;

        [Tooltip("Height (Y scale) the cover stretches to as it leaves.")]
        [SerializeField, Min(0f)] private float _endHeight = 1.4f;

        private Sequence _tween;
        private Vector3 _restPosition;
        private Quaternion _restRotation;
        private Vector3 _restScale;
        private TweenCallback _onFinished;
        private bool _captured;

        /// <summary>True while the spool's colour is hidden. Runtime state.</summary>
        public bool IsCovered { get; private set; }

        private void Awake() => CaptureRest();

        private void OnDestroy() => _tween?.Kill();

        /// <summary>Shows the shroud at rest (spool spawned as a mystery).</summary>
        public void Cover()
        {
            ResetPose();
            IsCovered = true;
            gameObject.SetActive(true);
        }

        /// <summary>No shroud (normal spool, or a mystery that starts at the front).</summary>
        public void Hide()
        {
            ResetPose();
            IsCovered = false;
            gameObject.SetActive(false);
        }

        /// <summary>Flies the shroud off after a delay; onStart fires the moment it starts lifting (show the spool then).</summary>
        public void Reveal(float delay, TweenCallback onStart)
        {
            if (!IsCovered)
            {
                return;
            }

            IsCovered = false;
            _tween?.Kill();
            Vector3 endScale = new(_restScale.x * _endWidth, _restScale.y * _endHeight, _restScale.z * _endWidth);
            _tween = DOTween.Sequence()
                .AppendInterval(delay)
                .AppendCallback(onStart)
                .Append(transform.DOLocalMove(_restPosition + (Vector3.up * _rise), _duration).SetEase(Ease.OutQuad))
                .Join(transform.DOScale(endScale, _duration).SetEase(Ease.InQuad))
                .Join(transform.DOLocalRotate(new Vector3(0f, _twist, 0f), _duration, RotateMode.LocalAxisAdd).SetEase(Ease.OutQuad))
                .OnComplete(_onFinished);
        }

        private void Finish()
        {
            _tween = null;
            ResetPose();
            gameObject.SetActive(false);
        }

        /// <summary>Remembers the prefab pose once (Awake does not run while the cover starts inactive).</summary>
        private void CaptureRest()
        {
            if (_captured)
            {
                return;
            }

            _captured = true;
            _restPosition = transform.localPosition;
            _restRotation = transform.localRotation;
            _restScale = transform.localScale;
            _onFinished = Finish;
        }

        private void ResetPose()
        {
            CaptureRest();
            _tween?.Kill();
            _tween = null;
            transform.SetLocalPositionAndRotation(_restPosition, _restRotation);
            transform.localScale = _restScale;
        }
    }
}
