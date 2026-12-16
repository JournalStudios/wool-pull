using System.Collections.Generic;
using ThreadPuzzle.Core;
using ThreadPuzzle.Levels;
using UnityEditor;
using UnityEngine;

namespace ThreadPuzzle.EditorTools.Levels
{
    /// <summary>
    /// Levels 1-10: which solid figure, cube size and tray each one has. A tray is written as columns separated by '|',
    /// spools front to back as palette letters, '?' = mystery. Counts are worked out: a colour's cubes are shared evenly by
    /// its spools. 1-6 and 8 can't be lost. 7, 9 and 10 can: the colours hidden INSIDE the figure (jam, belly, fuel) wait at the front
    /// of some columns - taking all of them first fills the rack; outer colours first wins.
    /// At most 3 rows: a 4th one hides behind the power-up buttons. The menu item REPLACES the figure and tray of these ten levels (it asks first); layout anchors, spacing
    /// and everything else on the prefabs stay as the developer set them.
    /// </summary>
    public static class EarlyLevels
    {
        private const string FigureFolder = "Assets/Game/Levels/Figures/";
        private const string PalettePath = "Assets/Game/Data/YarnPalette.asset";
        private const string Letters = "RBYGPOKNCWX";

        private readonly struct Plan
        {
            public readonly int Level;
            public readonly string Figure;
            public readonly float CubeSize;
            public readonly int Rack;
            public readonly string Tray;

            public Plan(int level, string figure, float cubeSize, int rack, string tray)
            {
                Level = level;
                Figure = figure;
                CubeSize = cubeSize;
                Rack = rack;
                Tray = tray;
            }
        }

        private static readonly Plan[] Plans =
        {
            new(1, "Popsicle", 0.34f, 0, "N K|K N|C K"),
            new(2, "Heart", 0.36f, 0, "R K|W R|K R"),
            new(3, "Mushroom", 0.37f, 0, "R C|W R|C W|R"),
            new(4, "Strawberry", 0.36f, 0, "R W|Y R|G R|R W Y"),
            new(5, "Cupcake", 0.36f, 0, "K N? K|C K Y|R C K?|N Y"),
            new(6, "Melon", 0.34f, 0, "R G R|X W? G|G R X|W G"),
            new(7, "Donut", 0.28f, 0, "R R N|R R K|K N N?|R Y K|W B N"),
            new(8, "Fish", 0.25f, 0, "O W O|B O? Y|W O B?|X O O"),
            new(9, "Cat", 0.30f, 0, "C C O|C C K|O O K|C W O|X N? K"),
            new(10, "Rocket", 0.245f, 4, "P P W|P W R|W R X|P W? O|R B Y"),
        };

        [MenuItem("Thread Puzzle/Levels/Rebuild Levels 1-10 (replaces figures + trays)")]
        private static void Menu()
        {
            if (EditorUtility.DisplayDialog("Rebuild levels 1-10", "Figures and trays of levels 1-10 are replaced. Hand edits on those two things are lost.", "Rebuild", "Cancel"))
            {
                Debug.Log("[EarlyLevels] " + Build());
            }
        }

        public static string Build()
        {
            YarnPalette palette = AssetDatabase.LoadAssetAtPath<YarnPalette>(PalettePath);
            string report = "";
            foreach (Plan plan in Plans)
            {
                (int[] cells, Vector3Int size) = SolidFigures.All[plan.Figure]();
                FigureData figure = SaveFigure(plan, cells, size);
                int[] counts = new int[palette.Count];
                int total = figure.CountColors(counts);
                string path = LevelFactory.LevelPath(plan.Level);
                GameObject root = PrefabUtility.LoadPrefabContents(path);
                LevelHandler level = root.GetComponent<LevelHandler>();
                level.EditorSetFigure(figure);
                string problem = FillTray(level.EditorColumns, plan.Tray, counts);
                SerializedObject data = new(level);
                data.FindProperty("_cubeSize").floatValue = plan.CubeSize;
                data.FindProperty("_rackSlotOverride").intValue = plan.Rack;
                data.FindProperty("_keyCells").arraySize = 0;
                data.FindProperty("_hiddenCells").arraySize = 0;
                data.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, path);
                PrefabUtility.UnloadPrefabContents(root);
                report += $"L{plan.Level} {plan.Figure} {total} cubes:";
                for (int c = 0; c < counts.Length; c++)
                {
                    report += counts[c] > 0 ? $" {Letters[c]}{counts[c]}" : "";
                }

                report += problem + "\n";
            }

            AssetDatabase.SaveAssets();
            return report;
        }

        /// <summary>Writes the tray; returns a warning when the letters don't cover exactly the figure's colours.</summary>
        private static string FillTray(List<SpoolColumn> columns, string tray, int[] counts)
        {
            int[] spools = new int[counts.Length];
            foreach (char letter in tray)
            {
                int colour = Letters.IndexOf(letter);
                if (colour >= 0)
                {
                    spools[colour]++;
                }
            }

            string problem = "";
            int[] left = (int[])counts.Clone();
            int[] open = (int[])spools.Clone();
            for (int c = 0; c < counts.Length; c++)
            {
                if ((counts[c] > 0) != (spools[c] > 0))
                {
                    problem += $"  PROBLEM: colour {Letters[c]} has {counts[c]} cubes and {spools[c]} spools";
                }
            }

            columns.Clear();
            foreach (string text in tray.Split('|'))
            {
                SpoolColumn column = new();
                foreach (string spool in text.Split(' '))
                {
                    int colour = Letters.IndexOf(spool[0]);
                    if (open[colour] <= 0 || left[colour] <= 0)
                    {
                        continue;
                    }

                    int count = Mathf.CeilToInt((float)left[colour] / open[colour]);
                    left[colour] -= count;
                    open[colour]--;
                    column.EditorSpools.Add(new SpoolEntry(colour, count, spool.EndsWith("?")));
                }

                columns.Add(column);
            }

            return problem;
        }

        private static FigureData SaveFigure(Plan plan, int[] cells, Vector3Int size)
        {
            string path = $"{FigureFolder}Figure_L{plan.Level}_{plan.Figure}.asset";
            FigureData figure = AssetDatabase.LoadAssetAtPath<FigureData>(path);
            if (figure == null)
            {
                figure = ScriptableObject.CreateInstance<FigureData>();
                AssetDatabase.CreateAsset(figure, path);
            }

            SerializedObject data = new(figure);
            data.FindProperty("_size").vector3IntValue = size;
            SerializedProperty list = data.FindProperty("_cells");
            list.arraySize = cells.Length;
            for (int i = 0; i < cells.Length; i++)
            {
                list.GetArrayElementAtIndex(i).intValue = cells[i];
            }

            data.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(figure);
            return figure;
        }
    }
}
