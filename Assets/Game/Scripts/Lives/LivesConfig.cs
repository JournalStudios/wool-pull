using UnityEngine;

namespace ThreadPuzzle.Lives
{
    /// <summary>Lives tuning (same numbers as Sand Truck): how many, how fast they come back, what a refill costs.</summary>
    [CreateAssetMenu(fileName = "LivesConfig", menuName = "Thread Puzzle/Lives Config")]
    public sealed class LivesConfig : ScriptableObject
    {
        [Header("Lives")]
        [Tooltip("Most lives the player can hold. A full refill fills up to this. Lives never regenerate above it.")]
        [SerializeField, Min(1)] private int _maxLives = 5;

        [Tooltip("Minutes for ONE life to come back while below Max Lives. Keeps counting while the game is closed (real clock).")]
        [SerializeField, Min(0.1f)] private float _regenMinutes = 30f;

        [Header("Refill (Out of Lives panel)")]
        [Tooltip("Coins the FULL LIVES button costs (fills every life).")]
        [SerializeField, Min(0)] private int _fullRefillPrice = 800;

        public int MaxLives => _maxLives;
        public float RegenSeconds => _regenMinutes * 60f;
        public int FullRefillPrice => _fullRefillPrice;
    }
}
