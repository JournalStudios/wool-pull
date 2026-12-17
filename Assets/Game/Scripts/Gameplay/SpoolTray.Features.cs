using System;
using System.Collections.Generic;
using ThreadPuzzle.Core;
using ThreadPuzzle.Levels;
using UnityEngine;

namespace ThreadPuzzle.Gameplay
{
    /// <summary>
    /// Tray rules for special spools: frozen (its ice breaks after N spools were sent to the rack), chained (freed when a neighbouring
    /// column gives up a spool), linked pairs (any two columns / rows; go to the rack together) and locked (opened by key cubes).
    /// </summary>
    public sealed partial class SpoolTray
    {
        private const int LinkSpan = 1;

        /// <summary>Ties every linked spool to its partner: any column to the right, any row (SpoolEntry Link Offset).</summary>
        private void LinkPairs(LevelHandler level, YarnPalette palette)
        {
            for (int c = 0; c < _columnCount; c++)
            {
                SpoolColumn data = level.GetColumn(c);
                List<Spool> column = _columns[c];
                for (int r = 0; r < data.Count && r < column.Count; r++)
                {
                    if (!data.Get(r).LinkRight)
                    {
                        continue;
                    }

                    Vector2Int at = new Vector2Int(c, r) + data.Get(r).LinkOffset;
                    Spool partner = at.x < _columnCount && at.y >= 0 && at.y < _columns[at.x].Count ? _columns[at.x][at.y] : null;
                    if (partner == null || partner.LinkPartner != null || column[r].LinkPartner != null)
                    {
                        Debug.LogWarning($"[SpoolTray] The linked spool in column {c} row {r} has no free partner in column {at.x} row {at.y} - not linked.");
                        continue;
                    }

                    column[r].LinkPartner = partner;
                    partner.LinkPartner = column[r];
                    column[r].ShowLink(partner, palette.GetColor(column[r].ColorIndex), palette.GetColor(partner.ColorIndex));
                }
            }
        }

        /// <summary>Shuffle leaves special spools (frozen / chained / locked / linked) where they are.</summary>
        private static bool IsShuffleFree(Spool spool) => !spool.IsBlocked && spool.LinkPartner == null;

        /// <summary>A spool reached the rack: every frozen tray spool counts down; onCleared fires for each one whose ice breaks, onBurst a blink later when it bursts.</summary>
        public void ThawAll(Action<Spool> onCleared, Action<Spool> onBurst)
        {
            for (int c = 0; c < _columnCount; c++)
            {
                List<Spool> column = _columns[c];
                for (int r = 0; r < column.Count; r++)
                {
                    if (column[r].Thaw(onBurst))
                    {
                        onCleared?.Invoke(column[r]);
                    }
                }
            }
        }

        /// <summary>A spool was taken from this column: chains on the columns right next to it snap.</summary>
        public void BreakChainsNear(int columnIndex, Action<Spool> onCleared)
        {
            BreakChainsIn(columnIndex - LinkSpan, onCleared);
            BreakChainsIn(columnIndex + LinkSpan, onCleared);
        }

        private void BreakChainsIn(int columnIndex, Action<Spool> onCleared)
        {
            if (columnIndex < 0 || columnIndex >= _columnCount)
            {
                return;
            }

            List<Spool> column = _columns[columnIndex];
            for (int r = 0; r < column.Count; r++)
            {
                if (column[r].BreakChain())
                {
                    onCleared?.Invoke(column[r]);
                }
            }
        }

        /// <summary>Front-most locked spool that no key is flying to yet (row by row, left to right), or null.</summary>
        public Spool FindLockedForKey()
        {
            int rows = MaxRows();
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < _columnCount; c++)
                {
                    List<Spool> column = _columns[c];
                    if (r < column.Count && column[r].IsLocked && !column[r].KeyIncoming)
                    {
                        return column[r];
                    }
                }
            }

            return null;
        }

        /// <summary>Can this front spool go to the rack now (not blocked; a linked partner must be free, at the front, and fit)?</summary>
        public bool CanTake(Spool spool, int freeSlots)
        {
            if (spool == null || spool.IsBlocked || !IsFront(spool))
            {
                return false;
            }

            Spool partner = spool.LinkPartner;
            return partner == null || (!partner.IsBlocked && IsFront(partner) && freeSlots >= 2);
        }

        /// <summary>Any front spool the player could send to the rack with this many free slots.</summary>
        public bool HasTakeableFront(int freeSlots)
        {
            for (int c = 0; c < _columnCount; c++)
            {
                if (CanTake(GetFront(c), freeSlots))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>A front spool the player can take right next to a chained spool's column (tapping it snaps the chain), or null.</summary>
        public Spool FindChainBreaker(int freeSlots)
        {
            for (int c = 0; c < _columnCount; c++)
            {
                if (!HasChained(c))
                {
                    continue;
                }

                for (int side = -LinkSpan; side <= LinkSpan; side += 2 * LinkSpan)
                {
                    Spool front = c + side >= 0 && c + side < _columnCount ? GetFront(c + side) : null;
                    if (CanTake(front, freeSlots))
                    {
                        return front;
                    }
                }
            }

            return null;
        }

        private bool HasChained(int columnIndex)
        {
            List<Spool> column = _columns[columnIndex];
            for (int r = 0; r < column.Count; r++)
            {
                if (column[r].IsChained)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>First tray spool matching a feature (tutorial pointer target), or null.</summary>
        public Spool FindFirst(TrayFeature feature)
        {
            int rows = MaxRows();
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < _columnCount; c++)
                {
                    List<Spool> column = _columns[c];
                    if (r < column.Count && Matches(column[r], feature))
                    {
                        return column[r];
                    }
                }
            }

            return null;
        }

        private static bool Matches(Spool spool, TrayFeature feature) => feature switch
        {
            TrayFeature.Frozen => spool.FrozenLeft > 0,
            TrayFeature.Chained => spool.IsChained,
            TrayFeature.Linked => spool.LinkPartner != null,
            TrayFeature.Locked => spool.IsLocked,
            TrayFeature.Mystery => spool.IsMystery,
            _ => false
        };

        private int MaxRows()
        {
            int rows = 0;
            for (int c = 0; c < _columnCount; c++)
            {
                rows = Math.Max(rows, _columns[c].Count);
            }

            return rows;
        }
    }

    /// <summary>Special tray spool kinds (tutorial pointer targets).</summary>
    public enum TrayFeature
    {
        Frozen,
        Chained,
        Linked,
        Locked,
        Mystery
    }
}
