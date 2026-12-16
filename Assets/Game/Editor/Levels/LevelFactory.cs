using System.Collections.Generic;
using ThreadPuzzle.Core;
using ThreadPuzzle.Levels;
using UnityEditor;
using UnityEngine;

namespace ThreadPuzzle.EditorTools.Levels
{
    /// <summary>
    /// Builds levels 13-50 from LevelPlans: figure asset, level prefab (copied from Level_Template so the layout
    /// anchors match), tray columns and features. A level whose prefab already exists is SKIPPED - designer edits are
    /// never overwritten (delete the prefab to rebuild it).
    /// </summary>
    public static class LevelFactory
    {
        private const string TemplatePath = "Assets/Game/Prefabs/Level_Template.prefab";
        private const string LevelFolder = "Assets/Game/Resources/Levels/";
        private const string FigureFolder = "Assets/Game/Levels/Figures/";
        private const string PalettePath = "Assets/Game/Data/YarnPalette.asset";
        private const float FlatWidth = 3.2f;
        private const float FlatHeight = 4f;
        private const float ShapeSpan = 2.3f;
        private const int Empty = -1;

        [MenuItem("Thread Puzzle/Levels/Build Levels 13-50")]
        private static void BuildFromMenu() => Debug.Log("[LevelFactory] " + BuildAll());

        public static string BuildAll() => Build(int.MinValue, int.MaxValue);

        public static string Build(int from, int to)
        {
            YarnPalette palette = AssetDatabase.LoadAssetAtPath<YarnPalette>(PalettePath);
            int built = 0;
            int skipped = 0;
            foreach (LevelPlan plan in LevelPlans.All())
            {
                if (plan.Level < from || plan.Level > to)
                {
                    continue;
                }

                if (AssetDatabase.LoadAssetAtPath<GameObject>(LevelPath(plan.Level)) != null)
                {
                    skipped++;
                    continue;
                }

                BuildLevel(plan, palette);
                built++;
            }

            AssetDatabase.SaveAssets();
            return $"built {built}, skipped {skipped} (already exist)";
        }

        public static string LevelPath(int level) => LevelFolder + "Level_" + level + ".prefab";

        private static void BuildLevel(LevelPlan plan, YarnPalette palette)
        {
            int[] cells = FigureCells(plan, out Vector3Int size);
            FigureData figure = SaveFigure(plan, cells, size);
            string path = LevelPath(plan.Level);
            AssetDatabase.CopyAsset(TemplatePath, path);
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            root.name = "Level_" + plan.Level;
            LevelHandler level = root.GetComponent<LevelHandler>();
            level.EditorSetFigure(figure);

            int seed = plan.Seed != 0 ? plan.Seed : plan.Level * 7;
            string error = SpoolColumnGenerator.Generate(figure, palette.Count, plan.MinSize, plan.MaxSize, plan.Columns, seed, level.EditorColumns);
            if (error != null)
            {
                Debug.LogWarning($"[LevelFactory] Level {plan.Level}: {error}");
            }

            if (plan.Trap)
            {
                Trap(level.EditorColumns, plan);
            }

            SerializedObject so = new(level);
            so.FindProperty("_cubeSize").floatValue = CubeSize(plan, size);
            if (plan.Trap)
            {
                // One slot fewer than usual: picking the inner colours first really fills the rack (the level can be lost).
                so.FindProperty("_rackSlotOverride").intValue = plan.TrapRack;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            LevelFeatures.Apply(so, plan, cells, size);
            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
        }

        /// <summary>
        /// Trap tray: the odd columns open with inner-colour spools (plan.TrapDepth each) - tempting but wrong,
        /// since those colours are buried; the even columns open with outer colours (the right first picks). Everything
        /// outer spools stay in the even columns, buried colours go to the back of all columns.
        /// </summary>
        private static void Trap(List<SpoolColumn> columns, LevelPlan plan)
        {
            List<SpoolEntry> inner = new();
            List<SpoolEntry> outer = new();
            for (int c = 0; c < columns.Count; c++)
            {
                foreach (SpoolEntry entry in columns[c].EditorSpools)
                {
                    bool onSkin = entry.Color == plan.Shells[0] || entry.Color == plan.Stripe;
                    (onSkin ? outer : inner).Add(entry);
                }

                columns[c].EditorSpools.Clear();
            }

            inner.Sort((a, b) => System.Array.IndexOf(plan.Shells, b.Color).CompareTo(System.Array.IndexOf(plan.Shells, a.Color)));
            for (int k = 0; k < plan.TrapDepth; k++)
            {
                for (int c = 1; c < columns.Count && inner.Count > 0; c += 2)
                {
                    columns[c].EditorSpools.Add(inner[0]);
                    inner.RemoveAt(0);
                }
            }

            for (int c = 0; c < columns.Count && outer.Count > 0; c += 2)
            {
                columns[c].EditorSpools.Add(outer[0]);
                outer.RemoveAt(0);
            }

            // The rest of the outer colours stay reachable in the even columns; the buried colours go to the very back.
            int evenColumns = (columns.Count + 1) / 2;
            for (int i = 0; i < outer.Count; i++)
            {
                columns[(i % evenColumns) * 2].EditorSpools.Add(outer[i]);
            }

            for (int i = 0; i < inner.Count; i++)
            {
                columns[i % columns.Count].EditorSpools.Add(inner[i]);
            }
        }

        private static int[] FigureCells(LevelPlan plan, out Vector3Int size)
        {
            if (plan.Is3D)
            {
                return FigureLibrary.BuildLayered(plan.Shape, plan.ShapeSize, plan.Shells, plan.Stripe, out size);
            }

            if (!string.IsNullOrEmpty(plan.Existing))
            {
                FigureData source = AssetDatabase.LoadAssetAtPath<FigureData>(FigureFolder + plan.Existing + ".asset");
                size = source.Size;
                int[] copy = new int[source.CellCount];
                for (int i = 0; i < copy.Length; i++)
                {
                    copy[i] = source.GetCell(i);
                }

                if (plan.Recolour != null)
                {
                    FigureLibrary.Recolour(copy, plan.Recolour);
                }

                return copy;
            }

            return FigureLibrary.BuildFlat(FigureLibrary.Flat[plan.Flat], out size);
        }

        private static FigureData SaveFigure(LevelPlan plan, int[] cells, Vector3Int size)
        {
            string name = plan.Is3D ? plan.Shape.ToString() : (!string.IsNullOrEmpty(plan.Existing) ? plan.Existing.Replace("Figure_", "") : plan.Flat);
            string path = FigureFolder + "Figure_L" + plan.Level + "_" + name + ".asset";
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

        /// <summary>Flat figures fit the 3.2 x 4 m frame like the hand-made levels; 3D shapes fit ~2.3 m so they clear the power-up row while turning.</summary>
        private static float CubeSize(LevelPlan plan, Vector3Int size)
        {
            if (plan.CubeSize > 0f)
            {
                return plan.CubeSize;
            }

            return plan.Is3D ? ShapeSpan / size.x : Mathf.Min(FlatWidth / size.x, FlatHeight / size.y);
        }

        public static int CountFilled(int[] cells)
        {
            int n = 0;
            for (int i = 0; i < cells.Length; i++)
            {
                if (cells[i] != Empty)
                {
                    n++;
                }
            }

            return n;
        }
    }
}
