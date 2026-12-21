using System;
using System.Collections.Generic;
using ThreadPuzzle.Core;
using ThreadPuzzle.Levels;
using ThreadPuzzle.Pooling;
using UnityEngine;

namespace ThreadPuzzle.Gameplay
{
    /// <summary>
    /// Spool columns waiting at the bottom. Only the FRONT spool of a column can be picked;
    /// the rest slide forward after a pick.
    /// </summary>
    public sealed partial class SpoolTray
    {
        private const float Half = 0.5f;
        private const int Front = 0;

        private readonly ComponentPool<Spool> _spoolPool;
        private readonly List<List<Spool>> _columns = new();
        private readonly List<Spool> _shuffleBuffer = new();
        private readonly List<YarnBasket> _baskets = new();
        private ComponentPool<YarnBasket> _basketPool;
        private YarnPalette _palette;
        private Transform _anchor;
        private Quaternion _spoolRotation;
        private float _columnSpacing;
        private float _rowSpacing;
        private int _columnCount;

        public int Remaining { get; private set; }

        public SpoolTray(ComponentPool<Spool> spoolPool) => _spoolPool = spoolPool;

        /// <summary>Pool of yarn baskets (columns that hide the spools behind the front one). None = basket columns show all their spools.</summary>
        public void SetBasketPool(ComponentPool<YarnBasket> pool) => _basketPool = pool;

        public void Build(LevelHandler level, YarnPalette palette, Transform spoolParent)
        {
            Clear();
            _palette = palette;
            _anchor = level.TrayAnchor;
            _spoolRotation = level.GetSpoolRotation(_anchor);
            _columnSpacing = level.TrayColumnSpacing;
            _rowSpacing = level.TrayRowSpacing;
            _columnCount = level.ColumnCount;

            while (_columns.Count < _columnCount)
            {
                _columns.Add(new List<Spool>());
                _baskets.Add(null);
            }

            for (int c = 0; c < _columnCount; c++)
            {
                SpoolColumn data = level.GetColumn(c);
                List<Spool> column = _columns[c];
                for (int r = 0; r < data.Count; r++)
                {
                    SpoolEntry entry = data.Get(r);
                    int color = entry.Color;
                    if (!palette.IsValid(color) || entry.Count <= 0)
                    {
                        Debug.LogWarning($"[SpoolTray] Column {c} row {r} has invalid colour {color} or count {entry.Count} - skipped.");
                        continue;
                    }

                    Spool spool = _spoolPool.Get(spoolParent);
                    // A mystery that starts at the front is shown at once: only waiting spools hide their colour.
                    spool.Setup(color, entry.Count, palette.GetPlasticMaterial(color), palette.GetPlasticFadeMaterial(color),
                        palette.GetWoundMaterial(color), entry.Mystery && column.Count > Front);
                    spool.TrayColumn = c;
                    if (entry.IsDuo)
                    {
                        int second = entry.SecondColor;
                        if (palette.IsValid(second) && second != color)
                        {
                            spool.SetDuo(second, entry.SecondCount, palette.GetPlasticMaterial(second), palette.GetPlasticFadeMaterial(second),
                                palette.GetWoundMaterial(color), palette.GetWoundMaterial(second));
                        }
                        else
                        {
                            Debug.LogWarning($"[SpoolTray] Column {c} row {r}: double colour spool has an invalid second colour {second} - it is a normal spool.");
                        }
                    }

                    spool.SetBlockers(entry.Frozen, entry.Chained, entry.Locked);
                    spool.SetExtras(entry.Rush, entry.Key);
                    spool.SetPose(GetPosition(c, column.Count), _spoolRotation);
                    column.Add(spool);
                    Remaining++;
                }

                RefreshDim(column);
                if (data.Basket)
                {
                    FillBasket(c, column, spoolParent);
                }
            }

            LinkPairs(level);
            BuildWells();
        }

        public int ColumnCount => _columnCount;

        /// <summary>Front (tappable) spool of a column, or null when the column is empty.</summary>
        public Spool GetFront(int column) =>
            column >= 0 && column < _columnCount && _columns[column].Count > 0 ? _columns[column][Front] : null;

        public bool IsFront(Spool spool)
        {
            int c = spool.TrayColumn;
            return spool.State == SpoolState.InTray && c >= 0 && c < _columnCount
                && _columns[c].Count > 0 && _columns[c][Front] == spool;
        }

        /// <summary>
        /// Removes a spool from its column (the front one, or any with the Pick power-up) and slides the ones behind it
        /// forward. A covered mystery loses its cloth as it leaves. If the column's front is now a covered mystery,
        /// its cloth comes off after revealDelay (0 = while it slides forward); onRevealed fires as it lifts.
        /// </summary>
        public void Take(Spool spool, float shiftDuration, float revealDelay, Action<Spool> onRevealed, bool flying = false, Action<Spool> onFront = null)
        {
            int columnIndex = spool.TrayColumn;
            List<Spool> column = _columns[columnIndex];
            int row = column.IndexOf(spool);
            column.RemoveAt(row);
            spool.RevealMystery(0f, onRevealed, flying); // flying (Pick): the cloth stays behind, the spool somersaults away
            spool.TrayColumn = -1;
            spool.SetDimmed(false);
            Remaining--;

            if (_baskets[columnIndex] != null)
            {
                // The spools behind wait in the basket: the next one hops out to the front, the rest stay inside.
                if (row == Front && column.Count > 0)
                {
                    column[Front].HopOut(GetPosition(columnIndex, Front), _spoolRotation, shiftDuration);
                    _baskets[columnIndex].SetCount(column.Count - 1);
                    ShowBasketYarn(_baskets[columnIndex], column);
                }
            }
            else
            {
                for (int r = row; r < column.Count; r++)
                {
                    column[r].MoveTo(GetPosition(columnIndex, r), _spoolRotation, 0f, shiftDuration, null);
                }
            }

            RefreshDim(column);
            RefreshWells(columnIndex);
            if (row == Front && column.Count > 0)
            {
                column[Front].RevealMystery(revealDelay, onRevealed);
                onFront?.Invoke(column[Front]);
            }
        }

        /// <summary>
        /// Shuffle: deals every tray spool into a new random place (each column keeps its length). Covered mystery
        /// spools stay covered unless they land at the front, where the cover flies off once they settle.
        /// </summary>
        public bool Shuffle(float jumpPower, float duration, Action<Spool> onRevealed)
        {
            _shuffleBuffer.Clear();
            for (int c = 0; c < _columnCount; c++)
            {
                List<Spool> column = _columns[c];
                for (int r = 0; r < column.Count; r++)
                {
                    if (IsShuffleFree(column[r]))
                    {
                        _shuffleBuffer.Add(column[r]);
                    }
                }
            }

            if (_shuffleBuffer.Count < 2)
            {
                return false;
            }

            for (int i = _shuffleBuffer.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                (_shuffleBuffer[i], _shuffleBuffer[j]) = (_shuffleBuffer[j], _shuffleBuffer[i]);
            }

            int next = 0;
            for (int c = 0; c < _columnCount; c++)
            {
                List<Spool> column = _columns[c];
                for (int r = 0; r < column.Count; r++)
                {
                    if (!IsShuffleFree(column[r]))
                    {
                        continue;
                    }

                    Spool spool = _shuffleBuffer[next++];
                    column[r] = spool;
                    spool.TrayColumn = c;
                    spool.MoveTo(GetPosition(c, r), _spoolRotation, jumpPower, duration, null);
                }

                RefreshDim(column);
                if (column.Count > 0)
                {
                    column[Front].RevealMystery(duration, onRevealed);
                }
            }

            return true;
        }

        /// <summary>The Pick power-up can lift it: not frozen, chained, locked or tied to another spool.</summary>
        public static bool IsPickable(Spool spool) => !spool.IsBlocked && spool.LinkPartner == null && !spool.InBasket;

        /// <summary>Pick choice on / off: every spool that can be picked turns bright with a breathing halo, the others fade. True when there is at least one.</summary>
        public bool SetPickable(bool choosing)
        {
            bool any = false;
            for (int c = 0; c < _columnCount; c++)
            {
                List<Spool> column = _columns[c];
                for (int r = 0; r < column.Count; r++)
                {
                    bool pickable = choosing && IsPickable(column[r]);
                    any |= pickable;
                    column[r].SetPickGlow(pickable);
                    column[r].SetDimmed(choosing ? !pickable : r != Front);
                }
            }

            return any;
        }

        /// <summary>Box around the middles of every spool still in the tray (world space; zero size when the tray is empty).</summary>
        public Bounds GetBounds()
        {
            Bounds bounds = new(_anchor != null ? _anchor.position : Vector3.zero, Vector3.zero);
            bool first = true;
            for (int c = 0; c < _columnCount; c++)
            {
                List<Spool> column = _columns[c];
                for (int r = 0; r < column.Count; r++)
                {
                    if (first)
                    {
                        bounds = new Bounds(column[r].transform.position, Vector3.zero);
                        first = false;
                    }
                    else
                    {
                        bounds.Encapsulate(column[r].transform.position);
                    }
                }
            }

            return bounds;
        }

        /// <summary>Only the front spool of a column is bright; the ones waiting behind it are faded.</summary>
        private static void RefreshDim(List<Spool> column)
        {
            for (int r = 0; r < column.Count; r++)
            {
                column[r].SetDimmed(r != Front);
            }
        }

        /// <summary>Releases every spool still in the tray.</summary>
        public void Clear()
        {
            ClearWells();
            for (int c = 0; c < _baskets.Count; c++)
            {
                if (_baskets[c] != null)
                {
                    _baskets[c].Stop();
                    _basketPool.Release(_baskets[c]);
                    _baskets[c] = null;
                }
            }

            for (int c = 0; c < _columns.Count; c++)
            {
                List<Spool> column = _columns[c];
                for (int r = 0; r < column.Count; r++)
                {
                    column[r].KillTweens();
                    column[r].HideLink();
                    _spoolPool.Release(column[r]);
                }

                column.Clear();
            }

            Remaining = 0;
        }

        private Vector3 GetPosition(int column, int row)
        {
            float x = (column - ((_columnCount - 1) * Half)) * _columnSpacing;
            return _anchor.TransformPoint(new Vector3(x, -row * _rowSpacing, 0f));
        }
    }
}
