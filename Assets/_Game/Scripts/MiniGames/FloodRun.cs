using System.Collections.Generic;

namespace ShiftJam
{
    /// <summary>A board of colours; the patch in the near left corner takes the picked colour and all that touches it (D-0515). Cells are
    /// y * 9 + x, y 0 the near row.</summary>
    public sealed class FloodRun
    {
        public const int Side = 9, Cells = Side * Side, Colours = 5;
        private readonly int[] _first;
        public readonly int[] Is;
        private readonly Stack<int> _todo = new Stack<int>();
        public readonly bool[] Mine = new bool[Cells];
        /// <summary>What the plan of always taking the most needs.</summary>
        public readonly int Plan;
        public readonly int Most;
        public int Turns { get; private set; }
        public int Size { get; private set; }
        public bool Done => Size == Cells;
        public bool Lost => !Done && Turns >= Most;

        public FloodRun(int seed, int spare) { var dice = new System.Random(seed); _first = new int[Cells]; for (int i = 0; i < Cells; i++) _first[i] = dice.Next(Colours); Is = (int[])_first.Clone(); Measure(); while (!Done) Pick(Greedy()); Plan = Turns; Most = Plan + spare; Again(); }
        public void Again() { System.Array.Copy(_first, Is, Cells); Turns = 0; Measure(); }
        public bool Pick(int colour) { if (Done || (Most > 0 && Lost) || colour == Is[0]) return false; for (int i = 0; i < Cells; i++) if (Mine[i]) Is[i] = colour; Turns++; Measure(); return true; }
        private void Measure() => Size = Fill(Is, Mine, Is[0]);
        /// <summary>How big the patch would be with this colour.</summary>
        public int Would(int colour) { var board = (int[])Is.Clone(); for (int i = 0; i < Cells; i++) if (Mine[i]) board[i] = colour; return Fill(board, new bool[Cells], colour); }
        public int Greedy() { int best = -1, most = -1; for (int c = 0; c < Colours; c++) { if (c == Is[0]) continue; int n = Would(c); if (n > most) { most = n; best = c; } } return best; }
        private int Fill(int[] board, bool[] mine, int colour)
        {
            System.Array.Clear(mine, 0, Cells); _todo.Clear(); _todo.Push(0); mine[0] = true; int n = 0;
            while (_todo.Count > 0) { int c = _todo.Pop(), x = c % Side, y = c / Side; n++; if (x > 0) Try(c - 1); if (x < Side - 1) Try(c + 1); if (y > 0) Try(c - Side); if (y < Side - 1) Try(c + Side); } return n;
            void Try(int c) { if (mine[c] || board[c] != colour) return; mine[c] = true; _todo.Push(c); }
        }
    }
}
