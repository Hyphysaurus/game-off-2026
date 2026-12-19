using System.Collections.Generic;

namespace ShiftJam
{
    /// <summary>Four in a row (D-0442), no Unity objects: the rules, and a computer that looks some moves ahead. Sides are 1 and
    /// -1; cells run from the bottom left.</summary>
    public sealed class FourRun
    {
        public const int Wide = 7, High = 6, Cells = Wide * High;
        private static readonly int[][] Lines = MakeLines();
        private static readonly int[] Order = { 3, 2, 4, 1, 5, 0, 6 };
        private readonly int[] _cells = new int[Cells], _tall = new int[Wide];
        public int Count { get; private set; }
        public int Winner { get; private set; }
        public int[] Line { get; private set; }
        public bool Over => Winner != 0 || Count == Cells;
        public int At(int cell) => _cells[cell];
        public int Tall(int column) => _tall[column];
        public bool CanDrop(int column) => !Over && column >= 0 && column < Wide && _tall[column] < High;

        private static int[][] MakeLines()
        {
            var all = new List<int[]>();
            foreach ((int dx, int dy) in new[] { (1, 0), (0, 1), (1, 1), (1, -1) })
                for (int y = 0; y < High; y++)
                    for (int x = 0; x < Wide; x++)
                    {
                        int ex = x + dx * 3, ey = y + dy * 3; if (ex >= Wide || ey >= High || ey < 0) continue;
                        all.Add(new[] { y * Wide + x, (y + dy) * Wide + x + dx, (y + 2 * dy) * Wide + x + 2 * dx, ey * Wide + ex });
                    }
            return all.ToArray();
        }

        /// <returns>The cell it comes to rest in, or -1.</returns>
        public int Drop(int column, int side)
        {
            if (!CanDrop(column)) return -1;
            int cell = _tall[column]++ * Wide + column; _cells[cell] = side; Count++;
            foreach (int[] l in Lines) if (_cells[l[0]] == side && _cells[l[1]] == side && _cells[l[2]] == side && _cells[l[3]] == side) { Winner = side; Line = l; break; }
            return cell;
        }
        private void Undo(int column) { _cells[--_tall[column] * Wide + column] = 0; Count--; Winner = 0; Line = null; }

        /// <summary>The computer's column: the best after looking ahead, any one of the equally good.</summary>
        public int Choose(int side, int ahead, System.Random dice)
        {
            int best = int.MinValue, pick = -1, same = 0;
            foreach (int c in Order)
            {
                if (!CanDrop(c)) continue;
                Drop(c, side); int worth = -Worth(-side, ahead - 1, -1000000, 1000000); Undo(c);
                if (worth > best) { best = worth; pick = c; same = 1; } else if (worth == best && dice.Next(++same) == 0) pick = c;
            }
            return pick;
        }

        private int Worth(int side, int ahead, int low, int high)
        {
            if (Winner != 0) return -(10000 + ahead);   // the one who just moved has won; sooner is better
            if (Count == Cells) return 0;
            if (ahead <= 0)
            {
                int sum = 0;
                foreach (int[] l in Lines)
                {
                    int mine = 0, yours = 0; foreach (int i in l) { if (_cells[i] == side) mine++; else if (_cells[i] == -side) yours++; }
                    if (yours == 0) sum += mine * mine * mine; else if (mine == 0) sum -= yours * yours * yours;
                }
                return sum;
            }
            int best = -1000000;
            foreach (int c in Order)
            {
                if (!CanDrop(c)) continue;
                Drop(c, side); int worth = -Worth(-side, ahead - 1, -high, -low); Undo(c);
                if (worth > best) best = worth; if (best > low) low = best; if (low >= high) break;
            }
            return best;
        }
    }
}
