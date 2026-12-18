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
        private void LinkPairs(LevelHandler level)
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
                    column[r].ShowLink(partner);
                }
            }
        }

        /// <summary>Shuffle leaves special spools (frozen / chained / locked / linked / double colour) where they are.</summary>
        private static bool IsShuffleFree(Spool spool) =>
            !spool.IsBlocked && spool.LinkPartner == null && !spool.HasRush && !spool.HasKey && !spool.BasketColumn && !spool.IsDuo;

        /// <summary>Yarn-basket column: every spool behind the front one waits unseen in a basket standing in the second row.</summary>
        private void FillBasket(int columnIndex, List<Spool> column, Transform parent)
        {
            if (_basketPool == null || column.Count <= 1)
            {
                return;
            }

            Vector3 place = GetPosition(columnIndex, Front + 1);
            YarnBasket basket = _basketPool.Get(parent);
            basket.Place(place, _spoolRotation, column.Count - 1);
            _baskets[columnIndex] = basket;
            ShowBasketYarn(basket, column);
            for (int r = 0; r < column.Count; r++)
            {
                column[r].BasketColumn = true;
                if (r > Front)
                {
                    column[r].HideInBasket(place, _spoolRotation);
                }
            }
        }

        /// <summary>The basket shows a ball of yarn in the colour of every spool that waits inside (the next one first).</summary>
        private void ShowBasketYarn(YarnBasket basket, List<Spool> column)
        {
            for (int i = 0; i < basket.BallCount; i++)
            {
                int row = Front + 1 + i;
                basket.SetYarn(i, row < column.Count && _palette != null ? _palette.GetWoundMaterial(column[row].ColorIndex) : null);
            }
        }

        /// <summary>A spool was sent: every Rush spool still in the tray loses one move (onTick each). True if one of them just ran out.</summary>
        public bool TickRush(Action<Spool> onTick)
        {
            bool expired = false;
            for (int c = 0; c < _columnCount; c++)
            {
                List<Spool> column = _columns[c];
                for (int r = 0; r < column.Count; r++)
                {
                    if (column[r].HasRush && column[r].RushLeft > 0 && !column[r].InBasket)
                    {
                        expired |= column[r].TickRush();
                        onTick?.Invoke(column[r]);
                    }
                }
            }

            return expired;
        }

        /// <summary>Any Rush spool in the tray whose clock is at 0.</summary>
        public bool HasExpiredRush() => FindExpiredRush() != null;

        /// <summary>The Rush spool in the tray whose number is at 0 (null = none).</summary>
        public Spool FindExpiredRush()
        {
            for (int c = 0; c < _columnCount; c++)
            {
                List<Spool> column = _columns[c];
                for (int r = 0; r < column.Count; r++)
                {
                    if (column[r].RushExpired)
                    {
                        return column[r];
                    }
                }
            }

            return null;
        }

        /// <summary>Revive: clocks that ran out get some moves back.</summary>
        public void ReviveRush(int moves)
        {
            for (int c = 0; c < _columnCount; c++)
            {
                List<Spool> column = _columns[c];
                for (int r = 0; r < column.Count; r++)
                {
                    column[r].ReviveRush(moves);
                }
            }
        }

        /// <summary>Leftmost front spool that can go to the rack right now, or null.</summary>
        public Spool FindTakeable(int freeSlots)
        {
            for (int c = 0; c < _columnCount; c++)
            {
                Spool front = GetFront(c);
                if (CanTake(front, freeSlots))
                {
                    return front;
                }
            }

            return null;
        }

        /// <summary>Calls onFront for the front spool of every column (level start: a key spool that already stands in front).</summary>
        public void NotifyFronts(Action<Spool> onFront)
        {
            for (int c = 0; c < _columnCount; c++)
            {
                Spool front = GetFront(c);
                if (front != null)
                {
                    onFront?.Invoke(front);
                }
            }
        }

        /// <summary>A spool reached the rack: every frozen tray spool counts down; onCleared fires for each one whose ice breaks, onBurst a blink later when it bursts, onChipped for each one that only lost a number.</summary>
        public void ThawAll(Action<Spool> onCleared, Action<Spool> onBurst, Action<Spool> onChipped)
        {
            for (int c = 0; c < _columnCount; c++)
            {
                List<Spool> column = _columns[c];
                for (int r = 0; r < column.Count; r++)
                {
                    bool frozen = column[r].FrozenLeft > 0;
                    if (column[r].Thaw(onBurst))
                    {
                        onCleared?.Invoke(column[r]);
                    }
                    else if (frozen)
                    {
                        onChipped?.Invoke(column[r]); // the number dropped, the ice still holds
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
            TrayFeature.Duo => spool.IsDuo,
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
        Mystery,
        Duo
    }
}
