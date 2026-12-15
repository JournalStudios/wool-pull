using UnityEngine;

namespace ThreadPuzzle.Gameplay
{
    /// <summary>
    /// Shared, pooled world-space effects (Emit only, no new systems): curly yarn fluff where cubes unravel,
    /// and a ring of yarn bits where a full spool pops. Many simultaneous effects = one update + one draw per system.
    /// </summary>
    public sealed class YarnFx : MonoBehaviour
    {
        [Tooltip("Curly fluff system (Play On Awake OFF, emission 0, world space).")]
        [SerializeField] private ParticleSystem _fluff;

        [Tooltip("Pop ring system: circle edge shape, bits fly outward (Play On Awake OFF, emission 0, world space).")]
        [SerializeField] private ParticleSystem _popRing;

        [Tooltip("Fluff curls per unravelled cube.")]
        [SerializeField, Min(0)] private int _cubeBurst = 3;

        [Tooltip("Bits in the ring when a full spool pops.")]
        [SerializeField, Min(0)] private int _popBurst = 28;

        private ParticleSystem.EmitParams _emit;

        private void Awake() => _emit = new ParticleSystem.EmitParams { applyShapeToPosition = true };

        public void CubeDone(Vector3 position, Color color) => Burst(_fluff, position, color, _cubeBurst);

        public void SpoolDone(Vector3 position, Color color) => Burst(_popRing, position, color, _popBurst);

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
