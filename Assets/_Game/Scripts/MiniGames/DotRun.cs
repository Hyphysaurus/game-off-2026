using System.Collections.Generic;

namespace ShiftJam
{
    /// <summary>Dots and boxes, 5 by 3 (D-0477). The lines across come first, row by row from below, then the upright ones, row by row.</summary>
    public sealed class DotRun
    {
        public const int W = 5, H = 3, Across = W * (H + 1), Lines = Across + (W + 1) * H, Boxes = W * H;
        public readonly bool[] Laid = new bool[Lines];
        /// <summary>-1 open, otherwise the side that closed it.</summary>
        public readonly int[] Owner = new int[Boxes];
        public int Turn { get; private set; }
        public int Left { get; private set; } = Lines;
        public bool Over => Left == 0;
        private static readonly int[][] Round = Make();

        public DotRun() { for (int i = 0; i < Boxes; i++) Owner[i] = -1; }
        private static int[][] Make() { var r = new int[Boxes][]; for (int i = 0; i < Boxes; i++) { int x = i % W, y = i / W; r[i] = new[] { y * W + x, (y + 1) * W + x, Across + y * (W + 1) + x, Across + y * (W + 1) + x + 1 }; } return r; }
        private int Sides(int box) { int n = 0; foreach (int l in Round[box]) if (Laid[l]) n++; return n; }
        public int Count(int side) { int n = 0; foreach (int o in Owner) if (o == side) n++; return n; }

        /// <summary>Lays a match; whoever closes a box goes again.</summary>
        public bool Lay(int line, out bool closed)
        {
            closed = false; if (line < 0 || line >= Lines || Laid[line]) return false; Laid[line] = true; Left--;
            for (int b = 0; b < Boxes; b++) if (Owner[b] < 0 && Sides(b) == 4) { Owner[b] = Turn; closed = true; } if (!closed) Turn = 1 - Turn; return true;
        }

        /// <summary>Closes what it can, then gives nothing away, then gives as little as it can.</summary>
        public int Careful(System.Random dice)
        {
            var safe = new List<int>(); int least = int.MaxValue, give = -1;
            for (int l = 0; l < Lines; l++) { if (Laid[l]) continue; bool closes = false, gives = false; for (int b = 0; b < Boxes; b++) if (System.Array.IndexOf(Round[b], l) >= 0) { int s = Sides(b); closes |= s == 3; gives |= s == 2; } if (closes) return l; if (!gives) safe.Add(l); }
            if (safe.Count > 0) return safe[dice.Next(safe.Count)];
            for (int l = 0; l < Lines; l++) { if (Laid[l]) continue; int n = Gives(l); if (n < least || (n == least && dice.Next(2) == 0)) { least = n; give = l; } } return give;
        }
        /// <summary>How many boxes the other side can close in a row after this match.</summary>
        private int Gives(int line)
        {
            var was = (bool[])Laid.Clone(); Laid[line] = true; int n = 0; bool more = true;
            while (more) { more = false; for (int b = 0; b < Boxes; b++) if (Sides(b) == 3) { foreach (int l in Round[b]) Laid[l] = true; n++; more = true; } }
            System.Array.Copy(was, Laid, Lines); return n;
        }
        /// <summary>Closes a box if it sees one, otherwise anything.</summary>
        public int Greedy(System.Random dice) { for (int b = 0; b < Boxes; b++) if (Sides(b) == 3) foreach (int l in Round[b]) if (!Laid[l]) return l; return Any(dice); }
        public int Any(System.Random dice) { int n = dice.Next(Left); for (int l = 0; l < Lines; l++) if (!Laid[l] && n-- == 0) return l; return -1; }
        public int Computer(float careless, System.Random dice) => dice.NextDouble() < careless ? Greedy(dice) : Careful(dice);

        /// <summary>The middle of a line, in boxes from the lower left dot.</summary>
        public static UnityEngine.Vector2 Middle(int line) => line < Across ? new UnityEngine.Vector2(line % W + 0.5f, line / W) : new UnityEngine.Vector2((line - Across) % (W + 1), (line - Across) / (W + 1) + 0.5f);
    }
}
