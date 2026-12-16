using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace ThreadPuzzle.EditorTools.Levels
{
    /// <summary>
    /// Puts a plan's features on a generated level: linked pairs, chains, locks (+ matching key cubes), ice and mystery
    /// covers on tray spools, and hidden cubes in the figure. One feature per spool; at least two front spools stay
    /// plain so the level can always start. Intro levels put the new feature on a FRONT spool where it is seen at once.
    /// </summary>
    public static class LevelFeatures
    {
        private const int Front = 0;
        private const int Second = 1;
        private const int Empty = -1;
        private const int MinPlainFronts = 2;
        private const int SecondIceExtra = 2;

        public static void Apply(SerializedObject level, LevelPlan plan, int[] cells, Vector3Int size)
        {
            SerializedProperty columns = level.FindProperty("_columns");
            HashSet<Vector2Int> used = new();
            if (plan.Trap)
            {
                ReserveTrap(columns, used, plan.TrapDepth);
            }
            for (int k = 0; k < plan.Linked; k++)
            {
                PlaceLinked(columns, used, k == 0 ? Front : Second);
            }

            for (int k = 0; k < plan.Chained; k++)
            {
                PlaceFlag(columns, used, k == 0 ? Front : Second, "_chained", true, true);
            }

            List<Vector2Int> locks = new();
            for (int k = 0; k < plan.Locked; k++)
            {
                Vector2Int at = plan.Intro ? PlaceFlag(columns, used, Front, "_locked", true, false) : PlaceBackLock(columns, used);
                if (at.x >= 0)
                {
                    locks.Add(at);
                }
            }

            for (int k = 0; k < plan.Frozen; k++)
            {
                Vector2Int at = PlaceFlag(columns, used, k == 0 ? Front : Second, "_frozen", false, false);
                if (at.x >= 0)
                {
                    Entry(columns, at).FindPropertyRelative("_frozen").intValue = plan.FrozenCount + (k * SecondIceExtra);
                }
            }

            for (int k = 0; k < plan.Mystery; k++)
            {
                PlaceFlag(columns, used, Second, "_mystery", true, false);
            }

            List<Vector3Int> keys = PickKeys(cells, size, ColoursAtOrBehind(columns, locks), locks.Count, plan.Is3D);
            if (keys.Count < locks.Count)
            {
                Debug.LogWarning($"[LevelFeatures] Level {plan.Level}: only {keys.Count} key(s) for {locks.Count} lock(s) - a lock may never open.");
            }
            List<Vector3Int> hidden = PickHidden(cells, size, plan.Hidden, keys, plan.Is3D);
            WriteCells(level.FindProperty("_keyCells"), keys);
            WriteCells(level.FindProperty("_hiddenCells"), hidden);
            level.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Trap levels: the inner-colour spools at the front of the odd columns stay plain, or the trap stops working.</summary>
        private static void ReserveTrap(SerializedProperty columns, HashSet<Vector2Int> used, int depth)
        {
            for (int c = 1; c < columns.arraySize; c += 2)
            {
                for (int r = Front; r < depth; r++)
                {
                    used.Add(new Vector2Int(c, r));
                }
            }
        }

        private static void PlaceLinked(SerializedProperty columns, HashSet<Vector2Int> used, int preferredRow)
        {
            for (int pass = 0; pass < 2; pass++)
            {
                int row = pass == 0 ? preferredRow : Second + 1;
                for (int c = 0; c + 1 < columns.arraySize; c++)
                {
                    Vector2Int a = new(c, row);
                    Vector2Int b = new(c + 1, row);
                    if (Exists(columns, a) && Exists(columns, b) && !used.Contains(a) && !used.Contains(b) && FrontsStayPlain(columns, used, a, b))
                    {
                        Entry(columns, a).FindPropertyRelative("_linkRight").boolValue = true;
                        used.Add(a);
                        used.Add(b);
                        return;
                    }
                }
            }
        }

        /// <summary>A lock on the LAST spool of a column (nothing waits behind it, so its key can't deadlock). Returns where, or (-1,-1).</summary>
        private static Vector2Int PlaceBackLock(SerializedProperty columns, HashSet<Vector2Int> used)
        {
            for (int i = 0; i < columns.arraySize; i++)
            {
                int c = (i + 1) % columns.arraySize;
                Vector2Int at = new(c, Spools(columns, c).arraySize - 1);
                if (at.y > Front && !used.Contains(at))
                {
                    Entry(columns, at).FindPropertyRelative("_locked").boolValue = true;
                    used.Add(at);
                    return at;
                }
            }

            return new Vector2Int(-1, -1);
        }

        /// <summary>Flags one free spool on the preferred row (falls back to the next rows). Returns where, or (-1,-1).</summary>
        private static Vector2Int PlaceFlag(SerializedProperty columns, HashSet<Vector2Int> used, int preferredRow, string field, bool isBool, bool needsNeighbour)
        {
            for (int row = preferredRow; row < preferredRow + 3; row++)
            {
                for (int i = 0; i < columns.arraySize; i++)
                {
                    int c = (i + 1) % columns.arraySize;
                    Vector2Int at = new(c, row);
                    if (!Exists(columns, at) || used.Contains(at) || !FrontsStayPlain(columns, used, at, at))
                    {
                        continue;
                    }

                    if (needsNeighbour && !HasPlainNeighbourFront(columns, used, c))
                    {
                        continue;
                    }

                    if (isBool)
                    {
                        Entry(columns, at).FindPropertyRelative(field).boolValue = true;
                    }

                    used.Add(at);
                    return at;
                }
            }

            return new Vector2Int(-1, -1);
        }

        private static bool HasPlainNeighbourFront(SerializedProperty columns, HashSet<Vector2Int> used, int column)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                Vector2Int front = new(column + side, Front);
                if (front.x >= 0 && front.x < columns.arraySize && Exists(columns, front) && !used.Contains(front))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Using these spots must still leave at least two plain front spools.</summary>
        private static bool FrontsStayPlain(SerializedProperty columns, HashSet<Vector2Int> used, Vector2Int a, Vector2Int b)
        {
            int plain = 0;
            for (int c = 0; c < columns.arraySize; c++)
            {
                Vector2Int front = new(c, Front);
                if (Exists(columns, front) && !used.Contains(front) && front != a && front != b)
                {
                    plain++;
                }
            }

            return plain >= MinPlainFronts || (a.y != Front && b.y != Front);
        }

        private static bool Exists(SerializedProperty columns, Vector2Int at) =>
            at.x >= 0 && at.x < columns.arraySize && at.y >= 0 && at.y < Spools(columns, at.x).arraySize;

        private static SerializedProperty Spools(SerializedProperty columns, int c) =>
            columns.GetArrayElementAtIndex(c).FindPropertyRelative("_spools");

        private static SerializedProperty Entry(SerializedProperty columns, Vector2Int at) =>
            Spools(columns, at.x).GetArrayElementAtIndex(at.y);

        // ---------- figure features ----------

        /// <summary>
        /// Colours of every locked spool and of every spool BEHIND a lock in its column. A key of such a colour could
        /// need a spool that is stuck behind the very lock it opens (deadlock), so keys never use these colours.
        /// </summary>
        private static List<int> ColoursAtOrBehind(SerializedProperty columns, List<Vector2Int> locks)
        {
            List<int> colours = new();
            for (int i = 0; i < locks.Count; i++)
            {
                SerializedProperty spools = Spools(columns, locks[i].x);
                for (int r = locks[i].y; r < spools.arraySize; r++)
                {
                    int colour = spools.GetArrayElementAtIndex(r).FindPropertyRelative("_color").intValue;
                    if (!colours.Contains(colour))
                    {
                        colours.Add(colour);
                    }
                }
            }

            return colours;
        }

        /// <summary>One key per lock: a cube on the camera side, of a colour that never waits behind a lock, near the upper middle.</summary>
        private static List<Vector3Int> PickKeys(int[] cells, Vector3Int size, List<int> lockedColours, int count, bool is3D)
        {
            List<Vector3Int> keys = new();
            if (count == 0)
            {
                return keys;
            }

            List<Vector3Int> candidates = FrontCells(cells, size, is3D);
            Vector2 aim = new(size.x * 0.5f, size.y * 0.65f);
            candidates.Sort((a, b) => Vector2.Distance(new Vector2(a.x, a.y), aim).CompareTo(Vector2.Distance(new Vector2(b.x, b.y), aim)));
            for (int i = 0; i < candidates.Count && keys.Count < count; i++)
            {
                Vector3Int c = candidates[i];
                int colour = cells[FigureLibrary.Index(size, c.x, c.y, c.z)];
                if (!lockedColours.Contains(colour) && !TooClose(keys, c))
                {
                    keys.Add(c);
                }
            }

            return keys;
        }

        /// <summary>
        /// Hidden cubes: flat figures hide whole 2-deep spots inside the shape (every side neighbour filled); 3D shapes
        /// hide spots on the camera-side skin. Picked around the middle, never on a key.
        /// </summary>
        private static List<Vector3Int> PickHidden(int[] cells, Vector3Int size, int count, List<Vector3Int> keys, bool is3D)
        {
            List<Vector3Int> hidden = new();
            if (count <= 0)
            {
                return hidden;
            }

            List<Vector3Int> spots = FrontCells(cells, size, is3D);
            Vector2 centre = new((size.x - 1) * 0.5f, (size.y - 1) * 0.5f);
            spots.Sort((a, b) => Vector2.Distance(new Vector2(a.x, a.y), centre).CompareTo(Vector2.Distance(new Vector2(b.x, b.y), centre)));
            for (int i = 0; i < spots.Count && hidden.Count < count * (is3D ? 1 : FigureLibrary.FlatDepth); i++)
            {
                Vector3Int s = spots[i];
                if (keys.Contains(s) || TooClose(hidden, s) || (!is3D && !Interior(cells, size, s)))
                {
                    continue;
                }

                hidden.Add(s);
                if (!is3D)
                {
                    hidden.Add(new Vector3Int(s.x, s.y, s.z + 1));
                }
            }

            return hidden;
        }

        private static bool TooClose(List<Vector3Int> taken, Vector3Int c)
        {
            for (int i = 0; i < taken.Count; i++)
            {
                if (Mathf.Abs(taken[i].x - c.x) + Mathf.Abs(taken[i].y - c.y) < 2)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Filled cells on the camera-side face (z = 0 layer for flat figures, first filled cube per column for 3D).</summary>
        private static List<Vector3Int> FrontCells(int[] cells, Vector3Int size, bool is3D)
        {
            List<Vector3Int> list = new();
            for (int y = 0; y < size.y; y++)
            {
                for (int x = 0; x < size.x; x++)
                {
                    for (int z = 0; z < size.z; z++)
                    {
                        if (cells[FigureLibrary.Index(size, x, y, z)] != Empty)
                        {
                            list.Add(new Vector3Int(x, y, z));
                            break;
                        }

                        if (!is3D)
                        {
                            break;
                        }
                    }
                }
            }

            return list;
        }

        private static bool Interior(int[] cells, Vector3Int size, Vector3Int c)
        {
            Vector3Int[] sides = { Vector3Int.right, Vector3Int.left, Vector3Int.up, Vector3Int.down };
            for (int i = 0; i < sides.Length; i++)
            {
                Vector3Int n = c + sides[i];
                if (!FigureLibrary.InBounds(size, n) || cells[FigureLibrary.Index(size, n.x, n.y, n.z)] == Empty)
                {
                    return false;
                }
            }

            return true;
        }

        private static void WriteCells(SerializedProperty list, List<Vector3Int> cells)
        {
            list.arraySize = cells.Count;
            for (int i = 0; i < cells.Count; i++)
            {
                list.GetArrayElementAtIndex(i).vector3IntValue = cells[i];
            }
        }
    }
}
