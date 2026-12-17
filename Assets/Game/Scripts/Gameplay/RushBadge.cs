using DG.Tweening;
using TMPro;
using UnityEngine;

namespace ThreadPuzzle.Gameplay
{
    /// <summary>
    /// The alarm clock on a Rush spool with the moves it has left. It ticks (a small punch) every time another spool is
    /// sent, turns red and pulses when it is nearly out, rings when it hits 0 and pops away once its spool is safe on the
    /// rack. Pure view: the countdown itself lives in Spool.
    /// </summary>
    public sealed class RushBadge : MonoBehaviour
    {
        [Tooltip("The number on the clock face.")]
        [SerializeField] private TMP_Text _label;

        [Tooltip("From this many moves left the clock turns red and pulses.")]
        [SerializeField, Min(0)] private int _urgentAt = 2;

        [Tooltip("Number colour while there is time.")]
        [SerializeField] private Color _calmColor = new(0.24f, 0.08f, 0.2f);

        [Tooltip("Number colour when it is nearly out.")]
        [SerializeField] private Color _urgentColor = new(0.93f, 0.12f, 0.2f);

        [Tooltip("Scale punch on every tick (0.3 = 30 %).")]
        [SerializeField, Min(0f)] private float _tickPunch = 0.32f;

        [Tooltip("Seconds of that punch.")]
        [SerializeField, Min(0.01f)] private float _tickTime = 0.26f;

        [Tooltip("Size at the top of an urgent pulse (1 = no pulse).")]
        [SerializeField, Min(1f)] private float _urgentPulse = 1.16f;

        [Tooltip("Seconds of one urgent pulse (in or out).")]
        [SerializeField, Min(0.05f)] private float _urgentPeriod = 0.26f;

        [Tooltip("Degrees the clock rattles when it has run out.")]
        [SerializeField, Min(0f)] private float _ringAngle = 16f;

        [Tooltip("Seconds it takes to pop away when its spool reached the rack.")]
        [SerializeField, Min(0.01f)] private float _dismissTime = 0.22f;

        private const int Forever = -1;

        private Sequence _tween;
        private Vector3 _restScale;
        private Quaternion _restRotation;
        private TweenCallback _pulse;
        private TweenCallback _off;
        private bool _captured;
        private int _count;

        private void OnDestroy() => _tween?.Kill();

        /// <summary>Shows the clock with its start number (level start / pool reuse).</summary>
        public void Show(int count)
        {
            Rest();
            gameObject.SetActive(true);
            SetNumber(count);
        }

        public void Hide()
        {
            Rest();
            gameObject.SetActive(false);
        }

        /// <summary>One move gone: the number drops with a tick; nearly out = red pulse; 0 = it rings.</summary>
        public void SetCount(int count)
        {
            Rest();
            SetNumber(count);
            _tween = DOTween.Sequence().Append(transform.DOPunchScale(_restScale * _tickPunch, _tickTime, 6, 0.5f));
            if (count <= 0)
            {
                _tween.Append(transform.DOPunchRotation(new Vector3(0f, 0f, _ringAngle), _tickTime + _tickTime, 14, 0.9f).SetLoops(3));
            }
            else if (count <= _urgentAt)
            {
                _tween.AppendCallback(_pulse);
            }
        }

        /// <summary>The spool made it: the clock pops away.</summary>
        public void Dismiss()
        {
            if (!gameObject.activeSelf)
            {
                return;
            }

            Rest();
            _tween = DOTween.Sequence()
                .Append(transform.DOScale(_restScale * 1.3f, _dismissTime * 0.4f).SetEase(Ease.OutQuad))
                .Append(transform.DOScale(Vector3.zero, _dismissTime * 0.6f).SetEase(Ease.InBack))
                .OnComplete(_off);
        }

        private void Pulse()
        {
            _tween = DOTween.Sequence()
                .Append(transform.DOScale(_restScale * _urgentPulse, _urgentPeriod).SetEase(Ease.InOutSine))
                .SetLoops(Forever, LoopType.Yoyo);
        }

        private void SetNumber(int count)
        {
            _count = count;
            _label.SetText("{0}", Mathf.Max(0, count));
            _label.color = count <= _urgentAt ? _urgentColor : _calmColor;
        }

        private void Rest()
        {
            if (!_captured)
            {
                _captured = true;
                _restScale = transform.localScale;
                _restRotation = transform.localRotation;
                _pulse = Pulse;
                _off = Hide;
            }

            _tween?.Kill();
            _tween = null;
            transform.localScale = _restScale;
            transform.localRotation = _restRotation;
        }
    }
}
