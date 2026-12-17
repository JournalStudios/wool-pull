using System.Collections.Generic;
using System.Text;
using ThreadPuzzle.Levels;
using UnityEditor;
using UnityEngine;

namespace ThreadPuzzle.EditorTools.Levels
{
    /// <summary>
    /// Writes the trays of all 50 levels from LevelBook. For each level it tries many spool orders and blocker places,
    /// plays every one in LevelLab (the rules without graphics) and keeps the first that is winnable AND as hard as the
    /// page asks: Easy = a sensible player nearly always wins, Hard = wins about 1 game in 3, Super Hard = about 1 in 10 or less
    /// without real planning. The winning order found is stored on the level (QA auto-play follows it).
    /// REPLACES figure, tray, blockers and difficulty of the level prefabs; their layout (anchors, spacing) is untouched.
    /// </summary>
    public static class LevelBookBuilder
    {
        private const string LevelFolder = "Assets/Game/Resources/Levels/Level_";
        private const string FigureFolder = "Assets/Game/Levels/Figures/Figure_";
        private const int Slots = 5;
        private const int Rows = 3;        // rows of a normal column that fit on screen above the power-up bar
        private const int BasketRows = 5;  // a basket column: the front spool + up to 4 hidden in the basket
        private const int Tries = 400;
        private const int Games = 80;
        private const int Empty = -1;
        private const int Colors = 16;
        private const float PatchSpan = 2.3f; // a layered solid is this wide (metres): it clears the power-up row while turning
        private const int ReviveGames = 40;
        private const int ReviveMoves = 3;      // GameConfig Rush Revive Moves
        private const float ReviveNeeded = 0.8f; // framework: common fails of a hard level are saved by ONE revive
        private const float InBand = 0.001f;

        [MenuItem("Thread Puzzle/Levels/Rebuild All 50 Levels (Level Book)")]
        private static void BuildFromMenu() => Debug.Log("[LevelBook]\n" + Build(1, 50));

        public static string Build(int from, int to)
        {
            StringBuilder log = new();
            foreach (Page page in LevelBook.All())
            {
                if (page.Level >= from && page.Level <= to)
                {
                    log.AppendLine(BuildLevel(page));
                }
            }

            AssetDatabase.SaveAssets();
            return log.ToString();
        }

        private static string BuildLevel(Page page)
        {
            FigureData figure = page.Patch != null ? PatchFigure(page) : AssetDatabase.LoadAssetAtPath<FigureData>(FigureFolder + page.Figure + ".asset");
            if (figure == null)
            {
                return $"L{page.Level}: figure {page.Figure} not found";
            }

            figure = LevelBookLength.Shape(figure, page); // thicker for play time, buried colours on medium / hard levels

            int[] cells = new int[figure.CellCount];
            int[] counts = new int[Colors];
            for (int i = 0; i < cells.Length; i++)
            {
                cells[i] = figure.GetCell(i);
                if (cells[i] != Empty)
                {
                    counts[cells[i]]++;
                }
            }

            System.Random random = new(page.Level * 977);
            List<LabSpool>[] best = null;
            List<int> bestSolution = new();
            List<int> solution = new();
            float bestMiss = float.MaxValue;
            float bestRate = 0f;
            float bestRevive = 1f;
            bool hard = page.Tier >= Tier.Hard;
            int tries = 0;
            float[] depth = ColourDepths(cells, figure.Size);
            for (; tries < Tries && bestMiss > InBand; tries++)
            {
                List<LabSpool> spools = Split(counts, page, random);
                Order(spools, depth, page.Tier, random);
                List<LabSpool>[] columns = Deal(spools, page, random, out bool[] basket);
                if (!Decorate(columns, basket, page, random))
                {
                    continue;
                }

                LevelLab lab = new(cells, figure.Size, columns, Slots);
                if (!lab.Solve(solution))
                {
                    continue;
                }

                float rate = lab.SensibleWinRate(Games, random);
                float miss = LevelBookLength.Miss(page, rate);
                float revive = 1f;
                if (hard && miss < InBand) // only a tray in its band is worth the (slower) revive check
                {
                    revive = lab.ReviveRate(ReviveGames, random, ReviveMoves);
                    miss += Mathf.Max(0f, ReviveNeeded - revive);
                }

                if (miss < bestMiss)
                {
                    bestMiss = miss;
                    bestRate = rate;
                    bestRevive = revive;
                    best = columns;
                    bestSolution = new List<int>(solution);
                    _basket = basket;
                }
            }

            if (best == null)
            {
                return $"L{page.Level}: NO winnable tray found - change its page";
            }

            float lucky = new LevelLab(cells, figure.Size, best, Slots).LuckyWinRate(Games, random);
            Write(page, figure, best, _basket, bestSolution);
            int spoolCount = 0;
            foreach (List<LabSpool> column in best)
            {
                spoolCount += column.Count;
            }

            Vector2 band = LevelBookLength.TargetFail(page);
            int cubes = LevelBookLength.Count(figure);
            float seconds = LevelBookLength.EstimateSeconds(cubes, bestSolution.Count, page.EveryTap);
            return $"L{page.Level} {page.Tier}{(bestMiss > InBand ? " (!) not in its band" : "")}: fail {1f - bestRate:P0} (target {band.x:P0} +-{band.y:P0}), luck wins {lucky:P0}, "
                + (hard ? $"revive saves {bestRevive:P0}, " : "")
                + $"{spoolCount} spools, {bestSolution.Count} taps, {cubes} cubes {figure.Size}, ~{seconds:F0} s (target {LevelBookLength.TargetSeconds(page):F0}), {tries} tries";
        }

        private static bool[] _basket;

        /// <summary>Builds (or rebuilds) the layered solid of a hard page as Figure_Patch_L<level>; the page then uses it.</summary>
        private static FigureData PatchFigure(Page page)
        {
            int[] cells = PatchFigures.Build((PatchFigures.Solid)page.Patch[0], page.Patch[1], page.Colours, page.Patch[2], page.Patch[3], out Vector3Int size, page.Patch[4]);
            string path = FigureFolder + "Patch_L" + page.Level + ".asset";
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
            page.Cube = PatchSpan / page.Patch[1];
            return figure;
        }

        // ---------- spools ----------

        /// <summary>Cuts every colour's cubes into spools so the level has about page.Spools of them (never more than fit on screen).</summary>
        private static List<LabSpool> Split(int[] counts, Page page, System.Random random)
        {
            int room = ((page.Columns - page.Baskets) * Rows) + (page.Baskets * BasketRows);
            int want = Mathf.Min(page.Spools, room);
            int total = 0;
            int used = 0;
            foreach (int n in counts)
            {
                total += n;
            }

            // Easy levels: spools in proportion to the cubes. Medium and hard ones try uneven cuts too (a small buried colour
            // in several little spools), because with 5 slots only many "useless for now" spools make a level hard.
            bool uneven = page.Tier >= Tier.Normal; // medium too: a hidden colour in several small spools is what makes 5 slots fill up
            float power = uneven ? 0.15f + (0.85f * (float)random.NextDouble()) : 1f;
            float[] weight = new float[Colors];
            float weights = 0f;
            for (int c = 0; c < Colors; c++)
            {
                weight[c] = counts[c] > 0 ? Mathf.Pow(counts[c], power) * (uneven ? 0.6f + (0.8f * (float)random.NextDouble()) : 1f) : 0f;
                weights += weight[c];
            }

            int[] parts = new int[Colors];
            for (int c = 0; c < Colors; c++)
            {
                if (counts[c] > 0)
                {
                    parts[c] = Mathf.Clamp(Mathf.RoundToInt(weight[c] * want / weights), 1, counts[c]);
                    used += parts[c];
                }
            }

            while (used != want) // give to / take from the colour with the biggest / smallest spools
            {
                int pick = -1;
                float edge = used < want ? 0f : float.MaxValue;
                for (int c = 0; c < Colors; c++)
                {
                    if (counts[c] == 0 || (used > want && parts[c] <= 1) || (used < want && parts[c] >= counts[c]))
                    {
                        continue;
                    }

                    float size = counts[c] / (float)parts[c];
                    if (used < want ? size > edge : size < edge)
                    {
                        edge = size;
                        pick = c;
                    }
                }

                if (pick < 0)
                {
                    break;
                }

                parts[pick] += used < want ? 1 : -1;
                used += used < want ? 1 : -1;
            }

            List<LabSpool> spools = new();
            for (int c = 0; c < Colors; c++)
            {
                int left = counts[c];
                for (int k = parts[c]; k > 0; k--)
                {
                    int size = k == 1 ? left : Mathf.Clamp(Mathf.RoundToInt(left / (float)k * (0.85f + (0.3f * (float)random.NextDouble()))), 1, left - (k - 1));
                    spools.Add(new LabSpool(c, size));
                    left -= size;
                }
            }

            return spools;
        }

        /// <summary>
        /// The order the spools are dealt in (first = front row). Easy: colours on the outside of the figure come first,
        /// so the first taps always work. Normal: mostly shuffled, with a random share of buried colours first. Hard / Super Hard: buried colours come first - the front
        /// rows are "not yet" spools and the player has to dig for the right one - with a random share of shuffle, so
        /// the search finds a tray exactly as hard as wanted.
        /// </summary>
        private static void Order(List<LabSpool> spools, float[] depth, Tier tier, System.Random random)
        {
            float bury = tier switch
            {
                Tier.Easy => -1f,
                Tier.Normal => 0.2f + (0.8f * (float)random.NextDouble()), // Medium (framework 5-15 % fail): some digging
                _ => 0.25f + (0.75f * (float)random.NextDouble())
            };
            float deepest = 0.001f;
            foreach (float d in depth)
            {
                deepest = Mathf.Max(deepest, d);
            }

            Dictionary<LabSpool, float> key = new();
            foreach (LabSpool spool in spools)
            {
                key[spool] = (-bury * depth[spool.Color] / deepest) + ((1f - Mathf.Abs(bury)) * (float)random.NextDouble()) + (0.05f * (float)random.NextDouble());
            }

            spools.Sort((a, b) => key[a].CompareTo(key[b]));
        }

        /// <summary>How deep each colour lies in the figure on average (0 = all on the outside).</summary>
        private static float[] ColourDepths(int[] cells, Vector3Int size)
        {
            int[] depth = new int[cells.Length];
            Queue<int> queue = new();
            int[] step = { 1, -1, size.x, -size.x, size.x * size.y, -size.x * size.y };
            bool[] Inside(int i) => new[] { (i % size.x) + 1 < size.x, i % size.x > 0, (i / size.x % size.y) + 1 < size.y, i / size.x % size.y > 0, (i / (size.x * size.y)) + 1 < size.z, i / (size.x * size.y) > 0 };
            for (int i = 0; i < cells.Length; i++)
            {
                depth[i] = -1;
                if (cells[i] == Empty)
                {
                    continue;
                }

                bool[] inside = Inside(i);
                for (int n = 0; n < step.Length && depth[i] < 0; n++)
                {
                    if (!inside[n] || cells[i + step[n]] == Empty)
                    {
                        depth[i] = 0;
                        queue.Enqueue(i);
                    }
                }
            }

            while (queue.Count > 0)
            {
                int i = queue.Dequeue();
                bool[] inside = Inside(i);
                for (int n = 0; n < step.Length; n++)
                {
                    if (inside[n] && cells[i + step[n]] != Empty && depth[i + step[n]] < 0)
                    {
                        depth[i + step[n]] = depth[i] + 1;
                        queue.Enqueue(i + step[n]);
                    }
                }
            }

            float[] sum = new float[Colors];
            int[] count = new int[Colors];
            for (int i = 0; i < cells.Length; i++)
            {
                if (cells[i] != Empty)
                {
                    sum[cells[i]] += depth[i];
                    count[cells[i]]++;
                }
            }

            for (int c = 0; c < Colors; c++)
            {
                sum[c] = count[c] > 0 ? sum[c] / count[c] : 0f;
            }

            return sum;
        }

        /// <summary>Deals the spools, in the order given, row by row into columns of nearly equal length (basket columns may be longer).</summary>
        private static List<LabSpool>[] Deal(List<LabSpool> spools, Page page, System.Random random, out bool[] basket)
        {
            basket = new bool[page.Columns];
            for (int b = 0; b < page.Baskets; b++)
            {
                int c = random.Next(page.Columns);
                while (basket[c])
                {
                    c = (c + 1) % page.Columns;
                }

                basket[c] = true;
            }

            List<LabSpool>[] columns = new List<LabSpool>[page.Columns];
            for (int c = 0; c < page.Columns; c++)
            {
                columns[c] = new List<LabSpool>();
            }

            foreach (LabSpool spool in spools)
            {
                int pick = -1;
                float fill = float.MaxValue;
                int start = random.Next(page.Columns);
                for (int k = 0; k < page.Columns; k++)
                {
                    int c = (start + k) % page.Columns;
                    int room = basket[c] ? BasketRows : Rows;
                    // a basket column fills up first to 3 (so it really hides something), the rest evenly
                    float ratio = columns[c].Count >= room ? float.MaxValue : basket[c] && columns[c].Count < Rows ? -1f + (columns[c].Count * 0.1f) : columns[c].Count / (float)room;
                    if (ratio < fill)
                    {
                        fill = ratio;
                        pick = c;
                    }
                }

                if (pick >= 0)
                {
                    columns[pick].Add(spool);
                }
            }

            return columns;
        }

        // ---------- blockers ----------

        /// <summary>Puts the page's blockers on free spools. False = this deal has no room for them.</summary>
        private static bool Decorate(List<LabSpool>[] columns, bool[] basket, Page page, System.Random random)
        {
            HashSet<Vector2Int> used = new();
            for (int k = 0; k < page.Locks; k++)
            {
                if (!Pick(columns, basket, used, random, page.Intro ? 0 : 0, page.Intro ? 0 : Rows - 1, -1, out Vector2Int padlock)
                    || !Pick(columns, basket, used, random, 1, Rows - 1, padlock.x, out Vector2Int key))
                {
                    return false;
                }

                columns[padlock.x][padlock.y].Locked = true;
                columns[key.x][key.y].Key = true;
            }

            for (int k = 0; k < page.Links; k++)
            {
                if (!Pick(columns, basket, used, random, 0, page.Intro ? 0 : 1, -1, out Vector2Int a)
                    || !Pick(columns, basket, used, random, 0, page.Intro ? 0 : 1, a.x, out Vector2Int b))
                {
                    return false;
                }

                Vector2Int left = a.x < b.x ? a : b;
                Vector2Int right = a.x < b.x ? b : a;
                columns[left.x][left.y].LinkColumn = right.x;
                columns[left.x][left.y].LinkRow = right.y;
            }

            foreach (int count in page.Frozen)
            {
                if (!Pick(columns, basket, used, random, 0, page.Intro ? 0 : 1, -1, out Vector2Int at))
                {
                    return false;
                }

                columns[at.x][at.y].Frozen = count;
            }

            foreach (int spare in page.Rush)
            {
                if (!Pick(columns, basket, used, random, 0, page.Intro ? 0 : 1, -1, out Vector2Int at))
                {
                    return false;
                }

                columns[at.x][at.y].Rush = at.y + spare; // moves needed to reach it + spare ones
            }

            for (int k = 0; k < page.Mystery; k++)
            {
                if (!Pick(columns, basket, used, random, 1, Rows - 1, -1, out Vector2Int at))
                {
                    return false;
                }

                columns[at.x][at.y].Mystery = true;
            }

            return true;
        }

        /// <summary>A random free spool in rows minRow..maxRow, outside basket columns and outside column 'avoid'.</summary>
        private static bool Pick(List<LabSpool>[] columns, bool[] basket, HashSet<Vector2Int> used, System.Random random, int minRow, int maxRow, int avoid,
            out Vector2Int cell)
        {
            List<Vector2Int> free = new();
            for (int c = 0; c < columns.Length; c++)
            {
                for (int r = minRow; r <= maxRow && r < columns[c].Count && !basket[c] && c != avoid; r++)
                {
                    if (!used.Contains(new Vector2Int(c, r)))
                    {
                        free.Add(new Vector2Int(c, r));
                    }
                }
            }

            cell = free.Count > 0 ? free[random.Next(free.Count)] : default;
            used.Add(cell);
            return free.Count > 0;
        }

        // ---------- prefab ----------

        private static void Write(Page page, FigureData figure, List<LabSpool>[] columns, bool[] basket, List<int> solution)
        {
            string path = LevelFolder + page.Level + ".prefab";
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            SerializedObject level = new(root.GetComponent<LevelHandler>());
            level.FindProperty("_figureData").objectReferenceValue = figure;
            level.FindProperty("_cubeSize").floatValue = page.Cube;
            level.FindProperty("_rackSlotOverride").intValue = 0; // every level: the game's 5 slots
            level.FindProperty("_keyCells").arraySize = 0;
            level.FindProperty("_hiddenCells").arraySize = 0;
            level.FindProperty("_autoSendLast").boolValue = !page.EveryTap;
            level.FindProperty("_difficulty").enumValueIndex = page.Tier == Tier.Hard ? 1 : page.Tier == Tier.Super ? 2 : 0;
            SerializedProperty steps = level.FindProperty("_solution");
            steps.arraySize = solution.Count;
            for (int i = 0; i < solution.Count; i++)
            {
                steps.GetArrayElementAtIndex(i).intValue = solution[i];
            }

            SerializedProperty list = level.FindProperty("_columns");
            list.arraySize = columns.Length;
            for (int c = 0; c < columns.Length; c++)
            {
                SerializedProperty column = list.GetArrayElementAtIndex(c);
                column.FindPropertyRelative("_basket").boolValue = basket[c];
                SerializedProperty spools = column.FindPropertyRelative("_spools");
                spools.arraySize = columns[c].Count;
                for (int r = 0; r < columns[c].Count; r++)
                {
                    LabSpool spool = columns[c][r];
                    SerializedProperty entry = spools.GetArrayElementAtIndex(r);
                    entry.FindPropertyRelative("_color").intValue = spool.Color;
                    entry.FindPropertyRelative("_count").intValue = spool.Count;
                    entry.FindPropertyRelative("_mystery").boolValue = spool.Mystery;
                    entry.FindPropertyRelative("_frozen").intValue = spool.Frozen;
                    entry.FindPropertyRelative("_chained").boolValue = false;
                    entry.FindPropertyRelative("_linkRight").boolValue = spool.LinkColumn >= 0;
                    entry.FindPropertyRelative("_linkOffset").vector2IntValue = spool.LinkColumn >= 0 ? new Vector2Int(spool.LinkColumn - c, spool.LinkRow - r) : Vector2Int.zero;
                    entry.FindPropertyRelative("_locked").boolValue = spool.Locked;
                    entry.FindPropertyRelative("_key").boolValue = spool.Key;
                    entry.FindPropertyRelative("_rush").intValue = spool.Rush;
                }
            }

            level.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
        }
    }
}
