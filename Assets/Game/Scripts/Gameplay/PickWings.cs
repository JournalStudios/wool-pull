using DG.Tweening;
using UnityEngine;

namespace ThreadPuzzle.Gameplay
{
    /// <summary>
    /// The wings of a picked spool (the Pick power-up's icon is a spool with wings): they pop out as the spool takes
    /// off, beat while it flies to the rack and fold away as it lands. Off (inactive) the rest of the time.
    /// </summary>
    public sealed class PickWings : MonoBehaviour
    {
        [Tooltip("Left wing (it turns around its root on the spool).")]
        [SerializeField] private Transform _left;

        [Tooltip("Right wing.")]
        [SerializeField] private Transform _right;

        [Tooltip("Degrees a wing swings up and down from its rest pose.")]
        [SerializeField, Min(0f)] private float _beat = 28f;

        [Tooltip("Seconds of one beat (up or down).")]
        [SerializeField, Min(0.02f)] private float _beatTime = 0.09f;

        [Tooltip("Seconds the wings take to pop out / fold away.")]
        [SerializeField, Min(0.01f)] private float _popTime = 0.1f;

        private const int Forever = -1;

        private Sequence _show;
        private Tween _leftBeat;
        private Tween _rightBeat;
        private TweenCallback _off;
        private Vector3 _leftAngles;
        private Vector3 _rightAngles;
        private bool _captured;

        private void OnDestroy() => Stop();

        /// <summary>Wings out and beating for this many seconds, then they fold away.</summary>
        public void Fly(float duration)
        {
            Capture();
            Stop();
            gameObject.SetActive(true);
            transform.localScale = Vector3.zero;
            _left.localEulerAngles = _leftAngles + new Vector3(0f, 0f, -_beat);
            _right.localEulerAngles = _rightAngles + new Vector3(0f, 0f, _beat);
            _leftBeat = _left.DOLocalRotate(_leftAngles + new Vector3(0f, 0f, _beat), _beatTime).SetEase(Ease.InOutSine).SetLoops(Forever, LoopType.Yoyo);
            _rightBeat = _right.DOLocalRotate(_rightAngles + new Vector3(0f, 0f, -_beat), _beatTime).SetEase(Ease.InOutSine).SetLoops(Forever, LoopType.Yoyo);
            _show = DOTween.Sequence()
                .Append(transform.DOScale(Vector3.one, _popTime).SetEase(Ease.OutBack))
                .AppendInterval(Mathf.Max(0f, duration - _popTime - _popTime))
                .Append(transform.DOScale(Vector3.zero, _popTime).SetEase(Ease.InQuad))
                .OnComplete(_off);
        }

        public void Hide()
        {
            Stop();
            gameObject.SetActive(false);
        }

        private void Stop()
        {
            _show?.Kill();
            _leftBeat?.Kill();
            _rightBeat?.Kill();
            _show = null;
            _leftBeat = _rightBeat = null;
        }

        private void Capture()
        {
            if (_captured)
            {
                return;
            }

            _captured = true;
            _leftAngles = _left.localEulerAngles;
            _rightAngles = _right.localEulerAngles;
            _off = Hide;
        }
    }
}
