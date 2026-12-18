using UnityEngine;

namespace ThreadPuzzle.Gameplay
{
    /// <summary>
    /// Shared, pooled world-space effects (Emit only, no new systems): curly yarn fluff where cubes unravel, a puff of
    /// yarn dots where a full spool disappears, sparkles when a mystery cloth comes off, ice chips / shards when a frozen spool is hit / breaks free, a ring + gold sparkles on a new rack socket and under a picked spool. Many simultaneous effects =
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

        [Tooltip("Chips that fly off the ice each time its number drops (the ice still holds).")]
        [SerializeField, Min(0)] private int _iceChipBurst = 9;

        [Tooltip("Size of the small cold flash behind those chips (metres). 0 = no flash.")]
        [SerializeField, Min(0f)] private float _iceChipFlashSize = 0.5f;

        [Header("New rack slot")]
        [Tooltip("Dots that ring out when a new socket lands.")]
        [SerializeField, Min(0)] private int _slotBurst = 18;

        [Tooltip("Sparkles when a new socket lands.")]
        [SerializeField, Min(0)] private int _slotSparkles = 12;

        [Tooltip("Colour of the ring of dots around a new socket.")]
        [SerializeField] private Color _slotColor = new(1f, 0.9f, 0.6f);

        [Tooltip("Size of the gold flash on a new socket (metres). 0 = no flash.")]
        [SerializeField, Min(0f)] private float _slotFlashSize = 0.95f;

        [Header("Bomb spool")]
        [Tooltip("Dots that fly out when a bomb spool goes off.")]
        [SerializeField, Min(0)] private int _blastBurst = 30;

        [Tooltip("Colour of those dots.")]
        [SerializeField] private Color _blastColor = new(1f, 0.45f, 0.12f);

        [Tooltip("Size of the flash of a bomb going off (metres).")]
        [SerializeField, Min(0f)] private float _blastFlashSize = 1.6f;

        [Header("Pick power-up")]
        [Tooltip("Gold sparkles where a picked spool takes off and where it lands.")]
        [SerializeField, Min(0)] private int _pickSparkles = 10;

        [Tooltip("Colour of the gold flash under a new socket and a picked spool.")]
        [SerializeField] private Color _goldFlashColor = new(1f, 0.82f, 0.35f);

        [Header("Cubes / spools")]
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
        private ParticleSystem.EmitParams _chipFlash;
        private ParticleSystem.EmitParams _goldFlash;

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
            _chipFlash = _coldFlash;
            _chipFlash.startSize = _iceChipFlashSize;
            _goldFlash = _flash;
            _goldFlash.startColor = _goldFlashColor;
            _goldFlash.startSize = _slotFlashSize;
        }

        /// <summary>The ice lost a number but still holds: a few chips and a small cold flash.</summary>
        public void IceChipped(Vector3 position)
        {
            if (_iceShards == null)
            {
                return;
            }

            position = InFront(position);
            _plain.position = position;
            _iceShards.Emit(_plain, _iceChipBurst);
            if (_sparkle != null && _iceChipFlashSize > 0f)
            {
                _chipFlash.position = position;
                _sparkle.Emit(_chipFlash, One);
            }
        }

        /// <summary>A new rack socket landed: a ring of dots, sparkles and a gold flash.</summary>
        public void SlotAdded(Vector3 position)
        {
            position = InFront(position);
            Burst(_popRing, position, _slotColor, _slotBurst);
            Gold(position, _slotSparkles, _slotFlashSize);
        }

        /// <summary>A bomb spool went off: a ring of hot dots and a big orange flash.</summary>
        public void BombBlast(Vector3 position)
        {
            position = InFront(position);
            Burst(_popRing, position, _blastColor, _blastBurst);
            Gold(position, _slotSparkles, _blastFlashSize);
        }

        /// <summary>Where a picked spool takes off / lands.</summary>
        public void PickSparkle(Vector3 position) => Gold(InFront(position), _pickSparkles, _flashSize);

        private void Gold(Vector3 position, int sparkles, float flashSize)
        {
            if (_sparkle == null)
            {
                return;
            }

            _plain.position = position;
            _sparkle.Emit(_plain, sparkles);
            if (flashSize > 0f)
            {
                _goldFlash.position = position;
                _goldFlash.startSize = flashSize;
                _sparkle.Emit(_goldFlash, One);
            }
        }

        public void CubeDone(Vector3 position, Color color) => Burst(_fluff, position, color, _cubeBurst);

        public void SpoolDone(Vector3 position, Color color) => Burst(_popRing, InFront(position), color, _popBurst);

        /// <summary>A double colour spool pops: the same burst, half the dots in each of its two colours.</summary>
        public void SpoolDone(Vector3 position, Color first, Color second)
        {
            Vector3 at = InFront(position);
            int half = _popBurst / 2;
            Burst(_popRing, at, first, _popBurst - half);
            Burst(_popRing, at, second, half);
        }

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
