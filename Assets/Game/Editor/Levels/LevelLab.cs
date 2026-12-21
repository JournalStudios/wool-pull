using System.Collections.Generic;
using UnityEngine;

namespace ThreadPuzzle.EditorTools.Levels
{
    /// <summary>One tray spool as the level designer sees it.</summary>
    public sealed class LabSpool
    {
        public int Color;
        public int Count;
        public int Frozen;
        public int Rush;
        public bool Locked;
        public bool Key;
        public bool Mystery;
        public int LinkColumn = -1; // partner's column (only set on the LEFT spool of a pair)
        public int LinkRow;
        public int Second = -1;     // double colour spool: its second colour (-1 = a normal spool)
        public int SecondCount;     // ... and how many cubes of it

        public bool IsDuo => Second >= 0;

        public LabSpool(int color, int count)
        {
            Color = color;
            Count = count;
        }
    }

    /// <summary>
    /// The game's rules without graphics, for designing levels: a figure (voxels), tray columns and a 5-slot rack. It can
    /// play a level thousands of times in a blink - by a careful solver (is there ANY winning order, and which), by a
    /// "sensible" player (takes a spool whose colour shows, else guesses) and by pure luck - so a tray can be picked that
    /// is really easy, normal, hard or super hard and still winnable. Editor only.
    /// </summary>
    public sealed partial class LevelLab
    {
        private const int Empty = -1;
        private const int ColorCount = 16;
        private const int FrontBits = 3;

        public enum Outcome
        {
            Running,
            Win,
            Fail
        }

        private readonly int[] _cells;
        private readonly int[][] _near;
        private readonly List<int>[] _cellsOfColor = new List<int>[ColorCount];
        private readonly List<LabSpool>[] _columns;
        private readonly List<Vector2Int> _locks = new();
        private readonly int _slots;
        private readonly int _total;
        private readonly Vector3Int _size;
        private int _rushBonus; // a revive gives every bomb this many extra moves

        // running state
        private bool[] _alive;
        private bool[] _open;
        private int[] _front;
        private readonly List<int> _rackColor = new();
        private readonly List<int> _rackLeft = new();
        private readonly List<int> _rackColor2 = new(); // a double colour spool's second colour (-1 = none)
        private readonly List<int> _rackLeft2 = new();
        private int _left;
        private int _sent;
        private int _keys;
        private bool[] _opened; // per lock: a key has gone to it
        private bool _rushLost;

        public LevelLab(int[] cells, Vector3Int size, List<LabSpool>[] columns, int slots)
        {
            _cells = cells;
            _size = size;
            _columns = columns;
            _slots = slots;
            _near = new int[cells.Length][];
            for (int c = 0; c < ColorCount; c++)
            {
                _cellsOfColor[c] = new List<int>();
            }

            int[] step = { 1, -1, size.x, -size.x, size.x * size.y, -size.x * size.y };
            for (int i = 0; i < cells.Length; i++)
            {
                if (cells[i] == Empty)
                {
                    continue;
                }

                _total++;
                _cellsOfColor[cells[i]].Add(i);
                int x = i % size.x;
                int y = i / size.x % size.y;
                int z = i / (size.x * size.y);
                bool[] inside = { x + 1 < size.x, x > 0, y + 1 < size.y, y > 0, z + 1 < size.z, z > 0 };
                _near[i] = new int[step.Length];
                for (int n = 0; n < step.Length; n++)
                {
                    _near[i][n] = inside[n] && cells[i + step[n]] != Empty ? i + step[n] : Empty;
                }
            }

            int rows = 0;
            foreach (List<LabSpool> column in columns)
            {
                rows = Mathf.Max(rows, column.Count);
            }

            for (int r = 0; r < rows; r++) // keys open the front-most padlock first: row by row, left to right
            {
                for (int c = 0; c < columns.Length; c++)
                {
                    if (r < columns[c].Count && columns[c][r].Locked)
                    {
                        _locks.Add(new Vector2Int(c, r));
                    }
                }
            }

            Reset();
        }

        public int ColumnCount => _columns.Length;

        public void Reset()
        {
            _alive = new bool[_cells.Length];
            _open = new bool[_cells.Length];
            _front = new int[_columns.Length];
            _rackColor.Clear();
            _rackLeft.Clear();
            _rackColor2.Clear();
            _rackLeft2.Clear();
            _left = _total;
            _sent = 0;
            _keys = 0;
            _opened = new bool[_locks.Count];
            _rushLost = false;
            for (int i = 0; i < _cells.Length; i++)
            {
                _alive[i] = _cells[i] != Empty;
            }

            for (int i = 0; i < _cells.Length; i++)
            {
                if (!_alive[i])
                {
                    continue;
                }

                foreach (int n in _near[i])
                {
                    _open[i] |= n == Empty;
                }
            }

            CountKeys();
        }

        public Outcome State
        {
            get
            {
                if (_left == 0)
                {
                    return Outcome.Win;
                }

                if (_rushLost || _rackColor.Count >= _slots)
                {
                    return Outcome.Fail; // pulls always run to the end, so a full rack means nothing in it can pull
                }

                for (int c = 0; c < _columns.Length; c++)
                {
                    if (CanTap(c))
                    {
                        return Outcome.Running;
                    }
                }

                return Outcome.Fail;
            }
        }

        public bool HasOpen(int color)
        {
            foreach (int cell in _cellsOfColor[color])
            {
                if (_alive[cell] && _open[cell])
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>The spool (either colour of a double one) has an open cube to pull right now.</summary>
        public bool Useful(LabSpool spool) => HasOpen(spool.Color) || (spool.IsDuo && HasOpen(spool.Second));

        public LabSpool Front(int column) => _front[column] < _columns[column].Count ? _columns[column][_front[column]] : null;

        public bool CanTap(int column)
        {
            LabSpool spool = Front(column);
            int free = _slots - _rackColor.Count;
            if (spool == null || free < 1 || IsHeld(column, _front[column]))
            {
                return false;
            }

            if (!TryPartner(column, _front[column], out Vector2Int partner))
            {
                return true;
            }

            return free >= 2 && _front[partner.x] == partner.y && !IsHeld(partner.x, partner.y);
        }

        /// <summary>Sends the front spool of a column (and its linked partner) to the rack; all pulls then run to the end.</summary>
        public void Tap(int column)
        {
            Vector2Int at = new(column, _front[column]);
            bool pair = TryPartner(at.x, at.y, out Vector2Int partner);
            Take(at.x);
            if (pair)
            {
                Take(partner.x);
            }

            CountKeys();
            Settle();
        }

        private void Take(int column)
        {
            LabSpool spool = _columns[column][_front[column]];
            _front[column]++;
            _sent++;
            _rackColor.Add(spool.Color);
            _rackLeft.Add(spool.Count);
            _rackColor2.Add(spool.IsDuo ? spool.Second : Empty);
            _rackLeft2.Add(spool.IsDuo ? spool.SecondCount : 0);
            for (int c = 0; c < _columns.Length; c++) // every Rush spool still waiting has lost a move
            {
                for (int r = _front[c]; r < _columns[c].Count; r++)
                {
                    _rushLost |= _columns[c][r].Rush > 0 && _sent >= _columns[c][r].Rush + _rushBonus;
                }
            }
        }

        /// <summary>
        /// Every key spool that stands in front (or already went) has sent its key. Like the game (SpoolTray.FindLockedForKey),
        /// a key goes to the lock that is front-most AT THAT MOMENT - row by row as the columns stand now, left to right.
        /// </summary>
        private void CountKeys()
        {
            _keys = 0;
            for (int c = 0; c < _columns.Length; c++)
            {
                for (int r = 0; r <= _front[c] && r < _columns[c].Count; r++)
                {
                    if (_columns[c][r].Key)
                    {
                        _keys++; // it stands in front, or it already went: its key has flown
                    }
                }
            }

            int opened = 0;
            foreach (bool o in _opened)
            {
                opened += o ? 1 : 0;
            }

            while (opened < _keys)
            {
                int best = -1;
                for (int i = 0; i < _locks.Count; i++)
                {
                    Vector2Int at = _locks[i];
                    if (_opened[i] || at.y < _front[at.x])
                    {
                        continue;
                    }

                    if (best < 0 || Before(at, _locks[best]))
                    {
                        best = i;
                    }
                }

                if (best < 0)
                {
                    break;
                }

                _opened[best] = true;
                opened++;
            }
        }

        /// <summary>Lock a stands before lock b in the tray as it is now (nearer the front row, then further left).</summary>
        private bool Before(Vector2Int a, Vector2Int b)
        {
            int rowA = a.y - _front[a.x];
            int rowB = b.y - _front[b.x];
            return rowA < rowB || (rowA == rowB && a.x < b.x);
        }

        private bool IsHeld(int column, int row)
        {
            LabSpool spool = _columns[column][row];
            return spool.Frozen > _sent || (spool.Locked && !_opened[_locks.IndexOf(new Vector2Int(column, row))]);
        }

        private bool TryPartner(int column, int row, out Vector2Int partner)
        {
            for (int c = 0; c < _columns.Length; c++)
            {
                for (int r = 0; r < _columns[c].Count; r++)
                {
                    LabSpool spool = _columns[c][r];
                    if (spool.LinkColumn < 0)
                    {
                        continue;
                    }

                    if (c == column && r == row)
                    {
                        partner = new Vector2Int(spool.LinkColumn, spool.LinkRow);
                        return true;
                    }

                    if (spool.LinkColumn == column && spool.LinkRow == row)
                    {
                        partner = new Vector2Int(c, r);
                        return true;
                    }
                }
            }

            partner = default;
            return false;
        }

        /// <summary>Every racked spool pulls open cubes of its colour until none is left for it; full spools leave.</summary>
        private void Settle()
        {
            bool pulled = true;
            while (pulled)
            {
                pulled = false;
                for (int i = _rackColor.Count - 1; i >= 0; i--)
                {
                    bool first = _rackLeft[i] > 0;
                    int cell = first ? FindOpen(_rackColor[i]) : Empty;
                    if (cell == Empty && _rackLeft2[i] > 0)
                    {
                        first = false;
                        cell = FindOpen(_rackColor2[i]);
                    }

                    if (cell == Empty)
                    {
                        continue;
                    }

                    _alive[cell] = false;
                    _left--;
                    foreach (int n in _near[cell])
                    {
                        if (n != Empty)
                        {
                            _open[n] = true;
                        }
                    }

                    pulled = true;
                    if (first)
                    {
                        _rackLeft[i]--;
                    }
                    else
                    {
                        _rackLeft2[i]--;
                    }

                    if (_rackLeft[i] == 0 && _rackLeft2[i] == 0) // a double spool leaves when BOTH halves are full
                    {
                        _rackColor.RemoveAt(i);
                        _rackLeft.RemoveAt(i);
                        _rackColor2.RemoveAt(i);
                        _rackLeft2.RemoveAt(i);
                    }
                }
            }
        }

        private int FindOpen(int color)
        {
            foreach (int cell in _cellsOfColor[color])
            {
                if (_alive[cell] && _open[cell])
                {
                    return cell;
                }
            }

            return Empty;
        }

        // ---------- players ----------

        /// <summary>Share of games won by a sensible player: a Rush spool in front goes first, then any spool whose colour shows, else a guess.</summary>
        public float SensibleWinRate(int games, System.Random random) => WinRate(games, random, true);

        /// <summary>Share of games won by tapping at random.</summary>
        public float LuckyWinRate(int games, System.Random random) => WinRate(games, random, false);

        private float WinRate(int games, System.Random random, bool sensible)
        {
            int wins = 0;
            List<int> picks = new();
            for (int g = 0; g < games; g++)
            {
                Reset();
                while (State == Outcome.Running)
                {
                    Choose(picks, sensible);
                    Tap(picks[random.Next(picks.Count)]);
                }

                wins += State == Outcome.Win ? 1 : 0;
            }

            return wins / (float)games;
        }

        private void Choose(List<int> picks, bool sensible)
        {
            picks.Clear();
            for (int pass = sensible ? 0 : 2; pass < 3 && picks.Count == 0; pass++)
            {
                for (int c = 0; c < _columns.Length; c++)
                {
                    if (!CanTap(c))
                    {
                        continue;
                    }

                    LabSpool spool = Front(c);
                    if (pass == 2 || (pass == 0 && spool.Rush > 0) || (pass == 1 && Useful(spool)))
                    {
                        picks.Add(c);
                    }
                }
            }
        }

        /// <summary>
        /// Revive check (level design framework): of the games a sensible player loses, the share that ONE revive - the
        /// game's revive: one more rack slot and 'rushMoves' more moves for every bomb - turns back into a board that can
        /// still be won. 1 = every common fail can be saved with one revive.
        /// </summary>
        public float ReviveRate(int games, System.Random random, int rushMoves)
        {
            LevelLab revived = new(_cells, _size, _columns, _slots + 1) { _rushBonus = rushMoves };
            List<int> picks = new();
            List<int> taps = new();
            List<int> path = new();
            int lost = 0;
            int saved = 0;
            for (int g = 0; g < games; g++)
            {
                Reset();
                taps.Clear();
                while (State == Outcome.Running)
                {
                    Choose(picks, true);
                    int column = picks[random.Next(picks.Count)];
                    taps.Add(column);
                    Tap(column);
                }

                if (State != Outcome.Fail)
                {
                    continue;
                }

                lost++;
                revived.Reset();
                bool same = true;
                foreach (int column in taps)
                {
                    same &= revived.CanTap(column);
                    if (!same)
                    {
                        break;
                    }

                    revived.Tap(column);
                }

                path.Clear();
                saved += same && revived.Search(path, new HashSet<long>()) ? 1 : 0;
            }

            return lost == 0 ? 1f : saved / (float)lost;
        }

        /// <summary>Searches every order of taps. True = the level can be won; solution = the columns to tap, in order.</summary>
        public bool Solve(List<int> solution)
        {
            Reset();
            solution.Clear();
            return Search(solution, new HashSet<long>());
        }

        private bool Search(List<int> path, HashSet<long> dead)
        {
            Outcome state = State;
            if (state != Outcome.Running)
            {
                return state == Outcome.Win;
            }

            long key = 0;
            for (int c = 0; c < _front.Length; c++)
            {
                key = (key << FrontBits) | (long)_front[c];
            }

            foreach (bool o in _opened) // which locks the keys went to is part of the state too
            {
                key = (key << 1) | (o ? 1L : 0L);
            }

            if (dead.Contains(key))
            {
                return false;
            }

            bool[] alive = (bool[])_alive.Clone();
            bool[] open = (bool[])_open.Clone();
            int[] front = (int[])_front.Clone();
            int[] rackColor = _rackColor.ToArray();
            int[] rackLeft = _rackLeft.ToArray();
            int[] rackColor2 = _rackColor2.ToArray();
            int[] rackLeft2 = _rackLeft2.ToArray();
            int left = _left;
            int sent = _sent;
            bool[] opened = (bool[])_opened.Clone();
            for (int pass = 0; pass < 2; pass++) // useful colours first: the found order is the natural one
            {
                for (int c = 0; c < _columns.Length; c++)
                {
                    if (!CanTap(c) || Useful(Front(c)) != (pass == 0))
                    {
                        continue;
                    }

                    path.Add(c);
                    Tap(c);
                    if (Search(path, dead))
                    {
                        return true;
                    }

                    path.RemoveAt(path.Count - 1);
                    _alive = (bool[])alive.Clone();
                    _open = (bool[])open.Clone();
                    _front = (int[])front.Clone();
                    _rackColor.Clear();
                    _rackColor.AddRange(rackColor);
                    _rackLeft.Clear();
                    _rackLeft.AddRange(rackLeft);
                    _rackColor2.Clear();
                    _rackColor2.AddRange(rackColor2);
                    _rackLeft2.Clear();
                    _rackLeft2.AddRange(rackLeft2);
                    _left = left;
                    _sent = sent;
                    _rushLost = false;
                    _opened = (bool[])opened.Clone();
                    CountKeys();
                }
            }

            dead.Add(key);
            return false;
        }
    }
}
