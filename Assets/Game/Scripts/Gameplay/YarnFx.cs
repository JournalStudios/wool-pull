using UnityEngine;

namespace ThreadPuzzle.Gameplay
{
    /// <summary>
    /// Shared, pooled world-space effects (Emit only, no new systems): curly yarn fluff where cubes unravel, a puff of
    /// yarn dots where a full spool disappears, sparkles when a mystery cloth comes off and ice shards when a frozen spool breaks free. Many simultaneous effects =
    /// one update + one draw per system.
    /// </summary>
    public sealed class YarnFx : MonoBehaviour
    {
        [Tooltip("Curly fluff system (Play On Awake OFF, emission 0, world space).")]
        [SerializeField] private ParticleSystem _fluff;

        [Tooltip("Pop system: circle shape, solid dots fly outward and fade (Play On Awake OFF, emission 0, world space).")]
        [SerializeField] private ParticleSystem _popRing;

        [Tooltip("Sparkles of the mystery reveal (additive, Play On Awake OFF, emission 0, world space).")]
        [SerializeField] private ParticleSystem _sparkle;

        [Tooltip("Ice shards of a breaking ice block (Play On Awake OFF, emission 0, world space).")]
        [SerializeField] private ParticleSystem _iceShards;

        [Tooltip("Shards when an ice block breaks.")]
        [SerializeField, Min(0)] private int _iceBurst = 26;

        [Tooltip("Size of the cold flash behind the shards (metres). 0 = no flash.")]
        [SerializeField, Min(0f)] private float _iceFlashSize = 0.9f;

        [Tooltip("Colour of the cold flash.")]
        [SerializeField] private Color _iceFlashColor = new(0.55f, 0.85f, 1f);

        [Tooltip("Fluff curls per unravelled cube.")]
        [SerializeField, Min(0)] private int _cubeBurst = 3;

        [Tooltip("Dots when a full spool disappears.")]
        [SerializeField, Min(0)] private int _popBurst = 28;

        [Tooltip("Sparkles per mystery reveal.")]
        [SerializeField, Min(0)] private int _sparkleBurst = 14;

        [Tooltip("Metres above the spool where the reveal sparkles start (the spool is still sliding up to the front, so they are placed ahead of it).")]
        [SerializeField] private float _sparkleLift = 0.3f;

        [Tooltip("Size of the warm flash behind the sparkles (metres). 0 = no flash.")]
        [SerializeField, Min(0f)] private float _flashSize = 0.55f;

        [Tooltip("Seconds the warm flash lasts.")]
        [SerializeField, Min(0.01f)] private float _flashTime = 0.14f;

        [Tooltip("Colour of the warm flash.")]
        [SerializeField] private Color _flashColor = new(1f, 0.62f, 0.3f);

        [Tooltip("Metres the dots and sparkles are moved towards the camera, along the view ray (same place on screen), so the socket, spool and flying cloth never hide them.")]
        [SerializeField, Min(0f)] private float _towardsCamera = 0.9f;

        private const int One = 1;

        private Transform _eye;
        private ParticleSystem.EmitParams _emit;
        private ParticleSystem.EmitParams _plain;
        private ParticleSystem.EmitParams _flash;
        private ParticleSystem.EmitParams _coldFlash;

        private void Awake()
        {
            Camera view = Camera.main;
            _eye = view != null ? view.transform : null;
            _emit = new ParticleSystem.EmitParams { applyShapeToPosition = true };
            _plain = new ParticleSystem.EmitParams { applyShapeToPosition = true };
            _flash = new ParticleSystem.EmitParams
            {
                startSize = _flashSize, startLifetime = _flashTime, startColor = _flashColor, velocity = Vector3.zero
            };
            _coldFlash = new ParticleSystem.EmitParams
            {
                startSize = _iceFlashSize, startLifetime = _flashTime, startColor = _iceFlashColor, velocity = Vector3.zero
            };
        }

        public void CubeDone(Vector3 position, Color color) => Burst(_fluff, position, color, _cubeBurst);

        public void SpoolDone(Vector3 position, Color color) => Burst(_popRing, InFront(position), color, _popBurst);

        public void MysteryRevealed(Vector3 position)
        {
            if (_sparkle == null)
            {
                return;
            }

            position = InFront(position) + (Vector3.up * _sparkleLift);
            _plain.position = position;
            _sparkle.Emit(_plain, _sparkleBurst);
            if (_flashSize > 0f)
            {
                _flash.position = position;
                _sparkle.Emit(_flash, One);
            }
        }

        public void IceBroken(Vector3 position)
        {
            if (_iceShards == null)
            {
                return;
            }

            position = InFront(position);
            _plain.position = position;
            _iceShards.Emit(_plain, _iceBurst);
            if (_sparkle != null && _iceFlashSize > 0f)
            {
                _coldFlash.position = position;
                _sparkle.Emit(_coldFlash, One);
            }
        }

        private Vector3 InFront(Vector3 position) =>
            _eye != null ? Vector3.MoveTowards(position, _eye.position, _towardsCamera) : position;

        private void Burst(ParticleSystem system, Vector3 position, Color color, int count)
        {
            if (system == null || count <= 0)
            {
                return;
            }

            _emit.position = position;
            _emit.startColor = color;
            system.Emit(_emit, count);
        }
    }
}
