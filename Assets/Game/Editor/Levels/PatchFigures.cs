using System.Collections.Generic;
using UnityEngine;

namespace ThreadPuzzle.EditorTools.Levels
{
    /// <summary>
    /// "Patchwork" solids for the hard levels: a cube, ball or drum cut into wedges (around the upright axis) and shells
    /// (skin, layer under it, ... core). Every shell uses the same colours but turned on by some wedges, so each colour
    /// shows a patch on the outside and hides the rest of its wool deeper in. That is what makes a level hard with a
    /// 5-slot rack: a spool can start on its colour, then sits half full in the rack until its buried cubes come free.
    /// </summary>
    public static class PatchFigures
    {
        public enum Solid
        {
            Cube,
            Ball,
            Drum
        }

        private const int Empty = -1;
        private const int BandTurn = 3;

        /// <summary>size = cubes along an edge; colours = palette indices; wedges = patches around the axis; turn = colours each deeper shell is shifted by; bands = floors (each shifted again).</summary>
        public static int[] Build(Solid solid, int size, int[] colours, int wedges, int turn, out Vector3Int grid, int bands = 1)
        {
            grid = new Vector3Int(size, size, size);
            int[] cells = new int[size * size * size];
            float middle = (size - 1) * 0.5f;
            float radius = size * 0.5f;
            for (int i = 0; i < cells.Length; i++)
            {
                Vector3 p = new((i % size) - middle, (i / size % size) - middle, (i / (size * size)) - middle);
                bool inside = solid switch
                {
                    Solid.Ball => p.magnitude <= radius - 0.1f,
                    Solid.Drum => new Vector2(p.x, p.z).magnitude <= radius - 0.1f,
                    _ => true
                };
                cells[i] = inside ? 0 : Empty;
            }

            int[] shell = Shells(cells, size);
            for (int i = 0; i < cells.Length; i++)
            {
                if (cells[i] == Empty)
                {
                    continue;
                }

                float x = (i % size) - middle;
                float z = (i / (size * size)) - middle;
                float angle = Mathf.Atan2(z, x) / (Mathf.PI * 2f);
                int wedge = Mathf.FloorToInt((angle - Mathf.Floor(angle)) * wedges) % wedges;
                int band = (i / size % size) * bands / size; // bands = floors of the solid: each floor starts on another colour
                cells[i] = colours[(wedge + (shell[i] * turn) + (band * BandTurn)) % colours.Length];
            }

            return cells;
        }

        /// <summary>How deep every filled cell lies: 0 = touches the outside, 1 = under those, ...</summary>
        private static int[] Shells(int[] cells, int size)
        {
            int[] depth = new int[cells.Length];
            Queue<int> queue = new();
            int[] step = { 1, -1, size, -size, size * size, -size * size };
            for (int i = 0; i < cells.Length; i++)
            {
                depth[i] = -1;
                if (cells[i] == Empty)
                {
                    continue;
                }

                int x = i % size;
                int y = i / size % size;
                int z = i / (size * size);
                bool[] inGrid = { x + 1 < size, x > 0, y + 1 < size, y > 0, z + 1 < size, z > 0 };
                for (int n = 0; n < step.Length && depth[i] < 0; n++)
                {
                    if (!inGrid[n] || cells[i + step[n]] == Empty)
                    {
                        depth[i] = 0;
                        queue.Enqueue(i);
                    }
                }
            }

            while (queue.Count > 0)
            {
                int i = queue.Dequeue();
                int x = i % size;
                int y = i / size % size;
                int z = i / (size * size);
                bool[] inGrid = { x + 1 < size, x > 0, y + 1 < size, y > 0, z + 1 < size, z > 0 };
                for (int n = 0; n < step.Length; n++)
                {
                    int next = i + step[n];
                    if (inGrid[n] && cells[next] != Empty && depth[next] < 0)
                    {
                        depth[next] = depth[i] + 1;
                        queue.Enqueue(next);
                    }
                }
            }

            return depth;
        }
    }
}
