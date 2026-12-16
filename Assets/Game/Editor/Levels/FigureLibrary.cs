using System.Collections.Generic;
using UnityEngine;

namespace ThreadPuzzle.EditorTools.Levels
{
    /// <summary>
    /// Original figures for levels 13-50: flat pixel-art drawings (2 cubes deep) written as text rows, and layered 3D
    /// shapes (shell colours from the outside in) for the levels that can be failed. Letters = palette colours:
    /// R red, B blue, Y yellow, G green, P purple, O orange, K pink, N brown, C cream, W white, X black; '.' = empty.
    /// </summary>
    public static class FigureLibrary
    {
        public const int FlatDepth = 2;
        private const int Empty = -1;

        private static readonly Dictionary<char, int> Colours = new()
        {
            { 'R', 0 }, { 'B', 1 }, { 'Y', 2 }, { 'G', 3 }, { 'P', 4 }, { 'O', 5 },
            { 'K', 6 }, { 'N', 7 }, { 'C', 8 }, { 'W', 9 }, { 'X', 10 }
        };

        public static readonly Dictionary<string, string[]> Flat = new()
        {
            { "Star", new[] {
                "......Y......", ".....YYY.....", ".....YYY.....", "....YYYYY....", "YYYYYYOYYYYYY", ".YYYYOOOYYYY.",
                "..YYYYOYYYY..", "...YYYYYYY...", "...YYYYYYY...", "..YYYY.YYYY..", "..YYY...YYY..", ".YY.......YY." } },
            { "Apple", new[] {
                "......N.....", ".....NGG....", "....N.GGG...", "..RRR.RRR...", ".RRRRRRRRR..", "RRWRRRRRRRR.",
                "RRWRRRRRRRR.", "RRRRRRRRRRR.", "RRRRRRRRRRR.", ".RRRRRRRRR..", "..RRRRRRR...", "...RR.RR...." } },
            { "Tree", new[] {
                ".....G.....", "....GGG....", "...GGRGG...", "..GGGGGGG..", "....GGG....", "...GGGGG...",
                "..GRGGGYG..", ".GGGGGGGGG.", "GGGYGGGRGGG", "....NNN....", "....NNN....", "...NNNNN..." } },
            { "House", new[] {
                ".....RR.....", "....RRRR....", "...RRRRRR...", "..RRRRRRRR..", ".RRRRRRRRRR.", "RRRRRRRRRRRR",
                ".CCCCCCCCCC.", ".CBBCCCCBBC.", ".CBBCCCCBBC.", ".CCCCNNCCCC.", ".CCCCNNCCCC.", ".CCCCNNCCCC." } },
            { "Flower", new[] {
                "...KK.KK...", "..KKKKKKK..", ".KKKYYYKKK.", "..KKYYYKK..", ".KKKYYYKKK.", "..KKKKKKK..",
                "...KK.KK...", ".....G.....", ".GG..G.....", "..GGGG..GG.", ".....GGGG..", ".....G....." } },
            { "Sun", new[] {
                ".....O.....", "..O..O..O..", "...YYYYY...", "..YYYYYYY..", ".YYYYYYYYY.", "OYYYYYYYYYO",
                ".YYYYYYYYY.", "..YYYYYYY..", "...YYYYY...", "..O..O..O..", ".....O....." } },
            { "Umbrella", new[] {
                ".....RR.....", "...RRWWRR...", "..RRRWWRRR..", ".RRRRWWRRRR.", "RRRRRWWRRRRR", "R..R.WW.R..R",
                ".....NN.....", ".....NN.....", ".....NN.....", ".....NN.....", "..NN.NN.....", "...NNN......" } },
            { "Candy", new[] {
                "PP..........PP", "PPP..KKKK..PPP", "PPPPKKWKWKPPPP", "PPPPKWKWKKPPPP", "PPPPKKWKWKPPPP",
                "PPP..KKKK..PPP", "PP..........PP" } },
            { "Balloon", new[] {
                "...RRRRR...", "..RRRRRRR..", ".RRWRRRRRR.", ".RWRRRRRRR.", ".RRRRRRRRR.", ".RRRRRRRRR.",
                "..RRRRRRR..", "...RRRRR...", "....RRR....", ".....X.....", "....X......", ".....X.....", "......X...." } },
            { "Crown", new[] {
                "Y....Y....Y", "YY..YYY..YY", "YYY.YYY.YYY", "YYYYYYYYYYY", "YYRYYBYYRYY", "YYYYYYYYYYY", "YYYYYYYYYYY" } },
            { "Diamond", new[] {
                "..BBBBBBB..", ".BWBBBBBWB.", "BBBBBBBBBBB", ".BBBBWBBBB.", "..BBBBBBB..", "...BBBBB...", "....BBB....", ".....B....." } },
            { "IceCream", new[] {
                "....KKK....", "..KKKKKKK..", ".KKWKKKKKK.", ".KKKKKKKKK.", "KKKKKKKKKKK", ".NNNNNNNNN.", "..NCNNNCN..",
                "..NNNCNNN..", "...NCNNN...", "...NNNCN...", "....NNN....", "....NCN....", ".....N....." } },
            { "Cherry", new[] {
                ".......GG...", "......GGG...", ".....G.G....", "....G...G...", "...G.....G..", "..RRR...RRR.",
                ".RRWRR.RRWRR", ".RRRRR.RRRRR", ".RRRRR.RRRRR", "..RRR...RRR." } },
            { "Butterfly", new[] {
                "PP.......PP", "PPP.....PPP", "POPP.X.PPOP", "PPPPPXPPPPP", ".PPPPXPPPP.", "..PPPXPPP..",
                ".PPPPXPPPP.", "POPPPXPPPOP", "PPP..X..PPP", ".P.......P." } },
            { "Car", new[] {
                "...RRRRR....", "..RBBRBBR...", ".RRBBRBBRR..", "RRRRRRRRRRRR", "RRRRRRRRRRRR", ".XXX....XXX.",
                ".XWX....XWX.", ".XXX....XXX." } },
            { "Sailboat", new[] {
                ".....W.....", ".....WW....", "....WWWW...", "...WWWWW...", "..WWWWWWW..", ".WWWWWWWW..",
                ".....N.....", "NNNNNNNNNNN", ".NNNNNNNNN.", "..NNNNNNN..", "BBBBBBBBBBB" } },
            { "Ghost", new[] {
                "...WWWWW...", "..WWWWWWW..", ".WWWWWWWWW.", ".WWXWWWXWW.", ".WWXWWWXWW.", ".WWWWWWWWW.",
                ".WWWWKWWWW.", ".WWWWWWWWW.", ".WWWWWWWWW.", ".WW.WWW.WW.", ".W...W...W." } },
            { "Penguin", new[] {
                "...XXXXX...", "..XXXXXXX..", "..XWXXXWX..", "..XXXOXXX..", ".XXWWWWWXX.", "XXWWWWWWWXX",
                "XXWWWWWWWXX", ".XWWWWWWWX.", ".XXWWWWWXX.", "..OO...OO.." } },
            { "Cactus", new[] {
                ".....Y.....", "....GGG....", "....GGG..G.", ".G..GGG..G.", ".G..GGGGGG.", ".GGGGGG....",
                "....GGG....", "....GGG....", "..OOOOOOO..", "..OOOOOOO..", "...OOOOO..." } },
            { "Snowman", new[] {
                "....XXX....", "....XXX....", "...XXXXX...", "...WWWWW...", "..WWXWXWW..", "..WWWOWWW..",
                "...WWWWW...", "..RRRRRRR..", ".WWWWXWWWW.", "WWWWWWWWWWW", "WWWWWXWWWWW", ".WWWWWWWWW.", "..WWWWWWW.." } },
            { "Robot", new[] {
                ".....Y.....", ".....X.....", "..XXXXXXX..", "..XWWWWWX..", "..XBWWWBX..", "..XWWWWWX..",
                "..XRRRRRX..", "..XXXXXXX..", "....XXX....", ".XXXXXXXXX.", ".XYXXXXXYX.", ".XXXXXXXXX." } },
            { "Frog", new[] {
                ".WW.....WW.", "WXWW...WWXW", "WWWGGGGGWWW", ".GGGGGGGGG.", "GGGGGGGGGGG", "GKKKKKKKKKG",
                "GGKKKKKKKGG", ".GGGGGGGGG.", "..GGGGGGG.." } },
            { "Tulip", new[] {
                "..R.R.R..", "..RRRRR..", "..RRRRR..", "..RRRRR..", "...RRR...", "....G....",
                ".GG.G.GG.", "..GGGGG..", "....G....", "....G...." } },
            { "Leaf", new[] {
                ".......GG", ".....GGGG", "...GGGGNG", "..GGGGNGG", ".GGGGNGGG", ".GGGNGGG.",
                "GGGNGGG..", "GGNGGG...", ".NGGG....", "N........" } },
        };

        /// <summary>Flat figure cells (x right, y up, z 0..1) from its text rows (top row first).</summary>
        public static int[] BuildFlat(string[] rows, out Vector3Int size)
        {
            int width = 0;
            for (int i = 0; i < rows.Length; i++)
            {
                width = Mathf.Max(width, rows[i].Length);
            }

            size = new Vector3Int(width, rows.Length, FlatDepth);
            int[] cells = NewCells(size);
            for (int r = 0; r < rows.Length; r++)
            {
                int y = rows.Length - 1 - r;
                for (int x = 0; x < rows[r].Length; x++)
                {
                    if (!Colours.TryGetValue(rows[r][x], out int colour))
                    {
                        continue;
                    }

                    for (int z = 0; z < FlatDepth; z++)
                    {
                        cells[Index(size, x, y, z)] = colour;
                    }
                }
            }

            return cells;
        }

        /// <summary>Recolours a figure: every cell of colour map[i,0] becomes map[i,1].</summary>
        public static void Recolour(int[] cells, int[,] map)
        {
            for (int i = 0; i < cells.Length; i++)
            {
                for (int m = 0; m < map.GetLength(0); m++)
                {
                    if (cells[i] == map[m, 0])
                    {
                        cells[i] = map[m, 1];
                        break;
                    }
                }
            }
        }

        // ---------- layered 3D shapes (failable levels) ----------

        public enum Shape
        {
            Cube,
            Sphere,
            Pyramid,
            Cylinder
        }

        /// <summary>
        /// A solid 3D shape coloured in shells from the outside in (shells[0] = outer skin). Each cube's shell = its
        /// distance (in cube steps) to the outside of the shape. Optional stripe colour on the outer skin.
        /// </summary>
        public static int[] BuildLayered(Shape shape, int n, int[] shells, int stripe, out Vector3Int size)
        {
            size = new Vector3Int(n, n, n);
            int[] cells = NewCells(size);
            for (int z = 0; z < n; z++)
            {
                for (int y = 0; y < n; y++)
                {
                    for (int x = 0; x < n; x++)
                    {
                        if (Inside(shape, n, x, y, z))
                        {
                            cells[Index(size, x, y, z)] = 0;
                        }
                    }
                }
            }

            int[] depth = Depth(cells, size);
            float mid = (n - 1) * 0.5f;
            for (int i = 0; i < cells.Length; i++)
            {
                if (cells[i] == Empty)
                {
                    continue;
                }

                int shell = Mathf.Min(depth[i], shells.Length - 1);
                cells[i] = shells[shell];
                Vector3Int c = Coord(size, i);
                bool band = Mathf.Abs(c.x - mid) < 1f || Mathf.Abs(c.z - mid) < 1f;
                if (shell == 0 && stripe >= 0 && band)
                {
                    cells[i] = stripe;
                }
            }

            return cells;
        }

        private static bool Inside(Shape shape, int n, int x, int y, int z)
        {
            float mid = (n - 1) * 0.5f;
            float r = n * 0.5f;
            float dx = x - mid;
            float dy = y - mid;
            float dz = z - mid;
            return shape switch
            {
                Shape.Sphere => (dx * dx) + (dy * dy) + (dz * dz) <= r * r,
                Shape.Cylinder => (dx * dx) + (dz * dz) <= r * r,
                Shape.Pyramid => Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dz)) <= r - (y * r / n) - 0.25f,
                _ => true
            };
        }

        /// <summary>Steps from each filled cell to the nearest empty / outside cell (0 = on the skin).</summary>
        public static int[] Depth(int[] cells, Vector3Int size)
        {
            int[] depth = new int[cells.Length];
            Queue<int> queue = new();
            for (int i = 0; i < cells.Length; i++)
            {
                depth[i] = int.MaxValue;
                if (cells[i] != Empty && TouchesOutside(cells, size, i))
                {
                    depth[i] = 0;
                    queue.Enqueue(i);
                }
            }

            while (queue.Count > 0)
            {
                int i = queue.Dequeue();
                Vector3Int c = Coord(size, i);
                foreach (Vector3Int step in Steps)
                {
                    Vector3Int n = c + step;
                    if (!InBounds(size, n))
                    {
                        continue;
                    }

                    int j = Index(size, n.x, n.y, n.z);
                    if (cells[j] != Empty && depth[j] > depth[i] + 1)
                    {
                        depth[j] = depth[i] + 1;
                        queue.Enqueue(j);
                    }
                }
            }

            return depth;
        }

        private static readonly Vector3Int[] Steps =
        {
            Vector3Int.right, Vector3Int.left, Vector3Int.up, Vector3Int.down, new(0, 0, 1), new(0, 0, -1)
        };

        private static bool TouchesOutside(int[] cells, Vector3Int size, int i)
        {
            Vector3Int c = Coord(size, i);
            foreach (Vector3Int step in Steps)
            {
                Vector3Int n = c + step;
                if (!InBounds(size, n) || cells[Index(size, n.x, n.y, n.z)] == Empty)
                {
                    return true;
                }
            }

            return false;
        }

        public static int Index(Vector3Int size, int x, int y, int z) => x + (size.x * (y + (size.y * z)));

        public static Vector3Int Coord(Vector3Int size, int i) =>
            new(i % size.x, (i / size.x) % size.y, i / (size.x * size.y));

        public static bool InBounds(Vector3Int size, Vector3Int c) =>
            c.x >= 0 && c.y >= 0 && c.z >= 0 && c.x < size.x && c.y < size.y && c.z < size.z;

        private static int[] NewCells(Vector3Int size)
        {
            int[] cells = new int[size.x * size.y * size.z];
            for (int i = 0; i < cells.Length; i++)
            {
                cells[i] = Empty;
            }

            return cells;
        }
    }
}
