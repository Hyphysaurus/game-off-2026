using System;

namespace ShiftJam
{
    /// <summary>Five dice, three rolls a turn, eight rows to fill, each once (D-0511).</summary>
    public sealed class FiveRun
    {
        public enum Row { Fours, Fives, Sixes, ThreeAlike, FullHouse, FourInARow, FiveInARow, FiveAlike }
        public const int Dice = 5, Rows = 8, Again = 2;
        private readonly Random _dice;
        private readonly int[] _fixed;
        /// <summary>1 to 6.</summary>
        public readonly int[] Face = new int[Dice];
        public readonly bool[] Kept = new bool[Dice];
        /// <summary>Under 0: still free.</summary>
        public readonly int[] Wrote = new int[Rows];
        public int Left { get; private set; }
        public int Turn { get; private set; }
        public bool Over => Turn >= Rows;
        public int Points { get { int n = 0; foreach (int w in Wrote) n += Math.Max(0, w); return n; } }

        public FiveRun(int[] fixedPoints, int seed) { _fixed = fixedPoints; _dice = new Random(seed); for (int i = 0; i < Rows; i++) Wrote[i] = -1; Begin(); }
        private void Begin() { Array.Clear(Kept, 0, Dice); Throw(); Left = Again; }
        private void Throw() { for (int i = 0; i < Dice; i++) if (!Kept[i]) Face[i] = _dice.Next(1, 7); }
        public bool CanRoll { get { if (Over || Left <= 0) return false; foreach (bool k in Kept) if (!k) return true; return false; } }
        public bool Roll() { if (!CanRoll) return false; Throw(); Left--; return true; }
        public bool Keep(int die) { if (Over || Left <= 0) return false; Kept[die] = !Kept[die]; return true; }
        public bool Write(int row) { if (Over || Wrote[row] >= 0) return false; Wrote[row] = Worth(Face, row, _fixed); Turn++; if (!Over) Begin(); return true; }
        public int Worth(int row) => Worth(Face, row, _fixed);

        public static int Worth(int[] face, int row, int[] fixedPoints)
        {
            Span<int> n = stackalloc int[7]; int sum = 0, most = 0, kinds = 0, run = 0, longest = 0; foreach (int f in face) { n[f]++; sum += f; } for (int f = 1; f < 7; f++) { most = Math.Max(most, n[f]); if (n[f] > 0) { kinds++; run++; longest = Math.Max(longest, run); } else run = 0; }
            switch ((Row)row)
            {
                case Row.Fours: return n[4] * 4; case Row.Fives: return n[5] * 5; case Row.Sixes: return n[6] * 6; case Row.ThreeAlike: return most >= 3 ? sum : 0;
                case Row.FullHouse: return most == 5 || (most == 3 && kinds == 2) ? fixedPoints[0] : 0; case Row.FourInARow: return longest >= 4 ? fixedPoints[1] : 0; case Row.FiveInARow: return longest == 5 ? fixedPoints[2] : 0; default: return most == 5 ? fixedPoints[3] : 0;
            }
        }
    }
}
