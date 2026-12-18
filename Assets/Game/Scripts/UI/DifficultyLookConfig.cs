using System;
using ThreadPuzzle.Levels;
using UnityEngine;

namespace ThreadPuzzle.UI
{
    /// <summary>
    /// Art of the Hard / Super Hard intro (taken over from Sand Truck, developer's choice 2026-12-18): the flame ribbon
    /// banner, where it sits and the coloured screen edges that blink behind it. One entry per difficulty; Normal levels
    /// have no entry (no intro).
    /// </summary>
    [CreateAssetMenu(fileName = "DifficultyLook", menuName = "Thread Puzzle/Difficulty Look")]
    public sealed class DifficultyLookConfig : ScriptableObject
    {
        /// <summary>Art and placement for one difficulty.</summary>
        [Serializable]
        public sealed class Look
        {
            [Tooltip("Difficulty this look is for (Hard / SuperHard).")]
            [SerializeField] private LevelDifficulty _difficulty = LevelDifficulty.Hard;

            [Tooltip("Ribbon banner with the flame (shown at its native size).")]
            [SerializeField] private Sprite _banner;

            [Tooltip("Banner position from the screen centre, in 1080x1920 reference pixels.")]
            [SerializeField] private Vector2 _bannerPosition;

            [Tooltip("Full-screen coloured edge glow that blinks behind the banner (red = Hard, purple = Super Hard).")]
            [SerializeField] private Sprite _edgeGlow;

            public LevelDifficulty Difficulty => _difficulty;
            public Sprite Banner => _banner;
            public Vector2 BannerPosition => _bannerPosition;
            public Sprite EdgeGlow => _edgeGlow;
        }

        [Tooltip("One look per special difficulty. A difficulty without an entry plays like a normal level (no intro).")]
        [SerializeField] private Look[] _looks = Array.Empty<Look>();

        /// <summary>The look for this difficulty; false for Normal or a difficulty without an entry.</summary>
        public bool TryGet(LevelDifficulty difficulty, out Look look)
        {
            for (int i = 0; i < _looks.Length; i++)
            {
                if (_looks[i] != null && _looks[i].Difficulty == difficulty)
                {
                    look = _looks[i];
                    return true;
                }
            }

            look = null;
            return false;
        }
    }
}
