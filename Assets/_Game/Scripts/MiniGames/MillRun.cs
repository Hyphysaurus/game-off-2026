using System.Collections.Generic;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Nine men's morris (D-0540): the points, the rules, and a computer that looks some moves ahead. Side 1 is white and
    /// begins, side 2 is black. The points go round each of the three squares from its lower left corner, outside first.</summary>
    public sealed class MillRun
    {
        public struct Move { public int From, To, Take; }
        public const int Points = 24, Stones = 9;
        /// <summary>Where each point lies, -3 to 3.</summary>
        public static readonly Vector2Int[] Where = MakeWhere();
        private static readonly int[][] _next = MakeNext(), _rows = MakeRows(), _rowsOf = MakeRowsOf();
        private int[] _at = new int[Points];
        private readonly int[] _hand = { 0, Stones, Stones }, _out = new int[3];
        private readonly int _drawAfter;
        private int _quiet;
        public int Turn { get; private set; } = 1;
        /// <summary>0 while it goes on, 1 or 2 for the winner, 3 for a draw.</summary>
        public int Result { get; private set; }
        public int At(int point) => _at[point];
        public int Hand(int side) => _hand[side];
        public int Left(int side) => _hand[side] + _out[side];
        public bool Flies(int side) => _hand[side] == 0 && _out[side] == 3;

        public MillRun(int drawAfter) { _drawAfter = drawAfter; }

        private static Vector2Int[] MakeWhere() { var w = new Vector2Int[Points]; Vector2Int[] round = { new Vector2Int(-1, -1), new Vector2Int(0, -1), new Vector2Int(1, -1), new Vector2Int(1, 0), new Vector2Int(1, 1), new Vector2Int(0, 1), new Vector2Int(-1, 1), new Vector2Int(-1, 0) }; for (int i = 0; i < Points; i++) w[i] = round[i % 8] * (3 - i / 8); return w; }
        private static int[][] MakeNext() { var n = new int[Points][]; for (int i = 0; i < Points; i++) { int s = i / 8 * 8, k = i % 8; var l = new List<int> { s + (k + 1) % 8, s + (k + 7) % 8 }; if (k % 2 == 1) { if (i >= 8) l.Add(i - 8); if (i < 16) l.Add(i + 8); } n[i] = l.ToArray(); } return n; }
        private static int[][] MakeRows() { var r = new List<int[]>(); for (int s = 0; s < 24; s += 8) for (int k = 0; k < 8; k += 2) r.Add(new[] { s + k, s + k + 1, s + (k + 2) % 8 }); for (int k = 1; k < 8; k += 2) r.Add(new[] { k, k + 8, k + 16 }); return r.ToArray(); }
        private static int[][] MakeRowsOf() { var r = new int[Points][]; for (int i = 0; i < Points; i++) { var l = new List<int>(); for (int k = 0; k < _rows.Length; k++) if (System.Array.IndexOf(_rows[k], i) >= 0) l.Add(k); r[i] = l.ToArray(); } return r; }
        public static bool Joined(int a, int b) => System.Array.IndexOf(_next[a], b) >= 0;

        private bool InRow(int point, int side) { foreach (int k in _rowsOf[point]) { int[] r = _rows[k]; if (_at[r[0]] == side && _at[r[1]] == side && _at[r[2]] == side) return true; } return false; }
        /// <summary>Does this step make three in a row?</summary>
        public bool Makes(int from, int to) { int side = Turn; if (from >= 0) _at[from] = 0; _at[to] = side; bool row = InRow(to, side); _at[to] = 0; if (from >= 0) _at[from] = side; return row; }
        /// <summary>Stones in a row are safe while there are others.</summary>
        public bool CanTake(int point) { int other = 3 - Turn; if (_at[point] != other) return false; if (!InRow(point, other)) return true; for (int i = 0; i < Points; i++) if (_at[i] == other && !InRow(i, other)) return false; return true; }
        public bool CanStep(int from, int to) => Result == 0 && _at[to] == 0 && (_hand[Turn] > 0 ? from < 0 : from >= 0 && _at[from] == Turn && (Flies(Turn) || Joined(from, to)));

        private void List(List<Move> all)
        {
            all.Clear(); for (int from = _hand[Turn] > 0 ? -1 : 0; from < Points; from++) { if (from >= 0 && (_hand[Turn] > 0 || _at[from] != Turn)) { if (_hand[Turn] > 0) break; continue; } for (int to = 0; to < Points; to++) { if (!CanStep(from, to)) continue; if (!Makes(from, to)) { all.Add(new Move { From = from, To = to, Take = -1 }); continue; } for (int t = 0; t < Points; t++) if (CanTake(t)) all.Add(new Move { From = from, To = to, Take = t }); } }
        }
        public bool Play(Move m) { if (!CanStep(m.From, m.To) || Makes(m.From, m.To) != m.Take >= 0 || (m.Take >= 0 && !CanTake(m.Take))) return false; Do(m); if (Left(Turn) < 3) Result = 3 - Turn; else { var l = new List<Move>(); List(l); if (l.Count == 0) Result = 3 - Turn; else if (_quiet >= _drawAfter) Result = 3; } return true; }
        private void Do(Move m) { if (m.From < 0) { _hand[Turn]--; _out[Turn]++; } else _at[m.From] = 0; _at[m.To] = Turn; _quiet = m.Take >= 0 || m.From < 0 ? 0 : _quiet + 1; if (m.Take >= 0) { _at[m.Take] = 0; _out[3 - Turn]--; } Turn = 3 - Turn; }
        private void Undo(Move m, int quiet) { Turn = 3 - Turn; if (m.Take >= 0) { _at[m.Take] = 3 - Turn; _out[3 - Turn]++; } _at[m.To] = 0; if (m.From < 0) { _hand[Turn]++; _out[Turn]--; } else _at[m.From] = Turn; _quiet = quiet; }

        /// <summary>The best move by looking ahead; now and then any move. Equal ones are drawn by lot.</summary>
        public Move Computer(int ahead, float careless, System.Random dice)
        {
            var all = new List<Move>(); List(all); for (int i = all.Count - 1; i > 0; i--) { int k = dice.Next(i + 1); (all[i], all[k]) = (all[k], all[i]); } Move best = all[0]; if (dice.NextDouble() < careless) return best;
            int most = int.MinValue + 1; foreach (Move m in all) { int q = _quiet; Do(m); int worth = -Look(ahead - 1, int.MinValue + 1, -most); Undo(m, q); if (worth > most) { most = worth; best = m; } } return best;
        }
        private readonly List<List<Move>> _lists = new List<List<Move>>();
        private int Look(int ahead, int low, int high)
        {
            if (Left(Turn) < 3) return -100000 - ahead; if (ahead <= 0) return Worth(); while (_lists.Count <= ahead) _lists.Add(new List<Move>()); List<Move> all = _lists[ahead]; List(all); if (all.Count == 0) return -100000 - ahead;
            foreach (Move m in all) { int q = _quiet; Do(m); int worth = -Look(ahead - 1, -high, -low); Undo(m, q); if (worth > low) low = worth; if (low >= high) break; } return low;
        }
        /// <summary>For the side to move: stones count most, then rows that lack one stone, then free steps.</summary>
        private int Worth()
        {
            int me = Turn, it = 3 - Turn, sum = 100 * (Left(me) - Left(it)); foreach (int[] r in _rows) { int mine = 0, its = 0; foreach (int p in r) { if (_at[p] == me) mine++; else if (_at[p] == it) its++; } if (its == 0) sum += mine == 3 ? 12 : mine == 2 ? 14 : mine; if (mine == 0) sum -= its == 3 ? 12 : its == 2 ? 14 : its; }
            for (int i = 0; i < Points; i++) { if (_at[i] == 0) continue; int free = 0; foreach (int n in _next[i]) if (_at[n] == 0) free++; sum += _at[i] == me ? free * 2 : -free * 2; } return sum;
        }
    }
}
