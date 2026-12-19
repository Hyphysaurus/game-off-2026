using System.Collections.Generic;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>One board of mirrors (D-0510): the light comes in from the left, turns at every mirror, goes through crystals and ends at
    /// a block or the edge. Cells are y * 7 + x, y 0 the far row.</summary>
    public sealed class BeamRun
    {
        public const int Side = 7, Cells = Side * Side;
        private readonly string _board;
        private readonly int _row;
        private readonly char[] _is = new char[Cells];
        public readonly bool[] Lit = new bool[Cells];
        /// <summary>Where the light turns, from the edge it comes in by to where it ends; x to the right, y away from the far row.</summary>
        public readonly List<Vector2> Path = new List<Vector2>();
        public int Crystals { get; private set; }
        public int Found { get; private set; }
        public int Turns { get; private set; }
        public bool Done => Found == Crystals;

        public BeamRun(string board) { _board = board; _row = board[0] - '0'; Again(); }
        public void Again() { string[] rows = _board.Substring(2).Split('/'); Crystals = Turns = 0; for (int i = 0; i < Cells; i++) { _is[i] = rows[i / Side][i % Side]; if (_is[i] == 'o') Crystals++; } Shine(); }
        public char Is(int cell) => _is[cell];
        public int Row => _row;
        public bool Mirror(int cell) => _is[cell] == '1' || _is[cell] == '2';
        public bool Turn(int cell) { if (Done || !Mirror(cell)) return false; _is[cell] = _is[cell] == '1' ? '2' : '1'; Turns++; Shine(); return true; }

        private void Shine()
        {
            System.Array.Clear(Lit, 0, Cells); Path.Clear(); Found = 0; int x = -1, y = _row, dx = 1, dy = 0; Path.Add(new Vector2(x, y));
            for (int steps = 0; steps < Cells * 4; steps++)
            {
                int tx = x + dx, ty = y + dy; if (tx < 0 || ty < 0 || tx >= Side || ty >= Side) { Path.Add(new Vector2(x + dx * 0.5f, y + dy * 0.5f)); return; } int cell = ty * Side + tx; if (_is[cell] == '#') { Path.Add(new Vector2(x + dx * 0.55f, y + dy * 0.55f)); return; }
                x = tx; y = ty; if (!Lit[cell]) { Lit[cell] = true; if (_is[cell] == 'o') Found++; } if (!Mirror(cell)) continue;
                int was = dx; if (_is[cell] == '1') { dx = -dy; dy = -was; } else { dx = dy; dy = was; } Path.Add(new Vector2(x, y));
            }
            Path.Add(new Vector2(x, y));
        }

        /// <summary>The fewest mirrors to turn, and how many ways there are to do it with so few.</summary>
        public static int Fewest(string board, int most, out int ways)
        {
            var mirrors = new List<int>(); var run = new BeamRun(board); for (int i = 0; i < Cells; i++) if (run.Mirror(i)) mirrors.Add(i); ways = 0; int best = most + 1;
            for (int bits = 0; bits < 1 << mirrors.Count; bits++) { int n = 0; for (int b = bits; b != 0; b &= b - 1) n++; if (n > best) continue; run.Again(); for (int i = 0; i < mirrors.Count; i++) if ((bits >> i & 1) != 0) { int c = mirrors[i]; run._is[c] = run._is[c] == '1' ? '2' : '1'; } run.Shine(); if (!run.Done) continue; if (n < best) { best = n; ways = 0; } ways++; }
            return best;
        }
    }
}
