using System.Collections.Generic;

namespace ShiftJam
{
    /// <summary>Reversi (D-0466), no Unity objects: the rules, and a computer that looks some moves ahead. Sides are 1 (black, it
    /// begins) and -1; cells run from the bottom left, row by row.</summary>
    public sealed class FlipRun
    {
        public const int Side = 8, Cells = Side * Side;
        private static readonly (int x, int y)[] Ways = { (1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (1, -1), (-1, 1), (-1, -1) };
        private static readonly int[] Corner = { 100, -20, 10, 5, -20, -50, -2, -2, 10, -2, 1, 1, 5, -2, 1, 1 };   // a quarter of the board; the rest is its mirror
        private readonly int[] _cells = new int[Cells];
        /// <summary>The cells the last move turned over.</summary>
        public readonly List<int> Turned = new List<int>();
        /// <summary>Whose move it is; 0 when neither can move any more.</summary>
        public int Turn { get; private set; } = 1;
        /// <summary>The one who had to miss a turn after the last move, or 0.</summary>
        public int Passed { get; private set; }
        public bool Over => Turn == 0;
        public int At(int cell) => _cells[cell];

        public FlipRun() { _cells[27] = _cells[36] = -1; _cells[28] = _cells[35] = 1; }
        private FlipRun(FlipRun from) { System.Array.Copy(from._cells, _cells, Cells); Turn = from.Turn; }

        public int Count(int side) { int n = 0; foreach (int c in _cells) if (c == side) n++; return n; }

        private int Run(int cell, int side, (int x, int y) way)
        {
            int x = cell % Side + way.x, y = cell / Side + way.y, n = 0;
            while (x >= 0 && y >= 0 && x < Side && y < Side) { int c = _cells[y * Side + x]; if (c == 0) return 0; if (c == side) return n; n++; x += way.x; y += way.y; }
            return 0;
        }
        public bool Can(int cell, int side) { if (cell < 0 || cell >= Cells || _cells[cell] != 0) return false; foreach (var w in Ways) if (Run(cell, side, w) > 0) return true; return false; }
        public List<int> Moves(int side) { var all = new List<int>(); for (int i = 0; i < Cells; i++) if (Can(i, side)) all.Add(i); return all; }
        private bool Any(int side) { for (int i = 0; i < Cells; i++) if (Can(i, side)) return true; return false; }

        public bool Play(int cell)
        {
            if (Over || !Can(cell, Turn)) return false; Turned.Clear(); Passed = 0;
            foreach (var w in Ways) { int n = Run(cell, Turn, w); for (int i = 1; i <= n; i++) Turned.Add(cell + i * (w.y * Side + w.x)); }
            _cells[cell] = Turn; foreach (int t in Turned) _cells[t] = Turn;
            if (Any(-Turn)) Turn = -Turn; else if (Any(Turn)) Passed = -Turn; else Turn = 0;
            return true;
        }

        /// <summary>The computer's cell: the best after looking ahead, any one of the equally good; -1 if there is none.</summary>
        public int Choose(int ahead, System.Random dice)
        {
            int best = int.MinValue, pick = -1, same = 0;
            foreach (int m in Moves(Turn))
            {
                var next = new FlipRun(this); next.Play(m); int worth = next.Worth(Turn, ahead - 1, -1000000, 1000000);
                if (worth > best) { best = worth; pick = m; same = 1; } else if (worth == best && dice.Next(++same) == 0) pick = m;
            }
            return pick;
        }

        private int Worth(int side, int ahead, int low, int high)
        {
            if (Over) return (Count(side) - Count(-side)) * 1000;
            if (ahead <= 0)
            {
                int sum = 0; for (int i = 0; i < Cells; i++) if (_cells[i] != 0) { int x = i % Side, y = i / Side; if (x > 3) x = 7 - x; if (y > 3) y = 7 - y; sum += _cells[i] * side * Corner[y * 4 + x]; }
                return sum + 5 * (Moves(side).Count - Moves(-side).Count);
            }
            bool mine = Turn == side; int best = mine ? -10000000 : 10000000;
            foreach (int m in Moves(Turn))
            {
                var next = new FlipRun(this); next.Play(m); int worth = next.Worth(side, ahead - 1, low, high);
                if (mine) { if (worth > best) best = worth; if (best > low) low = best; } else { if (worth < best) best = worth; if (best < high) high = best; }
                if (low >= high) break;
            }
            return best;
        }

        /// <summary>How many games of so many moves there are from here: known numbers, so the rules can be checked.</summary>
        public long Games(int moves) { if (moves == 0 || Over) return 1; long n = 0; foreach (int m in Moves(Turn)) { var next = new FlipRun(this); next.Play(m); n += next.Games(moves - 1); } return n; }
    }
}
