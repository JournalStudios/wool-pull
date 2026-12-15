using System;
using ThreadPuzzle.Core;
using ThreadPuzzle.Levels;
using UnityEngine;

namespace ThreadPuzzle.Gameplay
{
    /// <summary>Checks a spawned level before it is played: wiring present, and every colour's spool counts add up to its cubes.</summary>
    public sealed class LevelValidator
    {
        private readonly int[] _cubeCounts = new int[byte.MaxValue];
        private readonly int[] _spoolCounts = new int[byte.MaxValue];

        /// <summary>False (with a warning) when the level is missing its figure or an anchor - it must not be played.</summary>
        public bool IsPlayable(LevelHandler level)
        {
            if (level == null || level.FigureData == null || level.FigurePivot == null
                || level.RackAnchor == null || level.TrayAnchor == null)
            {
                Debug.LogWarning("[Gameplay] Level is missing FigureData or an anchor - level skipped.");
                return false;
            }

            return true;
        }

        /// <summary>Logs every colour whose spool counts don't add up to its cube count (the level would get stuck).</summary>
        public void WarnIfCountsMismatch(LevelHandler level, YarnPalette palette)
        {
            level.FigureData.CountColors(_cubeCounts);
            Array.Clear(_spoolCounts, 0, _spoolCounts.Length);
            for (int c = 0; c < level.ColumnCount; c++)
            {
                SpoolColumn column = level.GetColumn(c);
                for (int r = 0; r < column.Count; r++)
                {
                    SpoolEntry entry = column.Get(r);
                    if (entry.Color >= 0 && entry.Color < _spoolCounts.Length)
                    {
                        _spoolCounts[entry.Color] += entry.Count;
                    }
                }
            }

            for (int color = 0; color < palette.Count; color++)
            {
                if (_cubeCounts[color] != _spoolCounts[color])
                {
                    Debug.LogWarning($"[Gameplay] {level.name}: colour {palette.GetName(color)} has {_cubeCounts[color]} cubes "
                        + $"but its spools add up to {_spoolCounts[color]}. Regenerate spool columns.");
                }
            }
        }
    }
}
