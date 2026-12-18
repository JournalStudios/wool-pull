using ThreadPuzzle.Core;
using ThreadPuzzle.Levels;
using UnityEditor;
using UnityEngine;

namespace ThreadPuzzle.EditorTools
{
    /// <summary>LevelHandler inspector: cube vs spool count check + "Generate Spool Columns" (asks before replacing).</summary>
    [CustomEditor(typeof(LevelHandler))]
    public sealed class LevelHandlerEditor : Editor
    {
        private const int DefaultColumns = 4;
        private const int DefaultMinSize = 10;
        private const int DefaultMaxSize = 80;
        private const string ColumnsPrefKey = "ThreadPuzzle.GenerateColumns";
        private const string SeedPrefKey = "ThreadPuzzle.GenerateSeed";
        private const string MinPrefKey = "ThreadPuzzle.GenerateMinSize";
        private const string MaxPrefKey = "ThreadPuzzle.GenerateMaxSize";

        private YarnPalette _palette;

        private void OnEnable() => _palette = EditorAssetFinder.Find<YarnPalette>();

        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            LevelHandler level = (LevelHandler)target;
            if (_palette == null)
            {
                EditorGUILayout.HelpBox("Create a YarnPalette asset first.", MessageType.Warning);
                return;
            }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Spool Columns", EditorStyles.boldLabel);
            DrawCountCheck(level, _palette);

            int columns = EditorPrefs.GetInt(ColumnsPrefKey, DefaultColumns);
            int seed = EditorPrefs.GetInt(SeedPrefKey, 0);
            int minSize = EditorPrefs.GetInt(MinPrefKey, DefaultMinSize);
            int maxSize = EditorPrefs.GetInt(MaxPrefKey, DefaultMaxSize);
            columns = EditorGUILayout.IntSlider(new GUIContent("Columns", "How many tray columns to deal spools into."), columns, 1, 8);
            minSize = EditorGUILayout.IntField(new GUIContent("Min Spool Count", "Smallest number a spool can get when a colour is split."), minSize);
            maxSize = EditorGUILayout.IntField(new GUIContent("Max Spool Count", "A colour with more cubes than this is split into more spools."), maxSize);
            seed = EditorGUILayout.IntField(new GUIContent("Shuffle Seed", "Change for a different split and order."), seed);
            EditorPrefs.SetInt(ColumnsPrefKey, columns);
            EditorPrefs.SetInt(SeedPrefKey, seed);
            EditorPrefs.SetInt(MinPrefKey, minSize);
            EditorPrefs.SetInt(MaxPrefKey, maxSize);

            if (GUILayout.Button("Generate Spool Columns"))
            {
                Generate(level, _palette, minSize, maxSize, columns, seed);
            }
        }

        private static void Generate(LevelHandler level, YarnPalette palette, int minSize, int maxSize, int columns, int seed)
        {
            if (level.ColumnCount > 0 && !EditorUtility.DisplayDialog("Replace spool columns?",
                    "This level already has spool columns (maybe hand-tuned). Replace them?", "Replace", "Cancel"))
            {
                return;
            }

            Undo.RecordObject(level, "Generate Spool Columns");
            string error = SpoolColumnGenerator.Generate(level.FigureData, palette.Count, minSize, maxSize, columns, seed, level.EditorColumns);
            if (error != null)
            {
                EditorUtility.DisplayDialog("Can't generate", error, "OK");
                return;
            }

            EditorUtility.SetDirty(level);
            PrefabUtility.RecordPrefabInstancePropertyModifications(level);
        }

        private static void DrawCountCheck(LevelHandler level, YarnPalette palette)
        {
            if (level.FigureData == null)
            {
                EditorGUILayout.HelpBox("Assign a FigureData.", MessageType.Info);
                return;
            }

            int[] cubes = new int[palette.Count];
            level.FigureData.CountColors(cubes);
            int[] spoolTotals = new int[palette.Count];
            int[] spoolCounts = new int[palette.Count];
            for (int c = 0; c < level.ColumnCount; c++)
            {
                SpoolColumn column = level.GetColumn(c);
                for (int r = 0; r < column.Count; r++)
                {
                    SpoolEntry entry = column.Get(r);
                    if (palette.IsValid(entry.Color))
                    {
                        spoolTotals[entry.Color] += entry.Count;
                        spoolCounts[entry.Color]++;
                    }

                    if (entry.IsDuo && palette.IsValid(entry.SecondColor))
                    {
                        spoolTotals[entry.SecondColor] += entry.SecondCount;
                        spoolCounts[entry.SecondColor]++;
                    }
                }
            }

            bool allGood = true;
            for (int color = 0; color < palette.Count; color++)
            {
                if (cubes[color] == 0 && spoolTotals[color] == 0)
                {
                    continue;
                }

                bool ok = cubes[color] == spoolTotals[color];
                allGood &= ok;
                EditorGUILayout.LabelField(palette.GetName(color),
                    $"{cubes[color]} cubes / {spoolCounts[color]} spools = {spoolTotals[color]} {(ok ? "OK" : "MISMATCH")}");
            }

            if (!allGood)
            {
                EditorGUILayout.HelpBox("Each colour's spool counts must add up to its cube count.", MessageType.Warning);
            }
        }
    }

    /// <summary>Finds the first asset of a type in the project (editor only).</summary>
    public static class EditorAssetFinder
    {
        public static T Find<T>() where T : Object
        {
            string[] guids = AssetDatabase.FindAssets($"t:{typeof(T).Name}");
            return guids.Length == 0 ? null : AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guids[0]));
        }
    }
}
