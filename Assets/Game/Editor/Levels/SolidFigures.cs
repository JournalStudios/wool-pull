using System;
using System.Collections.Generic;
using UnityEngine;

namespace ThreadPuzzle.EditorTools.Levels
{
    /// <summary>
    /// Round, full 3D figures for levels 1-10 (our own designs, written as maths). They look good from every side while the
    /// figure turns, and several hide other colours INSIDE (pink heart core, cake, jam in the donut, rocket fuel).
    /// Axes: x right, y up, z = 0 is the side toward the camera. Colours: see FigureLibrary (letters = palette colours).
    /// </summary>
    public static class SolidFigures
    {
        private const int None = -1;
        private const int Red = 0, Blue = 1, Yellow = 2, Green = 3, Purple = 4, Orange = 5, Pink = 6, Brown = 7, Cream = 8, White = 9, Black = 10;

        public static readonly Dictionary<string, Func<(int[] cells, Vector3Int size)>> All = new()
        {
            { "Popsicle", Popsicle }, { "Heart", Heart }, { "Mushroom", Mushroom }, { "Strawberry", Strawberry }, { "Cupcake", Cupcake },
            { "Melon", Melon }, { "Donut", Donut }, { "Fish", Fish }, { "Cat", Cat }, { "Rocket", Rocket }
        };

        private static (int[], Vector3Int) Fill(int w, int h, int d, Func<int, int, int, int> colourAt)
        {
            Vector3Int size = new(w, h, d);
            int[] cells = new int[w * h * d];
            for (int z = 0; z < d; z++)
            {
                for (int y = 0; y < h; y++)
                {
                    for (int x = 0; x < w; x++)
                    {
                        cells[FigureLibrary.Index(size, x, y, z)] = colourAt(x, y, z);
                    }
                }
            }

            return (cells, size);
        }

        private static float Sq(float v) => v * v;

        private static bool Near(int x, int y, int z, float px, float py, float pz, float reach) =>
            Sq(x - px) + Sq(y - py) + Sq(z - pz) <= Sq(reach);

        // 1: chocolate dipped popsicle
        private static (int[], Vector3Int) Popsicle()
        {
            int[] frontDrip = { 8, 6, 8, 7, 5, 7 };
            int[] backDrip = { 7, 8, 6, 8, 7, 6 };
            return Fill(6, 11, 3, (x, y, z) =>
            {
                if (y < 3)
                {
                    return (x == 2 || x == 3) && z == 1 ? Cream : None;
                }

                bool side = x == 0 || x == 5;
                if ((side && z != 1) || (side && (y == 10 || y == 3)))
                {
                    return None;
                }

                int drip = z == 2 ? backDrip[x] : frontDrip[x];
                return y >= drip ? Brown : Pink;
            });
        }

        // 2: puffy heart, pink core inside
        private static (int[], Vector3Int) Heart()
        {
            string[] rows = { "....R....", "...RRR...", "..RRRRR..", ".RRRRRRR.", "RRRRRRRRR", "RRRRRRRRR", "RRRRRRRRR", ".RRR.RRR." };
            bool In(int x, int y) => x >= 0 && x < 9 && y >= 0 && y < 8 && rows[y][x] == 'R';
            bool Inner(int x, int y) => In(x, y) && In(x - 1, y) && In(x + 1, y) && In(x, y + 1) && (y == 0 || In(x, y - 1));
            return Fill(9, 8, 3, (x, y, z) =>
            {
                if (z == 1)
                {
                    return !In(x, y) ? None : Inner(x, y) ? Pink : Red;
                }

                if (!Inner(x, y))
                {
                    return None;
                }

                bool shine = z == 0 && ((x == 1 && (y == 5 || y == 4)) || (x == 2 && y == 6));
                return shine ? White : Red;
            });
        }

        // 3: toadstool with white dots all round
        private static (int[], Vector3Int) Mushroom()
        {
            float[] cap = { 3.6f, 3.6f, 2.9f, 1.9f };
            Vector3[] dots = { new(1.5f, 5f, 0.6f), new(4.5f, 6f, 1f), new(6f, 4.6f, 3.4f), new(0f, 5f, 3.5f), new(2.5f, 7f, 3.4f), new(4.6f, 5f, 5.6f), new(1.5f, 4.4f, 5.4f), new(4.6f, 4f, 0.4f) };
            return Fill(7, 8, 7, (x, y, z) =>
            {
                float r = Sq(x - 3) + Sq(z - 3);
                if (y < 4)
                {
                    return r <= (y == 0 ? 4.1f : 2.1f) ? Cream : None;
                }

                if (r > Sq(cap[y - 4]))
                {
                    return None;
                }

                if (y == 4 && r <= 4.1f)
                {
                    return Cream;
                }

                foreach (Vector3 dot in dots)
                {
                    if (Near(x, y, z, dot.x, dot.y, dot.z, 0.95f))
                    {
                        return White;
                    }
                }

                return Red;
            });
        }

        // 4: strawberry, white heart inside like a real one
        private static (int[], Vector3Int) Strawberry()
        {
            float[] body = { 1.2f, 2f, 2.6f, 3.2f, 3.6f, 3.6f, 2.9f };
            return Fill(7, 9, 7, (x, y, z) =>
            {
                float r = Sq(x - 3) + Sq(z - 3);
                if (y == 8)
                {
                    return r <= 1.1f ? Green : None;
                }

                if (y == 7)
                {
                    bool leaf = r <= 4.1f || (r <= 9.1f && (x == 3 || z == 3));
                    return leaf ? Green : None;
                }

                if (r > Sq(body[y]))
                {
                    return None;
                }

                bool skin = r > Sq(body[y] - 1.1f);
                if (!skin)
                {
                    return y > 0 && r <= 2.1f ? White : Red;
                }

                bool seed = y > 0 && y < 6 && ((x * 2) + (z * 3) + (y * 2)) % 5 == 0;
                return seed ? Yellow : Red;
            });
        }

        // 5: cupcake: striped paper cup, yellow cake inside, pink cream, cherry
        private static (int[], Vector3Int) Cupcake()
        {
            float[] shape = { 2.3f, 2.6f, 2.9f, 3.2f, 3.6f, 2.9f, 2.2f, 1.2f };
            return Fill(7, 10, 7, (x, y, z) =>
            {
                float r = Sq(x - 3) + Sq(z - 3);
                if (y >= 8)
                {
                    return r <= (y == 8 ? 1.1f : 0.1f) ? Red : None;
                }

                if (r > Sq(shape[y]))
                {
                    return None;
                }

                if (y < 4)
                {
                    bool paper = r > Sq(shape[y] - 1.05f);
                    return !paper ? Yellow : ((x + z) % 2 == 0 ? Brown : Cream);
                }

                return Pink;
            });
        }

        // 6: half a watermelon, cut side to the camera: striped rind, white, red with seeds
        private static (int[], Vector3Int) Melon()
        {
            HashSet<(int, int)> seeds = new() { (2, 5), (4, 6), (6, 5), (3, 3), (5, 3), (4, 4) };
            return Fill(9, 9, 5, (x, y, z) =>
            {
                float r = Mathf.Sqrt(Sq(x - 4) + Sq(y - 4) + Sq(z));
                if (r > 4.5f)
                {
                    return None;
                }

                if (r > 3.65f)
                {
                    return z > 0 && (x == 2 || x == 4 || x == 6) ? Black : Green;
                }

                if (r > 2.9f)
                {
                    return White;
                }

                return (z == 0 || z == 2) && seeds.Contains((x, y)) ? Black : Red;
            });
        }

        // 7: glazed donut with sprinkles, jam inside
        private static (int[], Vector3Int) Donut()
        {
            Dictionary<(int, int), int> sprinkles = new()
            {
                { (2, 8), White }, { (5, 9), Yellow }, { (8, 8), Blue }, { (9, 5), White }, { (8, 2), Yellow }, { (5, 1), Blue }, { (2, 2), White },
                { (1, 5), Yellow }, { (3, 9), Blue }, { (7, 9), White }, { (9, 3), Blue }, { (3, 1), Yellow }
            };
            return Fill(11, 11, 4, (x, y, z) =>
            {
                float radial = Mathf.Sqrt(Sq(x - 5) + Sq(y - 5)) - 3.6f;
                float dz = z - 1.5f;
                if (Sq(radial) + Sq(dz) > 3.6f)
                {
                    return None;
                }

                if (z == 0)
                {
                    return sprinkles.TryGetValue((x, y), out int sprinkle) ? sprinkle : Pink;
                }

                if (z < 3 && Mathf.Abs(radial) < 0.75f)
                {
                    return Red;
                }

                return z == 1 ? Pink : Brown;
            });
        }

        // 8: clown fish, round body, blue tail
        private static (int[], Vector3Int) Fish()
        {
            return Fill(13, 9, 5, (x, y, z) =>
            {
                float dx = (x - 4.4f) / 4.9f, dy = (y - 4f) / 3.5f, dz = (z - 2f) / 2.5f;
                if ((dx * dx) + (dy * dy) + (dz * dz) <= 1f)
                {
                    bool outer = z == 0 || z == 4 || (dx * dx) + (dy * dy) + (Sq((Mathf.Abs(z - 2f) + 1f) / 2.5f)) > 1f;
                    if (outer && z != 2 && x == 2 && y == 5)
                    {
                        return Black;
                    }

                    if (x == 4 || x == 7)
                    {
                        return White;
                    }

                    return Orange;
                }

                bool thin = z >= 1 && z <= 3;
                if (x >= 9 && thin)
                {
                    float half = 0.6f + ((x - 9) * 1.05f);
                    bool notch = x == 12 && Mathf.Abs(y - 4) < 1;
                    return Mathf.Abs(y - 4) <= half && !notch ? Blue : None;
                }

                bool fin = z == 2 && ((y >= 7 && x >= 3 && x <= 6 && x >= 3 + (y - 7)) || (y <= 1 && x >= 4 && x <= 6 - (1 - y)));
                return fin ? Yellow : None;
            });
        }

        // 9: sitting kitten
        private static (int[], Vector3Int) Cat()
        {
            return Fill(8, 12, 7, (x, y, z) =>
            {
                // ears
                if (y >= 10)
                {
                    bool left = x <= 2, right = x >= 5;
                    int step = left ? x : 7 - x;
                    bool ear = (left || right) && (z == 1 || z == 2) && (y == 10 ? step <= 2 : y == 11 && step >= 0 && step <= 1 && z == 1);
                    return !ear ? None : (z == 1 && step == 1 && y == 10 ? Pink : Orange);
                }

                // head
                if (y >= 5)
                {
                    if (z > 4)
                    {
                        return None;
                    }

                    bool edgeX = x == 0 || x == 7, edgeY = y == 5 || y == 9, edgeZ = z == 0 || z == 4;
                    if ((edgeX && edgeY) || (edgeX && edgeZ) || (edgeY && edgeZ))
                    {
                        return None;
                    }

                    if (z == 0)
                    {
                        if ((x == 2 || x == 5) && (y == 7 || y == 8))
                        {
                            return Black;
                        }

                        if (y == 6)
                        {
                            return x == 3 || x == 4 ? Pink : White;
                        }
                    }

                    if (!edgeX && !edgeY && !edgeZ)
                    {
                        return Cream;
                    }

                    bool stripe = (z == 0 && y == 8 && (x == 3 || x == 4)) || (y == 9 && (z == 1 || z == 3) && x >= 2 && x <= 5) || (z == 4 && y == 7);
                    return stripe ? Brown : Orange;
                }

                // tail
                if (z == 6)
                {
                    return (x == 5 && y <= 3) ? (y == 3 ? White : Orange) : (x == 6 && y == 0 ? Orange : None);
                }

                // body and paws
                if (x < 1 || x > 6 || z < 1)
                {
                    return z == 0 && y == 0 && (x == 2 || x == 5) ? White : None;
                }

                if ((x == 1 || x == 6) && (z == 1 || z == 5))
                {
                    return None;
                }

                if (z == 1 && x >= 2 && x <= 5 && y >= 1)
                {
                    return White;
                }

                if (y >= 1 && x >= 2 && x <= 5 && z >= 2 && z <= 4)
                {
                    return Pink;
                }

                return (y == 1 || y == 3) && (x == 1 || x == 6 || z == 5) ? Brown : Orange;
            });
        }

        // 10: rocket with a purple fuel core
        private static (int[], Vector3Int) Rocket()
        {
            float[] nose = { 2.3f, 1.5f, 1.1f, 0.4f };
            return Fill(9, 15, 9, (x, y, z) =>
            {
                float r = Sq(x - 4) + Sq(z - 4);
                bool axis = x == 4 || z == 4;
                int away = Mathf.Abs(x - 4) + Mathf.Abs(z - 4);
                if (y < 3)
                {
                    float flame = y == 0 ? 0.1f : 1.1f;
                    return r > flame ? None : (y == 1 ? Yellow : Orange);
                }

                if (y >= 11)
                {
                    return r <= Sq(nose[y - 11]) ? Red : None;
                }

                if (axis && away == 3 && y <= 6)
                {
                    return Red;
                }

                if (axis && away == 4 && y <= 5)
                {
                    return Red;
                }

                if (y == 3)
                {
                    return r <= 4.1f ? Black : None;
                }

                if (r > 5.3f)
                {
                    return None;
                }

                if (r <= 1.1f)
                {
                    return Purple;
                }

                bool window = (y == 8 || y == 9) && (z == 2 || z == 6);
                return window ? Blue : White;
            });
        }
    }
}
