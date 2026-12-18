using System;
using System.Collections.Generic;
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

        /// <summary>
        /// Plays the tray rules alone (no colours, no rack limit): take every front spool that may go until nothing is left.
        /// Logs the level if some spools can never go, e.g. two linked pairs that wait behind each other, or a padlock
        /// whose key spool stands behind it.
        /// </summary>
        public void WarnIfTrayCanJam(LevelHandler level)
        {
            int[] front = new int[level.ColumnCount];
            List<Vector2Int> locks = new();
            HashSet<Vector2Int> keysUsed = new();
            int sent = 0;
            int total = 0;
            int rows = 0;
            for (int c = 0; c < level.ColumnCount; c++)
            {
                total += level.GetColumn(c).Count;
                rows = Mathf.Max(rows, level.GetColumn(c).Count);
            }

            for (int r = 0; r < rows; r++) // keys open the front-most padlock first: row by row, left to right
            {
                for (int c = 0; c < level.ColumnCount; c++)
                {
                    if (r < level.GetColumn(c).Count && level.GetColumn(c).Get(r).Locked)
                    {
                        locks.Add(new Vector2Int(c, r));
                    }
                }
            }

            bool moved = true;
            while (moved)
            {
                moved = false;
                for (int c = 0; c < level.ColumnCount; c++) // every key spool that stands in front has sent its key
                {
                    SpoolColumn column = level.GetColumn(c);
                    if (front[c] < column.Count && column.Get(front[c]).Key)
                    {
                        keysUsed.Add(new Vector2Int(c, front[c]));
                    }
                }

                for (int c = 0; c < level.ColumnCount; c++)
                {
                    Vector2Int at = new(c, front[c]);
                    if (!CanGo(level, at, front, sent, locks, keysUsed.Count))
                    {
                        continue;
                    }

                    if (TryFindPartner(level, at, out Vector2Int partner))
                    {
                        if (!CanGo(level, partner, front, sent, locks, keysUsed.Count))
                        {
                            continue;
                        }

                        front[partner.x]++;
                        sent++;
                    }

                    front[c]++;
                    sent++;
                    moved = true;
                }
            }

            if (sent < total)
            {
                Debug.LogWarning($"[Gameplay] {level.name}: {total - sent} tray spools can never go (linked pairs, ice or a padlock and its key waiting for each other). Change their places / numbers.");
            }
        }

        /// <summary>The spool at this cell stands in front and is not held by ice or a padlock right now.</summary>
        private static bool CanGo(LevelHandler level, Vector2Int cell, int[] front, int sent, List<Vector2Int> locks, int keys)
        {
            SpoolColumn column = level.GetColumn(cell.x);
            if (cell.y >= column.Count || front[cell.x] != cell.y)
            {
                return false;
            }

            SpoolEntry entry = column.Get(cell.y);
            return entry.Frozen <= sent && (!entry.Locked || locks.IndexOf(cell) < keys);
        }

        private static bool TryFindPartner(LevelHandler level, Vector2Int spool, out Vector2Int partner)
        {
            for (int c = 0; c < level.ColumnCount; c++)
            {
                SpoolColumn column = level.GetColumn(c);
                for (int r = 0; r < column.Count; r++)
                {
                    if (!column.Get(r).LinkRight)
                    {
                        continue;
                    }

                    Vector2Int a = new(c, r);
                    Vector2Int b = a + column.Get(r).LinkOffset;
                    if (a == spool || b == spool)
                    {
                        partner = a == spool ? b : a;
                        return partner.x < level.ColumnCount && partner.y >= 0 && partner.y < level.GetColumn(partner.x).Count;
                    }
                }
            }

            partner = default;
            return false;
        }

        /// <summary>Logs a frozen spool whose number is higher than all the spools that can be sent without it (its ice could never break).</summary>
        public void WarnIfIceTooThick(LevelHandler level)
        {
            int total = 0;
            for (int c = 0; c < level.ColumnCount; c++)
            {
                total += level.GetColumn(c).Count;
            }

            for (int c = 0; c < level.ColumnCount; c++)
            {
                SpoolColumn column = level.GetColumn(c);
                for (int r = 0; r < column.Count; r++)
                {
                    int canBeSent = total - (column.Count - r);
                    if (column.Get(r).Frozen > canBeSent)
                    {
                        Debug.LogWarning($"[Gameplay] {level.name}: the frozen spool in column {c} row {r} needs {column.Get(r).Frozen} spools "
                            + $"but only {canBeSent} can be sent without it. Lower its Frozen number.");
                    }
                }
            }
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

                    if (entry.IsDuo && entry.SecondColor >= 0 && entry.SecondColor < _spoolCounts.Length)
                    {
                        _spoolCounts[entry.SecondColor] += entry.SecondCount;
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
