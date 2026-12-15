using System.Collections.Generic;
using ThreadPuzzle.Levels;
using UnityEngine;

namespace ThreadPuzzle.EditorTools
{
    /// <summary>
    /// Builds tray spool columns from a figure. Each colour's cubes are split into 1+ spools (auto sizes between
    /// min and max). Spools whose cubes sit on the outside come first, deeper ones later, with a little seeded
    /// shuffle, dealt round-robin into columns.
    /// </summary>
    public static class SpoolColumnGenerator
    {
        private const int Unvisited = -1;
        private const float JitterRange = 1.5f;
        private const int MaxAutoParts = 3;
        private const double ExtraSplitChance = 0.5;

        private static readonly Vector3Int[] Neighbours =
        {
            Vector3Int.right, Vector3Int.left, Vector3Int.up,
            Vector3Int.down, new(0, 0, 1), new(0, 0, -1)
        };

        private readonly struct PlannedSpool
        {
            public readonly int Color;
            public readonly int Count;
            public readonly float Key;

            public PlannedSpool(int color, int count, float key)
            {
                Color = color;
                Count = count;
                Key = key;
            }
        }

        /// <summary>Returns an error message, or null when the columns were written.</summary>
        public static string Generate(FigureData data, int colorCount, int minSize, int maxSize, int columnCount, int seed,
            List<SpoolColumn> columns)
        {
            if (data == null)
            {
                return "No FigureData on this level.";
            }

            if (columnCount < 1)
            {
                return "Column count must be at least 1.";
            }

            int[] depth = ComputeDepth(data);
            List<int>[] depthsByColor = new List<int>[colorCount];
            for (int c = 0; c < colorCount; c++)
            {
                depthsByColor[c] = new List<int>();
            }

            for (int i = 0; i < data.CellCount; i++)
            {
                int color = data.GetCell(i);
                if (color >= 0 && color < colorCount)
                {
                    depthsByColor[color].Add(depth[i]);
                }
            }

            minSize = Mathf.Max(1, minSize);
            maxSize = Mathf.Max(minSize, maxSize);
            System.Random random = new(seed);
            List<PlannedSpool> spools = new();
            List<int> sizes = new();
            for (int c = 0; c < colorCount; c++)
            {
                List<int> depths = depthsByColor[c];
                if (depths.Count == 0)
                {
                    continue;
                }

                depths.Sort();
                Split(depths.Count, minSize, maxSize, random, sizes);
                int end = 0;
                for (int k = 0; k < sizes.Count; k++)
                {
                    end += sizes[k];
                    float key = depths[end - 1] + ((float)random.NextDouble() * JitterRange);
                    spools.Add(new PlannedSpool(c, sizes[k], key));
                }
            }

            spools.Sort((a, b) => a.Key.CompareTo(b.Key));
            columns.Clear();
            int used = Mathf.Min(columnCount, Mathf.Max(1, spools.Count));
            for (int i = 0; i < used; i++)
            {
                columns.Add(new SpoolColumn());
            }

            for (int i = 0; i < spools.Count; i++)
            {
                columns[i % used].EditorSpools.Add(new SpoolEntry(spools[i].Color, spools[i].Count));
            }

            return null;
        }

        /// <summary>Splits a colour's cube total into spool sizes: enough parts to stay under max, sometimes one extra for variety.</summary>
        private static void Split(int total, int minSize, int maxSize, System.Random random, List<int> sizes)
        {
            sizes.Clear();
            int parts = Mathf.Max(1, Mathf.CeilToInt((float)total / maxSize));
            if (parts < MaxAutoParts && total >= (parts + 1) * minSize && random.NextDouble() < ExtraSplitChance)
            {
                parts++;
            }

            int left = total;
            for (int p = parts; p > 1; p--)
            {
                int even = left / p;
                int wiggle = Mathf.Max(0, Mathf.Min(even - minSize, maxSize - even) / 2);
                int size = Mathf.Clamp(even + random.Next(-wiggle, wiggle + 1), minSize, left - (minSize * (p - 1)));
                sizes.Add(size);
                left -= size;
            }

            sizes.Add(left);
        }

        /// <summary>BFS layer of every filled cell: 0 = on the outside, 1 = under one cube, etc.</summary>
        private static int[] ComputeDepth(FigureData data)
        {
            int count = data.CellCount;
            int[] depth = new int[count];
            Queue<int> queue = new();
            for (int i = 0; i < count; i++)
            {
                depth[i] = Unvisited;
                if (data.GetCell(i) != FigureData.Empty && HasOpenSide(data, i))
                {
                    depth[i] = 0;
                    queue.Enqueue(i);
                }
            }

            while (queue.Count > 0)
            {
                int cell = queue.Dequeue();
                Vector3Int coord = data.ToCoord(cell);
                for (int n = 0; n < Neighbours.Length; n++)
                {
                    Vector3Int c = coord + Neighbours[n];
                    if (!data.InBounds(c.x, c.y, c.z))
                    {
                        continue;
                    }

                    int next = data.ToIndex(c.x, c.y, c.z);
                    if (depth[next] == Unvisited && data.GetCell(next) != FigureData.Empty)
                    {
                        depth[next] = depth[cell] + 1;
                        queue.Enqueue(next);
                    }
                }
            }

            return depth;
        }

        private static bool HasOpenSide(FigureData data, int cell)
        {
            Vector3Int coord = data.ToCoord(cell);
            for (int n = 0; n < Neighbours.Length; n++)
            {
                Vector3Int c = coord + Neighbours[n];
                if (data.GetCell(c.x, c.y, c.z) == FigureData.Empty)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
