using System.Collections.Generic;

namespace ShiftJam
{
    /// <summary>Marble solitaire on the cross of 33 holes (D-0473), no Unity objects. Cells run from the bottom left of a 7 x 7 square,
    /// row by row; the corners are no holes.</summary>
    public sealed class PegRun
    {
        public const int Side = 7, Cells = Side * Side, Middle = Cells / 2;
        public static readonly int[] Ways = { 1, -1, Side, -Side };
        public struct Jump { public int From, To; public int Over => (From + To) / 2; }
        private readonly bool[] _full = new bool[Cells];
        private readonly Stack<Jump> _done = new Stack<Jump>();
        public int Left { get; private set; } = 32;
        public int Jumps => _done.Count;
        public bool Over => Left > 0 && All().Count == 0;

        public PegRun() { for (int i = 0; i < Cells; i++) _full[i] = Hole(i) && i != Middle; }
        public static bool Hole(int cell) { if (cell < 0 || cell >= Cells) return false; int x = cell % Side, y = cell / Side; return (x > 1 && x < 5) || (y > 1 && y < 5); }
        public bool Full(int cell) => cell >= 0 && cell < Cells && _full[cell];

        public bool Can(int from, int way)
        {
            int to = from + way * 2; if (!Full(from) || !Full(from + way) || !Hole(to) || _full[to]) return false;
            return way == Side || way == -Side || from / Side == to / Side;   // a jump sideways stays in its row
        }
        public bool Go(int from, int way) { if (!Can(from, way)) return false; var j = new Jump { From = from, To = from + way * 2 }; _full[j.From] = _full[j.Over] = false; _full[j.To] = true; Left--; _done.Push(j); return true; }
        public bool Back(out Jump j) { j = default; if (_done.Count == 0) return false; j = _done.Pop(); _full[j.From] = _full[j.Over] = true; _full[j.To] = false; Left++; return true; }
        public List<(int from, int way)> All() { var all = new List<(int, int)>(); for (int i = 0; i < Cells; i++) if (_full[i]) foreach (int w in Ways) if (Can(i, w)) all.Add((i, w)); return all; }
    }
}
