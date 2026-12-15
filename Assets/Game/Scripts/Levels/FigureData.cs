using System;
using UnityEngine;

namespace ThreadPuzzle.Levels
{
    /// <summary>
    /// The voxel figure of a level: a 3D grid where every cell is empty or holds a yarn colour index.
    /// Painted with Thread Puzzle > Figure Painter.
    /// </summary>
    [CreateAssetMenu(fileName = "Figure", menuName = "Thread Puzzle/Figure Data")]
    public sealed class FigureData : ScriptableObject
    {
        public const int Empty = -1;
        private const int MinSize = 1;

        [Tooltip("Grid size in cells (X width, Y height, Z depth). Change it from the Figure Painter so cells are kept.")]
        [SerializeField] private Vector3Int _size = new(6, 6, 6);

        [Tooltip("Flattened cells: -1 = empty, otherwise the YarnPalette colour index. Edit with the Figure Painter.")]
        [SerializeField] private int[] _cells = Array.Empty<int>();

        public Vector3Int Size => _size;
        public int CellCount => _size.x * _size.y * _size.z;

        public int ToIndex(int x, int y, int z) => x + (_size.x * (y + (_size.y * z)));

        public Vector3Int ToCoord(int index)
        {
            int x = index % _size.x;
            int yz = index / _size.x;
            return new Vector3Int(x, yz % _size.y, yz / _size.y);
        }

        public bool InBounds(int x, int y, int z) =>
            x >= 0 && y >= 0 && z >= 0 && x < _size.x && y < _size.y && z < _size.z;

        public int GetCell(int index) => _cells != null && index >= 0 && index < _cells.Length ? _cells[index] : Empty;

        public int GetCell(int x, int y, int z) => InBounds(x, y, z) ? GetCell(ToIndex(x, y, z)) : Empty;

        /// <summary>Counts filled cells per colour into the caller's buffer (cleared first).</summary>
        public int CountColors(int[] countsBuffer)
        {
            Array.Clear(countsBuffer, 0, countsBuffer.Length);
            int total = 0;
            int count = CellCount;
            for (int i = 0; i < count; i++)
            {
                int color = GetCell(i);
                if (color < 0 || color >= countsBuffer.Length)
                {
                    continue;
                }

                countsBuffer[color]++;
                total++;
            }

            return total;
        }

#if UNITY_EDITOR
        /// <summary>Makes sure the cell array matches the size (editor use).</summary>
        public void EditorEnsureCells()
        {
            if (_cells != null && _cells.Length == CellCount)
            {
                return;
            }

            Resize(_size);
        }

        public void EditorSetCell(int x, int y, int z, int color)
        {
            EditorEnsureCells();
            if (InBounds(x, y, z))
            {
                _cells[ToIndex(x, y, z)] = color;
            }
        }

        /// <summary>Changes the grid size and keeps every cell that still fits.</summary>
        public void Resize(Vector3Int newSize)
        {
            newSize = Vector3Int.Max(newSize, new Vector3Int(MinSize, MinSize, MinSize));
            int[] newCells = new int[newSize.x * newSize.y * newSize.z];
            Array.Fill(newCells, Empty);

            Vector3Int oldSize = _size;
            int[] oldCells = _cells;
            int oldCount = oldCells?.Length ?? 0;
            for (int z = 0; z < Mathf.Min(oldSize.z, newSize.z); z++)
            {
                for (int y = 0; y < Mathf.Min(oldSize.y, newSize.y); y++)
                {
                    for (int x = 0; x < Mathf.Min(oldSize.x, newSize.x); x++)
                    {
                        int oldIndex = x + (oldSize.x * (y + (oldSize.y * z)));
                        if (oldIndex < oldCount)
                        {
                            newCells[x + (newSize.x * (y + (newSize.y * z)))] = oldCells[oldIndex];
                        }
                    }
                }
            }

            _size = newSize;
            _cells = newCells;
        }
#endif
    }
}
