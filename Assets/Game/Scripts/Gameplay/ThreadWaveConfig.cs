using UnityEngine;

namespace ThreadPuzzle.Gameplay
{
    /// <summary>
    /// Wind wave on the pulled thread: a sideways wave that runs along the taut yarn toward the spool, like yarn
    /// moving in a breeze. Both ends (cube and spool) stay put. Shared by every ThreadLine, so one edit changes all.
    /// </summary>
    [CreateAssetMenu(fileName = "ThreadWave", menuName = "Thread Puzzle/Thread Wave Config")]
    public sealed class ThreadWaveConfig : ScriptableObject
    {
        [Header("Wave")]
        [Tooltip("Metres the thread swings sideways at its middle, like yarn in a breeze (a wave runs along it; both ends stay put). 0 = no wave. Bigger = more snake-like.")]
        [SerializeField, Min(0f)] private float _amplitude = 0.08f;

        [Tooltip("How many waves fit along the thread at once. 1 = one gentle bend, 2-3 = a wiggly snake.")]
        [SerializeField, Min(0f)] private float _count = 1.8f;

        [Tooltip("Waves per second running along the thread toward the spool. Bigger = faster wiggle.")]
        [SerializeField, Min(0f)] private float _speed = 1.1f;

        [Header("Gusts")]
        [Tooltip("Gusts per second: the wave slowly grows and fades so it never looks like a fixed loop. 0 = steady.")]
        [SerializeField, Min(0f)] private float _gustSpeed = 0.23f;

        [Tooltip("How much the gusts change the wave size (0 = steady, 1 = fades to nothing between gusts).")]
        [SerializeField, Range(0f, 1f)] private float _gustStrength = 0.35f;

        public float Amplitude => _amplitude;
        public float Count => _count;
        public float Speed => _speed;
        public float GustSpeed => _gustSpeed;
        public float GustStrength => _gustStrength;
    }
}
