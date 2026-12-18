using System.Collections.Generic;
using ThreadPuzzle.Levels;
using UnityEditor;
using UnityEngine;

namespace ThreadPuzzle.EditorTools.Levels
{
    /// <summary>
    /// Level length and difficulty targets of the Level Book, from the studio's level design framework:
    /// - Play time grows slowly from 40 s (level 1) to 60 s (level 50); hard levels about 15 % longer (developer's choice
    ///   2026-12-17: "thora sa"). Length is NOT difficulty - it comes from thicker figures and more spools (more decisions).
    /// - Fail-rate bands per tier, scaled by where the level sits in its tier's window (framework: Easy 0-5 %,
    ///   Medium 5-15 %, Hard 25-50 %, Very Hard 50-75 %).
    /// Durations are ESTIMATES: perfect play fitted on the bot's real-speed times of the old 50 levels (+-2.6 s),
    /// plus a judged 2 s of thinking per tap. Fail rates come from LevelLab's sensible player (simulated, not calibrated
    /// with live data). Label them that way.
    /// </summary>
    public static class LevelBookLength
    {
        private const string FigureFolder = "Assets/Game/Levels/Figures/Figure_";
        private const int Empty = -1;
        private const int Colors = 16;
        private const int FirstLevel = 1;
        private const int LastLevel = 50;
        private const int PictureDepth = 3;      // figures this thin (or thinner) are pictures and may get thicker
        private const float StartSeconds = 40f;
        private const float EndSeconds = 60f;
        private const float HardLonger = 1.15f;
        private const float PerfectBase = 2.84f;  // fit: seconds = 2.84 + 0.0725 x cubes + 0.48 x taps
        private const float PerCube = 0.0725f;
        private const float PerTap = 0.48f;
        private const float ThinkPerTap = 2f;     // judgement: a player looks and decides before each tap
        private const float EveryTapExtra = 5f;   // levels without auto-send of the last spools take longer
        private const float MaxDepthShare = 0.5f; // depth at most half the width: it still turns on screen without clipping

        // tier windows: (first level, last level, fail at window start, fail at window end)
        private static readonly Vector4 MediumWindow = new(5, 50, 0.05f, 0.15f);
        private static readonly Vector4 HardWindow = new(9, 45, 0.25f, 0.50f);
        private static readonly Vector4 SuperWindow = new(19, 49, 0.50f, 0.75f);

        /// <summary>Play time the level should have (seconds, real player).</summary>
        public static float TargetSeconds(Page page)
        {
            float t = Mathf.InverseLerp(FirstLevel, LastLevel, page.Level);
            return Mathf.Lerp(StartSeconds, EndSeconds, t) * (page.Tier >= Tier.Hard ? HardLonger : 1f);
        }

        /// <summary>Estimated play time of a real player (seconds).</summary>
        public static float EstimateSeconds(int cubes, int taps, bool everyTap) =>
            PerfectBase + (PerCube * cubes) + ((PerTap + ThinkPerTap) * taps) + (everyTap ? EveryTapExtra : 0f);

        /// <summary>The fail rate a level should have (per attempt) and how far either side of it is still fine.</summary>
        public static Vector2 TargetFail(Page page) => page.Tier switch
        {
            Tier.Easy => new Vector2(0.02f, 0.03f),
            Tier.Normal => new Vector2(Scaled(MediumWindow, page.Level), 0.05f),
            Tier.Hard => new Vector2(Scaled(HardWindow, page.Level), 0.08f),
            _ => new Vector2(Scaled(SuperWindow, page.Level), 0.09f)
        };

        /// <summary>How far a sensible player's win rate is from the level's band (0 = inside).</summary>
        public static float Miss(Page page, float winRate)
        {
            Vector2 target = TargetFail(page);
            float fail = 1f - winRate;
            return Mathf.Max(0f, (target.x - target.y) - fail) + Mathf.Max(0f, fail - (target.x + target.y));
        }

        private static float Scaled(Vector4 window, int level) =>
            Mathf.Lerp(window.z, window.w, Mathf.InverseLerp(window.x, window.y, level));

        /// <summary>
        /// The figure as the level uses it: a thin picture gets thicker (layers repeated backwards, the picture on the
        /// outside unchanged) until the level reaches its play time. Saved as Figure_Deep_L&lt;n&gt;; the original figure is
        /// never changed. Returns the original when nothing changes.
        /// Note (tested 2026-12-17): a picture can NOT be made losable with 5 slots - not with colours hidden inside, not
        /// with shells, not with 15 spools or 4 slots (0-5 % even for random taps). Fail rate comes only from layered
        /// patchwork solids (PatchFigures), so Medium levels that need it use those (developer's choice: "mila jula").
        /// </summary>
        public static FigureData Shape(FigureData source, Page page)
        {
            Vector3Int size = source.Size;
            int cubes = Count(source);
            int depth = size.z;
            if (size.z <= PictureDepth && page.Patch == null)
            {
                float perCube = cubes / (float)size.z;
                float need = (TargetSeconds(page) - EstimateSeconds(0, page.Spools, page.EveryTap)) / PerCube;
                int maxDepth = Mathf.Max(size.z, Mathf.FloorToInt(Mathf.Max(size.x, size.y) * MaxDepthShare));
                depth = Mathf.Clamp(Mathf.RoundToInt(need / Mathf.Max(1f, perCube)), size.z, maxDepth);
            }

            if (depth == size.z)
            {
                return source;
            }

            Vector3Int deep = new(size.x, size.y, depth);
            int[] cells = new int[deep.x * deep.y * deep.z];
            for (int z = 0; z < deep.z; z++)
            {
                int from = SourceLayer(z, deep.z, size.z);
                for (int y = 0; y < deep.y; y++)
                {
                    for (int x = 0; x < deep.x; x++)
                    {
                        cells[x + (deep.x * (y + (deep.y * z)))] = source.GetCell(x + (size.x * (y + (size.y * from))));
                    }
                }
            }

            return Save(cells, deep, page.Level);
        }

        /// <summary>
        /// Which layer of the thin picture a layer of the thick one copies: the front and the back stay the picture's own
        /// front and back, every new layer in between copies its MIDDLE layer. So a picture whose middle is wider (its
        /// edges rounded off, like the level 1 popsicle) keeps that shape; repeating the front / back layers instead left
        /// a one-cube slab sticking out with deep slots beside it, which looked hollow (developer, 2026-12-18).
        /// </summary>
        private static int SourceLayer(int z, int depth, int sourceDepth)
        {
            if (z == 0 || sourceDepth == 1)
            {
                return 0;
            }

            return z == depth - 1 ? sourceDepth - 1 : (sourceDepth - 1) / 2 + (sourceDepth % 2 == 0 && z >= depth / 2 ? 1 : 0);
        }

        public static int Count(FigureData figure)
        {
            int cubes = 0;
            for (int i = 0; i < figure.CellCount; i++)
            {
                cubes += figure.GetCell(i) != Empty ? 1 : 0;
            }

            return cubes;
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
