using System.Collections.Generic;

namespace ShiftJam
{
    /// <summary>A hidden picture of eight by eight, told by the runs in each row and column (D-0507). Cells are y * 8 + x, y 0 at the
    /// top.</summary>
    public sealed class PictRun
    {
        public const int Side = 8, Cells = Side * Side;
        public enum Cell : byte { Empty, Painted, Crossed }
        private readonly bool[] _is = new bool[Cells];
        public readonly Cell[] At = new Cell[Cells];

        public PictRun(string rows) { string[] r = rows.Split('/'); for (int y = 0; y < Side && y < r.Length; y++) for (int x = 0; x < Side && x < r[y].Length; x++) _is[y * Side + x] = r[y][x] == '#'; }
        public bool Is(int cell) => _is[cell];
        private static int CellOf(bool row, int line, int i) => row ? line * Side + i : i * Side + line;

        /// <summary>The runs of a row or column, as the picture has them or as it is painted so far.</summary>
        public List<int> Runs(bool row, int line, bool painted)
        {
            var all = new List<int>(4); int n = 0; for (int i = 0; i <= Side; i++) { bool on = false; if (i < Side) { int c = CellOf(row, line, i); on = painted ? At[c] == Cell.Painted : _is[c]; } if (on) n++; else if (n > 0) { all.Add(n); n = 0; } } if (all.Count == 0) all.Add(0); return all;
        }
        public bool Fits(bool row, int line) { List<int> a = Runs(row, line, false), b = Runs(row, line, true); if (a.Count != b.Count) return false; for (int i = 0; i < a.Count; i++) if (a[i] != b[i]) return false; return true; }
        public bool Done { get { for (int i = 0; i < Side; i++) if (!Fits(true, i) || !Fits(false, i)) return false; return true; } }
        public void Set(int cell, Cell to) => At[cell] = At[cell] == to ? Cell.Empty : to;

        /// <summary>Paints and crosses out only what the numbers leave no choice about. True when that finds the whole picture.</summary>
        public bool Think()
        {
            for (bool more = true; more;)
            {
                more = false; for (int k = 0; k < Side * 2; k++)
                {
                    bool row = k < Side; int line = k % Side, all = 255, any = 0; List<int> runs = Runs(row, line, false);
                    for (int bits = 0; bits < 256; bits++) { bool ok = true; for (int i = 0; i < Side && ok; i++) { Cell c = At[CellOf(row, line, i)]; ok = c == Cell.Empty || (c == Cell.Painted) == ((bits >> i & 1) != 0); } if (ok && Same(bits, runs)) { all &= bits; any |= bits; } }
                    for (int i = 0; i < Side; i++) { int c = CellOf(row, line, i); if (At[c] != Cell.Empty) continue; if ((all >> i & 1) != 0) { At[c] = Cell.Painted; more = true; } else if ((any >> i & 1) == 0) { At[c] = Cell.Crossed; more = true; } }
                }
            }
            foreach (Cell c in At) if (c == Cell.Empty) return false; return Done;
        }
        private static bool Same(int bits, List<int> runs) { int n = 0, at = 0; for (int i = 0; i <= Side; i++) { if (i < Side && (bits >> i & 1) != 0) n++; else if (n > 0) { if (at >= runs.Count || runs[at++] != n) return false; n = 0; } } return at == runs.Count || (at == 0 && runs.Count == 1 && runs[0] == 0); }
    }
}
