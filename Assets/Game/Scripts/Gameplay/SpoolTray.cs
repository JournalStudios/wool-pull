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
    public sealed class SpoolTray
    {
        private const float Half = 0.5f;
        private const int Front = 0;

        private readonly ComponentPool<Spool> _spoolPool;
        private readonly List<List<Spool>> _columns = new();
        private Transform _anchor;
        private Quaternion _spoolRotation;
        private float _columnSpacing;
        private float _rowSpacing;
        private int _columnCount;

        public int Remaining { get; private set; }

        public SpoolTray(ComponentPool<Spool> spoolPool) => _spoolPool = spoolPool;

        public void Build(LevelHandler level, YarnPalette palette, Transform spoolParent)
        {
            Clear();
            _anchor = level.TrayAnchor;
            _spoolRotation = level.GetSpoolRotation(_anchor);
            _columnSpacing = level.TrayColumnSpacing;
            _rowSpacing = level.TrayRowSpacing;
            _columnCount = level.ColumnCount;

            while (_columns.Count < _columnCount)
            {
                _columns.Add(new List<Spool>());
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
                    spool.Setup(color, entry.Count, palette.GetPlasticMaterial(color), palette.GetPlasticFadeMaterial(color),
                        palette.GetWoundMaterial(color));
                    spool.TrayColumn = c;
                    spool.SetPose(GetPosition(c, column.Count), _spoolRotation);
                    column.Add(spool);
                    Remaining++;
                }

                RefreshDim(column);
            }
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

        /// <summary>Removes the front spool of its column and slides the rest forward.</summary>
        public void TakeFront(Spool spool, float shiftDuration)
        {
            int columnIndex = spool.TrayColumn;
            List<Spool> column = _columns[columnIndex];
            column.RemoveAt(Front);
            spool.TrayColumn = -1;
            spool.SetDimmed(false);
            Remaining--;

            for (int r = 0; r < column.Count; r++)
            {
                column[r].MoveTo(GetPosition(columnIndex, r), _spoolRotation, 0f, shiftDuration, null);
            }

            RefreshDim(column);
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
            for (int c = 0; c < _columns.Count; c++)
            {
                List<Spool> column = _columns[c];
                for (int r = 0; r < column.Count; r++)
                {
                    column[r].KillTweens();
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
