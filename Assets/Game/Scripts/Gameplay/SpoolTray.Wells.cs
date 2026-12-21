using System.Collections.Generic;
using ThreadPuzzle.Pooling;
using UnityEngine;

namespace ThreadPuzzle.Gameplay
{
    /// <summary>
    /// Soft wells in the tray floor (senior designer pick "C", 2026-12-18): a place shows its well only while a spool
    /// stands there (developer: a row's base goes once no spool of it is left - the front row too), fading in / out as
    /// spools come and go. A fixed grid on the tray, so a spool slides from well to well.
    /// </summary>
    public sealed partial class SpoolTray
    {
        private readonly List<List<TrayWell>> _wells = new();
        private ComponentPool<TrayWell> _wellPool;
        private Transform _wellParent;
        private Vector3 _wellOffset;
        private Camera _wellCamera;
        private float _barTop;
        private static readonly Quaternion FlatOnFloor = Quaternion.Euler(90f, 0f, 0f);

        /// <summary>
        /// Pool of wells + their offset from a spool's place (down to the spool's foot, in the spool's own frame); a well
        /// whose centre is below 'barTop' of the screen (0-1, the power-up bar) never shows. None = no wells.
        /// </summary>
        public void SetWellPool(ComponentPool<TrayWell> pool, Transform parent, Vector3 offset, Camera camera, float barTop)
        {
            _wellPool = pool;
            _wellParent = parent;
            _wellOffset = offset;
            _wellCamera = camera;
            _barTop = barTop;
        }

        private void BuildWells()
        {
            if (_wellPool == null)
            {
                return;
            }

            while (_wells.Count < _columnCount)
            {
                _wells.Add(new List<TrayWell>());
            }

            for (int c = 0; c < _columnCount; c++)
            {
                RefreshWells(c, true);
            }
        }

        /// <summary>A well only under a spool (front row fully shown, back rows like the faded spools; basket columns: the front one only).</summary>
        private void RefreshWells(int column, bool instant = false)
        {
            if (_wellPool == null || column < 0 || column >= _wells.Count)
            {
                return;
            }

            List<TrayWell> wells = _wells[column];
            int spools = _columns[column].Count;
            int wanted = _baskets[column] != null ? Mathf.Min(1, spools) : spools;
            while (wells.Count < wanted)
            {
                TrayWell well = _wellPool.Get(_wellParent);
                Vector3 at = GetPosition(column, wells.Count) + (_spoolRotation * _wellOffset);
                well.transform.SetPositionAndRotation(at, _spoolRotation * FlatOnFloor);
                well.BehindBar = _wellCamera != null && _wellCamera.WorldToViewportPoint(at).y < _barTop;
                well.SetAlpha(0f, true);
                wells.Add(well);
            }

            for (int r = 0; r < wells.Count; r++)
            {
                float alpha = r >= wanted ? 0f : r == Front ? 1f : wells[r].BackAlpha;
                wells[r].SetAlpha(alpha, instant);
            }
        }

        private void ClearWells()
        {
            for (int c = 0; c < _wells.Count; c++)
            {
                for (int r = 0; r < _wells[c].Count; r++)
                {
                    _wellPool.Release(_wells[c][r]);
                }

                _wells[c].Clear();
            }
        }
    }
}
