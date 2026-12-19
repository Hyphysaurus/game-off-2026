using System.Collections.Generic;

namespace ShiftJam
{
    /// <summary>A field of hidden mines (D-0502). The mines are laid at the first opening, never under it or beside it.</summary>
    public sealed class MineRun
    {
        public const int Side = 8, Cells = Side * Side;
        private readonly System.Random _dice;
        private readonly bool[] _mine = new bool[Cells];
        private bool _laid;
        public readonly bool[] Open = new bool[Cells], Flag = new bool[Cells];
        public int Mines { get; }
        public int Flags { get; private set; }
        /// <summary>Squares without a mine that are still shut.</summary>
        public int Left { get; private set; }
        public bool Blown { get; private set; }
        public bool Won => _laid && Left == 0 && !Blown;
        public bool Over => Won || Blown;

        public MineRun(int mines, int seed) { Mines = mines; _dice = new System.Random(seed); Left = Cells - mines; }
        public bool Mine(int cell) => _mine[cell];
        public static List<int> Round(int cell) { var all = new List<int>(8); int x = cell % Side, y = cell / Side; for (int b = -1; b <= 1; b++) for (int a = -1; a <= 1; a++) if ((a != 0 || b != 0) && x + a >= 0 && y + b >= 0 && x + a < Side && y + b < Side) all.Add((y + b) * Side + x + a); return all; }
        public int Number(int cell) { int n = 0; foreach (int r in Round(cell)) if (_mine[r]) n++; return n; }

        private void Lay(int first) { _laid = true; var free = new List<int>(); var keep = Round(first); for (int i = 0; i < Cells; i++) if (i != first && !keep.Contains(i)) free.Add(i); for (int i = 0; i < Mines && free.Count > 0; i++) { int at = _dice.Next(free.Count); _mine[free[at]] = true; free.RemoveAt(at); } }

        /// <summary>Opens a square, and all round it as long as there is no mine near. False: nothing happened.</summary>
        public bool Dig(int cell)
        {
            if (Over || Open[cell] || Flag[cell]) return false; if (!_laid) Lay(cell); if (_mine[cell]) { Open[cell] = true; Blown = true; return true; }
            var next = new Queue<int>(); next.Enqueue(cell); Open[cell] = true; Left--;
            while (next.Count > 0) { int at = next.Dequeue(); if (Number(at) > 0) continue; foreach (int r in Round(at)) if (!Open[r] && !Flag[r]) { Open[r] = true; Left--; next.Enqueue(r); } }
            return true;
        }
        public bool Mark(int cell) { if (Over || Open[cell]) return false; Flag[cell] = !Flag[cell]; Flags += Flag[cell] ? 1 : -1; return true; }
    }
}
