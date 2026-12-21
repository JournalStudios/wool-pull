using System.Collections.Generic;

namespace ThreadPuzzle.EditorTools.Levels
{
    /// <summary>
    /// MAKE ROOM revive check (economy design, manager's gate 2026-12-18): the game's revive once the rack is full
    /// width sends the newest racked spools back to the BACK of the tray column holding the fewest spools.
    /// </summary>
    public sealed partial class LevelLab
    {
        /// <summary>
        /// Of the games a sensible player loses with 'wideSlots' rack slots, the share that ONE MAKE ROOM (the newest
        /// 'sendBack' racked spools back to the tray, keeping their remaining counts) turns back into a winnable board.
        /// </summary>
        /// <param name="perfect">true = "winnable" (a perfect solver finds a way); false = the same sensible player really wins.</param>
        public float MakeRoomRate(int games, System.Random random, int wideSlots, int sendBack, bool perfect = true)
        {
            LevelLab wide = new(_cells, _size, _columns, wideSlots);
            List<int> picks = new();
            List<int> taps = new();
            List<int> path = new();
            int lost = 0;
            int saved = 0;
            for (int g = 0; g < games; g++)
            {
                wide.Reset();
                taps.Clear();
                while (wide.State == Outcome.Running)
                {
                    wide.Choose(picks, true);
                    int column = picks[random.Next(picks.Count)];
                    taps.Add(column);
                    wide.Tap(column);
                }

                if (wide.State != Outcome.Fail || wide._rushLost)
                {
                    continue;
                }

                lost++;
                int count = System.Math.Min(sendBack, wide._rackColor.Count);
                List<LabSpool>[] columns = wide.ColumnsWithReturned(count);
                LevelLab again = new(_cells, _size, columns, wideSlots);
                bool same = true;
                foreach (int column in taps)
                {
                    same &= again.CanTap(column);
                    if (!same)
                    {
                        break;
                    }

                    again.Tap(column);
                }

                if (!same)
                {
                    continue;
                }

                again.DropNewest(count);
                if (perfect)
                {
                    path.Clear();
                    saved += again.Search(path, new HashSet<long>()) ? 1 : 0;
                    continue;
                }

                while (again.State == Outcome.Running)
                {
                    again.Choose(picks, true);
                    again.Tap(picks[random.Next(picks.Count)]);
                }

                saved += again.State == Outcome.Win ? 1 : 0;
            }

            return lost == 0 ? 1f : saved / (float)lost;
        }

        /// <summary>A copy of the columns with the newest 'count' racked spools added to the back of the shortest ones.</summary>
        private List<LabSpool>[] ColumnsWithReturned(int count)
        {
            List<LabSpool>[] columns = new List<LabSpool>[_columns.Length];
            for (int c = 0; c < columns.Length; c++)
            {
                columns[c] = new List<LabSpool>(_columns[c]);
            }

            for (int k = 0; k < count; k++)
            {
                int i = _rackColor.Count - 1 - k;
                LabSpool spool = _rackLeft[i] > 0 ? new LabSpool(_rackColor[i], _rackLeft[i]) : new LabSpool(_rackColor2[i], _rackLeft2[i]);
                if (_rackLeft[i] > 0 && _rackLeft2[i] > 0)
                {
                    spool.Second = _rackColor2[i];
                    spool.SecondCount = _rackLeft2[i];
                }

                int best = 0;
                for (int c = 1; c < columns.Length; c++)
                {
                    if (columns[c].Count - _front[c] < columns[best].Count - _front[best])
                    {
                        best = c;
                    }
                }

                columns[best].Add(spool);
            }

            return columns;
        }

        /// <summary>The newest 'count' racked spools leave the rack (they now wait at the back of the tray).</summary>
        private void DropNewest(int count)
        {
            for (int k = 0; k < count && _rackColor.Count > 0; k++)
            {
                int last = _rackColor.Count - 1;
                _rackColor.RemoveAt(last);
                _rackLeft.RemoveAt(last);
                _rackColor2.RemoveAt(last);
                _rackLeft2.RemoveAt(last);
            }

            Settle();
        }
    }
}
