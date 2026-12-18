using ThreadPuzzle.Levels;
using UnityEditor;
using UnityEngine;

namespace ThreadPuzzle.EditorTools.Levels
{
    /// <summary>
    /// Spool size rule (developer, 2026-12-18): every spool shows 10-20 on its badge; the figures keep their size
    /// ("figure ka size chota nahi krna, spool zyada krlo") - a big figure simply gets more spools.
    /// Every colour needs 10 cubes or more, otherwise it can't fill a spool of 10. A small accent (eyes, seeds) of a flat
    /// picture first runs through the picture's depth (unseen from the front), then - in any figure - grows into its
    /// neighbours, buried cells first, nearest first, until it has 10. The figure's shape and size never change.
    /// Saved as Figure_Deep_L&lt;n&gt;; the original figure is never changed.
    /// </summary>
    public static class LevelBookSize
    {
        public const int MinSpool = 10;
        public const int MaxSpool = 20;
        private const string FigureFolder = "Assets/Game/Levels/Figures/Figure_";
        private const int Empty = -1;
        private const int Colors = 16;
        private const int PictureDepth = 4;

        private static readonly Vector3Int[] Sides =
        {
            Vector3Int.right, Vector3Int.left, Vector3Int.up, Vector3Int.down, new(0, 0, 1), new(0, 0, -1)
        };

        /// <summary>The figure with every colour at 10 cubes or more (same shape); the same asset when nothing had to change.</summary>
        public static FigureData FixSmallColours(FigureData source, Page page)
        {
            Vector3Int size = source.Size;
            int[] cells = Read(source);
            if (size.z <= PictureDepth)
            {
                Through(cells, size);
            }

            Grow(cells, size);
            Grow(cells, size); // again: a colour merged into a small one may need to grow too
            return Same(source, cells, size) ? source : Save(cells, size, page.Level);
        }

        // ---------- small colours ----------

        /// <summary>A colour under 10 cubes runs through the depth of its columns (seen from the front nothing changes).</summary>
        private static void Through(int[] cells, Vector3Int size)
        {
            int[] counts = Counts(cells);
            int layer = size.x * size.y;
            for (int i = 0; i < layer; i++)
            {
                int accent = Empty;
                for (int z = 0; z < size.z && accent == Empty; z++)
                {
                    int c = cells[i + (layer * z)];
                    accent = c != Empty && counts[c] < MinSpool ? c : Empty;
                }

                for (int z = 0; accent != Empty && z < size.z; z++)
                {
                    int at = i + (layer * z);
                    if (cells[at] != Empty && cells[at] != accent && counts[cells[at]] > MinSpool + 1)
                    {
                        counts[cells[at]]--;
                        counts[accent]++;
                        cells[at] = accent;
                    }
                }
            }
        }

        /// <summary>A colour still under 10 grows into neighbouring cubes of big colours: hidden ones first, nearest first.</summary>
        private static void Grow(int[] cells, Vector3Int size)
        {
            int[] counts = Counts(cells);
            for (int colour = 0; colour < Colors; colour++)
            {
                while (counts[colour] > 0 && counts[colour] < MinSpool)
                {
                    int pick = Empty;
                    float best = float.MaxValue;
                    Vector3 centre = Centre(cells, size, colour);
                    for (int i = 0; i < cells.Length; i++)
                    {
                        int c = cells[i];
                        if (c == Empty || c == colour || counts[c] <= MinSpool || !Touches(cells, size, i, colour))
                        {
                            continue;
                        }

                        float score = (Open(cells, size, i) * 10f) + Vector3.Distance(Position(i, size), centre);
                        if (score < best)
                        {
                            best = score;
                            pick = i;
                        }
                    }

                    if (pick == Empty)
                    {
                        Merge(cells, size, counts, colour); // boxed in by other small colours: it joins its neighbour's colour
                        break;
                    }

                    counts[cells[pick]]--;
                    counts[colour]++;
                    cells[pick] = colour;
                }
            }
        }

        /// <summary>A colour that can't grow to 10 takes the colour it touches most (its cubes stay where they are).</summary>
        private static void Merge(int[] cells, Vector3Int size, int[] counts, int colour)
        {
            int[] touching = new int[Colors];
            for (int i = 0; i < cells.Length; i++)
            {
                if (cells[i] != colour)
                {
                    continue;
                }

                Vector3Int p = Position(i, size);
                foreach (Vector3Int side in Sides)
                {
                    Vector3Int n = p + side;
                    int c = Inside(n, size) ? cells[Index(n, size)] : Empty;
                    touching[c == Empty || c == colour ? colour : c] += c == Empty || c == colour ? 0 : 1;
                }
            }

            int into = colour;
            for (int c = 0; c < Colors; c++)
            {
                into = c != colour && touching[c] > (into == colour ? 0 : touching[into]) ? c : into;
            }

            if (into == colour)
            {
                Debug.LogWarning($"[LevelBookSize] Colour {colour} can't reach {MinSpool} cubes and touches no other colour.");
                return;
            }

            for (int i = 0; i < cells.Length; i++)
            {
                if (cells[i] == colour)
                {
                    cells[i] = into;
                }
            }

            counts[into] += counts[colour];
            counts[colour] = 0;
        }

        private static bool Touches(int[] cells, Vector3Int size, int i, int colour)
        {
            Vector3Int p = Position(i, size);
            foreach (Vector3Int side in Sides)
            {
                Vector3Int n = p + side;
                if (Inside(n, size) && cells[Index(n, size)] == colour)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Faces of the cell that show (no neighbour): 0 = buried inside the figure.</summary>
        private static int Open(int[] cells, Vector3Int size, int i)
        {
            Vector3Int p = Position(i, size);
            int open = 0;
            foreach (Vector3Int side in Sides)
            {
                Vector3Int n = p + side;
                open += !Inside(n, size) || cells[Index(n, size)] == Empty ? 1 : 0;
            }

            return open;
        }

        private static Vector3 Centre(int[] cells, Vector3Int size, int colour)
        {
            Vector3 sum = Vector3.zero;
            int n = 0;
            for (int i = 0; i < cells.Length; i++)
            {
                if (cells[i] == colour)
                {
                    sum += Position(i, size);
                    n++;
                }
            }

            return n > 0 ? sum / n : sum;
        }

        // ---------- helpers ----------

        public static int[] Counts(int[] cells)
        {
            int[] counts = new int[Colors];
            foreach (int c in cells)
            {
                if (c != Empty)
                {
                    counts[c]++;
                }
            }

            return counts;
        }

        private static Vector3Int Position(int i, Vector3Int size) => new(i % size.x, i / size.x % size.y, i / (size.x * size.y));

        private static int Index(Vector3Int p, Vector3Int size) => p.x + (size.x * (p.y + (size.y * p.z)));

        private static bool Inside(Vector3Int p, Vector3Int size) =>
            p.x >= 0 && p.y >= 0 && p.z >= 0 && p.x < size.x && p.y < size.y && p.z < size.z;

        private static int[] Read(FigureData figure)
        {
            int[] cells = new int[figure.CellCount];
            for (int i = 0; i < cells.Length; i++)
            {
                cells[i] = figure.GetCell(i);
            }

            return cells;
        }

        private static bool Same(FigureData source, int[] cells, Vector3Int size)
        {
            if (source.Size != size)
            {
                return false;
            }

            for (int i = 0; i < cells.Length; i++)
            {
                if (source.GetCell(i) != cells[i])
                {
                    return false;
                }
            }

            return true;
        }

        private static FigureData Save(int[] cells, Vector3Int size, int level)
        {
            string path = FigureFolder + "Deep_L" + level + ".asset";
            FigureData figure = AssetDatabase.LoadAssetAtPath<FigureData>(path);
            if (figure == null)
            {
                figure = ScriptableObject.CreateInstance<FigureData>();
                AssetDatabase.CreateAsset(figure, path);
            }

            SerializedObject so = new(figure);
            so.FindProperty("_size").vector3IntValue = size;
            SerializedProperty list = so.FindProperty("_cells");
            list.arraySize = cells.Length;
            for (int i = 0; i < cells.Length; i++)
            {
                list.GetArrayElementAtIndex(i).intValue = cells[i];
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(figure);
            return figure;
        }
    }
}
