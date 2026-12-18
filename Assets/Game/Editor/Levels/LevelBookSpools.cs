using System.Collections.Generic;
using UnityEngine;

namespace ThreadPuzzle.EditorTools.Levels
{
    /// <summary>
    /// How a level's cubes are cut into spools (developer, 2026-12-18): EVERY spool takes 10-20 cubes, the figure keeps
    /// its size, so a big figure gets more spools - and more columns (up to 6, the rack's width) to hold them. Easy levels
    /// use big spools (fewer taps), medium / hard ones smaller and uneven ones (more "not yet" spools fill the rack).
    /// </summary>
    public static class LevelBookSpools
    {
        public const int VisibleRows = 3;   // rows of a column that show above the power-up bar
        private const int MaxColumns = 6;   // as wide as the 6-slot rack: still fits the screen
        private const int Colors = 16;
        private const float EasySize = 18f;            // easy: big spools, few taps
        private static readonly Vector2 NormalSize = new(12f, 20f); // medium: tried anywhere in this range
        private static readonly Vector2 HardSize = new(10f, 13f);   // hard: many small spools fill the 5-slot rack

        /// <summary>
        /// How many spools the level gets (double colour spools included) and the tray that holds them: page.Columns is the
        /// least; more columns when needed, a 4th row only if even 6 columns are not enough.
        /// </summary>
        public static int Plan(int[] counts, Page page, int leastColumns, System.Random random)
        {
            int least = page.Duo;
            int most = page.Duo;
            int total = 0;
            for (int c = 0; c < Colors; c++)
            {
                least += Mathf.CeilToInt(counts[c] / (float)LevelBookSize.MaxSpool);
                most += counts[c] / LevelBookSize.MinSpool;
                total += counts[c];
            }

            Vector2 range = page.Tier == Tier.Normal ? NormalSize : HardSize;
            float size = page.Tier == Tier.Easy ? EasySize : Mathf.Lerp(range.x, range.y, (float)random.NextDouble());
            int want = Mathf.Clamp(Mathf.RoundToInt(total / size) + page.Duo, least, Mathf.Min(most, Mathf.Max(least, MaxColumns * VisibleRows)));
            page.Columns = Mathf.Clamp(Mathf.CeilToInt(want / (float)VisibleRows), leastColumns, MaxColumns);
            page.Rows = Mathf.Max(VisibleRows, Mathf.CeilToInt(want / (float)page.Columns));
            return want;
        }

        /// <summary>Cuts every colour into spools of 10-20 cubes, 'plain' spools in all (the double colour ones come after).</summary>
        public static List<LabSpool> Split(int[] counts, Page page, int plain, System.Random random, float[] depth)
        {
            float deepest = 0.001f;
            foreach (float d in depth)
            {
                deepest = Mathf.Max(deepest, d);
            }

            // medium / hard: the extra spools go mostly to BURIED colours (many small "not yet" spools), the outside colour
            // keeps few big ones - that is what fills a 5-slot rack while the player digs (random share per try)
            float bury = page.Tier >= Tier.Hard ? (float)random.NextDouble() * 3f : page.Tier == Tier.Normal ? (float)random.NextDouble() : 0f;
            bool uneven = page.Tier >= Tier.Normal;
            int[] parts = new int[Colors];
            int used = 0;
            for (int c = 0; c < Colors; c++)
            {
                parts[c] = Mathf.CeilToInt(counts[c] / (float)LevelBookSize.MaxSpool);
                used += parts[c];
            }

            // more parts go to colours that still have room: big colours (easy) or a random mix (medium / hard: a buried
            // colour cut into several small spools is what fills a 5-slot rack)
            float power = uneven ? 0.15f + (0.85f * (float)random.NextDouble()) : 1f;
            while (used < plain)
            {
                int pick = -1;
                float best = float.MinValue;
                for (int c = 0; c < Colors; c++)
                {
                    if (parts[c] >= counts[c] / LevelBookSize.MinSpool)
                    {
                        continue;
                    }

                    float score = Mathf.Pow(counts[c] / (float)(parts[c] + 1), power) * (uneven ? 0.6f + (0.8f * (float)random.NextDouble()) : 1f)
                        * Mathf.Pow(0.25f + (depth[c] / deepest), bury);
                    if (score > best)
                    {
                        best = score;
                        pick = c;
                    }
                }

                if (pick < 0)
                {
                    break;
                }

                parts[pick]++;
                used++;
            }

            List<LabSpool> spools = new();
            for (int c = 0; c < Colors; c++)
            {
                if (parts[c] > 0)
                {
                    Sizes(c, counts[c], parts[c], uneven, random, spools);
                }
            }

            return spools;
        }

        /// <summary>n cubes in p spools of 10-20 each: even, then (medium / hard) a few random moves that keep every spool in 10-20.</summary>
        private static void Sizes(int colour, int n, int p, bool uneven, System.Random random, List<LabSpool> into)
        {
            int[] size = new int[p];
            for (int i = 0; i < p; i++)
            {
                size[i] = (n / p) + (i < n % p ? 1 : 0);
            }

            for (int k = 0; uneven && p > 1 && k < p * 3; k++)
            {
                int a = random.Next(p);
                int b = random.Next(p);
                int move = 1 + random.Next(3);
                if (a != b && size[a] - move >= LevelBookSize.MinSpool && size[b] + move <= LevelBookSize.MaxSpool)
                {
                    size[a] -= move;
                    size[b] += move;
                }
            }

            for (int i = 0; i < p; i++)
            {
                into.Add(new LabSpool(colour, size[i]));
            }
        }
    }
}
