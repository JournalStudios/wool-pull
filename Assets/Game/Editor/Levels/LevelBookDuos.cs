using System.Collections.Generic;
using UnityEngine;

namespace ThreadPuzzle.EditorTools.Levels
{
    /// <summary>
    /// Level Book: double colour spools (Sand Truck's duo truck idea). Each takes h cubes of one colour and h of another
    /// (h = 5-10, so its badge shows 10-20 like every spool); the cubes come off the biggest plain spools of those colours,
    /// which stay at 10 or more.
    /// </summary>
    public static class LevelBookDuos
    {
        private const int MinHalf = LevelBookSize.MinSpool / 2;
        private const int MaxHalf = LevelBookSize.MaxSpool / 2;

        public static bool Make(List<LabSpool> spools, int duos, System.Random random)
        {
            for (int k = 0; k < duos; k++)
            {
                int half = MinHalf + random.Next(MaxHalf - MinHalf + 1);
                List<int> colours = new();
                foreach (LabSpool spool in spools)
                {
                    if (!spool.IsDuo && !colours.Contains(spool.Color) && Spare(spools, spool.Color) >= MinHalf)
                    {
                        colours.Add(spool.Color);
                    }
                }

                if (colours.Count < 2)
                {
                    return false;
                }

                int a = colours[random.Next(colours.Count)];
                colours.Remove(a);
                int b = colours[random.Next(colours.Count)];
                half = Mathf.Min(half, Spare(spools, a), Spare(spools, b));
                Take(spools, a, half);
                Take(spools, b, half);
                spools.Add(new LabSpool(a, half) { Second = b, SecondCount = half });
            }

            return true;
        }

        /// <summary>Cubes the plain spools of a colour can give away and still keep 10 each.</summary>
        private static int Spare(List<LabSpool> spools, int colour)
        {
            int spare = 0;
            foreach (LabSpool spool in spools)
            {
                spare += !spool.IsDuo && spool.Color == colour ? spool.Count - LevelBookSize.MinSpool : 0;
            }

            return spare;
        }

        /// <summary>Takes cubes one by one off the biggest plain spool of the colour.</summary>
        private static void Take(List<LabSpool> spools, int colour, int count)
        {
            for (int n = 0; n < count; n++)
            {
                LabSpool biggest = null;
                foreach (LabSpool spool in spools)
                {
                    if (!spool.IsDuo && spool.Color == colour && (biggest == null || spool.Count > biggest.Count))
                    {
                        biggest = spool;
                    }
                }

                biggest.Count--;
            }
        }

        /// <summary>Learn level: every double colour spool stands in the FRONT row, where it is seen at once.</summary>
        public static void ToFront(List<LabSpool>[] columns)
        {
            foreach (List<LabSpool> column in columns)
            {
                for (int r = 1; r < column.Count; r++)
                {
                    if (column[r].IsDuo && !column[0].IsDuo)
                    {
                        (column[0], column[r]) = (column[r], column[0]);
                    }
                }
            }
        }
    }
}
