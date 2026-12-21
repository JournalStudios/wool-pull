using System.Collections.Generic;
using System.IO;
using System.Text;
using ThreadPuzzle.Levels;
using UnityEditor;
using UnityEngine;

namespace ThreadPuzzle.EditorTools.Levels
{
    /// <summary>
    /// Thread Puzzle/Levels/Check MAKE ROOM Revive (Hard + Super): the design manager's gate for the MAKE ROOM revive
    /// (2026-12-18). Each HARD / SUPER HARD level prefab is played by LevelLab's sensible player with a full-width rack
    /// (7 slots = the widest rack, after two slot revives); of the lost games, how many ONE MAKE ROOM saves, sending 3 and 2 spools back.
    /// Above 90 % with 3 = too generous, use 2 (GameConfig Revive Send Back Count). Writes Tools/economy/make_room_check.txt.
    /// </summary>
    public static class MakeRoomCheck
    {
        private const string Folder = "Assets/Game/Resources/Levels/Level_";
        private const int WideSlots = 7;
        private const int Games = 800;
        private const float Generous = 0.9f;
        private static readonly int[] Levels = { 9, 15, 19, 25, 29, 35, 39, 45, 49 };

        [MenuItem("Thread Puzzle/Levels/Check MAKE ROOM Revive (Hard + Super)")]
        public static void Run()
        {
            StringBuilder report = new();
            report.AppendLine("MAKE ROOM revive check - sensible player, rack " + WideSlots + " slots, " + Games + " games per level");
            report.AppendLine("winnable = a perfect solver can still win; won = the same sensible player really wins after it");
            report.AppendLine("level  fail@" + WideSlots + "   winnable 3 / 2     won 3 / 2 / 1");
            float sum3 = 0f;
            float sum2 = 0f;
            int n = 0;
            foreach (int level in Levels)
            {
                LevelHandler handler = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + level + ".prefab")?.GetComponent<LevelHandler>();
                if (handler == null || handler.FigureData == null)
                {
                    report.AppendLine(level + "  (missing)");
                    continue;
                }

                LevelLab lab = Build(handler, WideSlots);
                System.Random random = new(level * 131);
                float win = lab.SensibleWinRate(Games, random);
                float three = lab.MakeRoomRate(Games, new System.Random(level * 7), WideSlots, 3);
                float two = lab.MakeRoomRate(Games, new System.Random(level * 7), WideSlots, 2);
                float won3 = lab.MakeRoomRate(Games, new System.Random(level * 7), WideSlots, 3, false);
                float won2 = lab.MakeRoomRate(Games, new System.Random(level * 7), WideSlots, 2, false);
                float won1 = lab.MakeRoomRate(Games, new System.Random(level * 7), WideSlots, 1, false);
                sum3 += won3;
                sum2 += won2;
                n++;
                report.AppendLine($"L{level,-4} {1f - win,6:P0}   {three,6:P0} / {two,4:P0}   {won3,6:P0} / {won2,4:P0} / {won1,4:P0}");
            }

            if (n > 0)
            {
                float avg3 = sum3 / n;
                report.AppendLine($"average really won after MAKE ROOM: 3 back {avg3:P0}, 2 back {sum2 / n:P0}");
                report.AppendLine(avg3 > Generous ? "VERDICT: 3 is too generous (> 90 %) - use 2." : "VERDICT: 3 keeps Hard / Super meaningful (<= 90 %) - keep 3.");
            }

            string path = Path.Combine(Application.dataPath, "..", "Tools", "economy", "make_room_check.txt");
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, report.ToString());
            Debug.Log("[MakeRoomCheck]\n" + report);
        }

        /// <summary>The level prefab's figure + tray as a LevelLab.</summary>
        private static LevelLab Build(LevelHandler handler, int slots)
        {
            FigureData figure = handler.FigureData;
            int[] cells = new int[figure.CellCount];
            for (int i = 0; i < cells.Length; i++)
            {
                cells[i] = figure.GetCell(i);
            }

            List<LabSpool>[] columns = new List<LabSpool>[handler.ColumnCount];
            for (int c = 0; c < columns.Length; c++)
            {
                columns[c] = new List<LabSpool>();
                SpoolColumn data = handler.GetColumn(c);
                for (int r = 0; r < data.Count; r++)
                {
                    SpoolEntry entry = data.Get(r);
                    LabSpool spool = new(entry.Color, entry.Count)
                    {
                        Frozen = entry.Frozen,
                        Rush = entry.Rush,
                        Locked = entry.Locked,
                        Key = entry.Key,
                        Mystery = entry.Mystery
                    };
                    if (entry.IsDuo)
                    {
                        spool.Second = entry.SecondColor;
                        spool.SecondCount = entry.SecondCount;
                    }

                    if (entry.LinkRight)
                    {
                        spool.LinkColumn = c + entry.LinkOffset.x;
                        spool.LinkRow = r + entry.LinkOffset.y;
                    }

                    columns[c].Add(spool);
                }
            }

            return new LevelLab(cells, figure.Size, columns, slots);
        }
    }
}
