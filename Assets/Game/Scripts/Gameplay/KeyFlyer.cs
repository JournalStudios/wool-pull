using System;
using DG.Tweening;
using UnityEngine;

namespace ThreadPuzzle.Gameplay
{
    /// <summary>A gold key that jumps from a pulled key cube to the locked spool it opens (pooled; one per flight).</summary>
    public sealed class KeyFlyer : MonoBehaviour
    {
        [Tooltip("Jump height of the key's arc (metres).")]
        [SerializeField, Min(0f)] private float _jumpPower = 1.2f;

        [Tooltip("Seconds the key takes to reach the lock.")]
        [SerializeField, Min(0.05f)] private float _duration = 0.55f;

        [Tooltip("Full turns the key spins while flying.")]
        [SerializeField] private float _spins = 1f;

        private const float FullTurn = 360f;

        private Sequence _flight;
        private Action<KeyFlyer> _onArrive;
        private TweenCallback _arrived;

        /// <summary>Spool this key opens. Runtime state.</summary>
        public Spool Target { get; private set; }

        public float Duration => _duration;

        private void Awake() => _arrived = Arrive;

        private void OnDestroy() => _flight?.Kill();

        public void Fly(Vector3 from, Spool target, Action<KeyFlyer> onArrive)
        {
            Target = target;
            _onArrive = onArrive;
            _flight?.Kill();
            transform.SetPositionAndRotation(from, Quaternion.identity);
            _flight = DOTween.Sequence()
                .Append(transform.DOJump(target.transform.position, _jumpPower, 1, _duration).SetEase(Ease.InOutQuad))
                .Join(transform.DORotate(new Vector3(0f, _spins * FullTurn, 0f), _duration, RotateMode.FastBeyond360))
                .OnComplete(_arrived);
        }

        public void Stop()
        {
            _flight?.Kill();
            _flight = null;
            Target = null;
            _onArrive = null;
        }

        private void Arrive()
        {
            _flight = null;
            Action<KeyFlyer> done = _onArrive;
            _onArrive = null;
            done?.Invoke(this);
        }
    }
}
