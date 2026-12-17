using System;
using DG.Tweening;
using UnityEngine;

namespace ThreadPuzzle.Gameplay
{
    /// <summary>
    /// A gold key that leaves a key spool and opens a padlock (pooled; one per flight). It jumps over in an arc while it
    /// spins, lines up in front of the keyhole, slides in and turns - then the lock opens. It rides on the keyhole itself,
    /// so it still ends in the right place when the locked spool slides forward meanwhile.
    /// </summary>
    public sealed class KeyFlyer : MonoBehaviour
    {
        [Header("Flight")]
        [Tooltip("Jump height of the key's arc (metres).")]
        [SerializeField, Min(0f)] private float _jumpPower = 0.9f;

        [Tooltip("Seconds the key takes to reach the lock.")]
        [SerializeField, Min(0.05f)] private float _duration = 0.5f;

        [Tooltip("Full turns the key spins while flying.")]
        [SerializeField] private float _spins = 1f;

        [Tooltip("Key size at the top of its flight (1 = normal): it comes toward the player.")]
        [SerializeField, Min(1f)] private float _flyScale = 1.5f;

        [Header("Into the lock (keyhole space: Z points out of the lock)")]
        [Tooltip("Where the key stops in front of the keyhole before it goes in.")]
        [SerializeField] private Vector3 _hover = new(0.02f, -0.07f, 0.2f);

        [Tooltip("The key's pose in front of the keyhole and inside it (degrees).")]
        [SerializeField] private Vector3 _insertAngles = new(-35f, 180f, 0f);

        [Tooltip("Where the key rests once it is in the lock.")]
        [SerializeField] private Vector3 _inserted = new(0f, -0.015f, 0.06f);

        [Tooltip("Seconds the key takes to slide in.")]
        [SerializeField, Min(0.01f)] private float _insertTime = 0.14f;

        [Tooltip("Degrees the key turns in the lock.")]
        [SerializeField] private float _turn = 90f;

        [Tooltip("Seconds of that turn.")]
        [SerializeField, Min(0.01f)] private float _turnTime = 0.16f;

        private const float FullTurn = 360f;
        private const float Half = 0.5f;

        private Sequence _flight;
        private Action<KeyFlyer> _onArrive;
        private TweenCallback _arrived;
        private Transform _home;
        private Vector3 _restScale;
        private bool _captured;

        /// <summary>Spool this key opens. Runtime state.</summary>
        public Spool Target { get; private set; }

        private void Awake() => _arrived = Arrive;

        private void OnDestroy() => _flight?.Kill();

        /// <summary>Flies from a world point to the target's padlock after a delay, goes in and turns; then onArrive (open the lock).</summary>
        public void Fly(Vector3 from, Spool target, float delay, Action<KeyFlyer> onArrive)
        {
            if (!_captured)
            {
                _captured = true;
                _restScale = transform.localScale;
            }

            Target = target;
            _onArrive = onArrive;
            _flight?.Kill();
            _home = transform.parent;
            transform.SetPositionAndRotation(from, Quaternion.identity);
            transform.localScale = _restScale;
            transform.SetParent(target.LockPoint, true);
            Vector3 size = transform.localScale;
            Quaternion pose = Quaternion.Euler(_insertAngles);
            float settle = _duration * 0.3f;
            _flight = DOTween.Sequence()
                .AppendInterval(delay)
                .Append(transform.DOLocalJump(_hover, _jumpPower, 1, _duration).SetEase(Ease.InOutQuad))
                .Join(transform.DOLocalRotate(new Vector3(0f, _spins * FullTurn, 0f), _duration - settle, RotateMode.FastBeyond360))
                .Join(transform.DOScale(size * _flyScale, _duration * Half).SetEase(Ease.OutQuad))
                .Insert(delay + (_duration * Half), transform.DOScale(size, _duration * Half).SetEase(Ease.InQuad))
                .Insert(delay + _duration - settle, transform.DOLocalRotateQuaternion(pose, settle).SetEase(Ease.OutQuad))
                .Append(transform.DOLocalMove(_inserted, _insertTime).SetEase(Ease.InQuad))
                .Append(transform.DOLocalRotateQuaternion(pose * Quaternion.Euler(0f, 0f, _turn), _turnTime).SetEase(Ease.InOutQuad))
                .OnComplete(_arrived);
        }

        /// <summary>Back to how it lies in the pool (level unloaded, or it has arrived).</summary>
        public void Stop()
        {
            _flight?.Kill();
            _flight = null;
            Target = null;
            _onArrive = null;
            if (_home != null)
            {
                transform.SetParent(_home, false);
                _home = null;
            }

            if (_captured)
            {
                transform.localScale = _restScale;
            }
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
