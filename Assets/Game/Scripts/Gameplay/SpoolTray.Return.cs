using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

namespace ThreadPuzzle.Gameplay
{
    /// <summary>MAKE ROOM revive: a racked spool goes back to the tray (economy design approved 2026-12-18).</summary>
    public sealed partial class SpoolTray
    {
        /// <summary>
        /// Puts a spool that left the rack back at the BACK of the column holding the fewest spools (ties: the column
        /// nearest the spool's socket), so it never goes into a hidden 4th row while another column has room. It keeps
        /// its remaining count and hops there; it can't be tapped until it lands (onLanded).
        /// </summary>
        public void ReturnToBack(Spool spool, float jumpPower, float duration, TweenCallback onLanded)
        {
            int best = -1;
            float bestDistance = float.MaxValue;
            float from = spool.transform.position.x;
            for (int c = 0; c < _columnCount; c++)
            {
                if (_baskets[c] != null)
                {
                    continue;
                }

                float distance = Mathf.Abs(GetPosition(c, Front).x - from);
                if (best < 0 || _columns[c].Count < _columns[best].Count
                    || (_columns[c].Count == _columns[best].Count && distance < bestDistance))
                {
                    best = c;
                    bestDistance = distance;
                }
            }

            if (best < 0)
            {
                Debug.LogWarning("[SpoolTray] No column to send a spool back to.");
                return;
            }

            List<Spool> column = _columns[best];
            column.Add(spool);
            spool.TrayColumn = best;
            spool.State = SpoolState.InTray;
            spool.SetTappable(false);
            Remaining++;
            RefreshDim(column);
            RefreshWells(best);
            spool.MoveTo(GetPosition(best, column.Count - 1), _spoolRotation, jumpPower, duration, onLanded);
        }
    }
}
