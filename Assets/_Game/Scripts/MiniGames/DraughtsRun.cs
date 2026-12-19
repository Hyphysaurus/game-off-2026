using System.Collections.Generic;

namespace ShiftJam
{
    /// <summary>English draughts (D-0501): eight by eight, twelve men each, jumping is a must, a king walks one square both ways, a man
    /// that becomes king stops there. Cells are y * 8 + x; side 1 begins and goes up.</summary>
    public sealed class DraughtsRun
    {
        public const int Side = 8, Cells = 64;
        private const int Quiet = 80;
        /// <summary>The squares it stands on one after the other, and those it jumped over.</summary>
        public sealed class Move { public int[] Path, Taken; }
        private readonly sbyte[] _at;
        private int _quiet;
        public int Turn { get; private set; } = 1;
        public List<Move> Moves { get; private set; }
        public bool Over => Moves.Count == 0 || _quiet >= Quiet;
        /// <summary>1, -1, or 0 for a draw; only when it is over.</summary>
        public int Winner => Moves.Count == 0 ? -Turn : 0;

        public DraughtsRun() { _at = new sbyte[Cells]; for (int i = 0; i < Cells; i++) if ((i % Side + i / Side) % 2 == 0) _at[i] = (sbyte)(i / Side < 3 ? 1 : i / Side > 4 ? -1 : 0); Moves = All(_at, Turn); }
        /// <summary>0 empty, 1 and -1 men, 2 and -2 kings.</summary>
        public int At(int cell) => _at[cell];
        public int Count(int side) { int n = 0; foreach (sbyte p in _at) if (p * side > 0) n++; return n; }

        public void Play(Move m) { _quiet = m.Taken.Length > 0 || _at[m.Path[0]] * Turn == 1 ? 0 : _quiet + 1; Do(_at, m); Turn = -Turn; Moves = All(_at, Turn); }

        private static void Do(sbyte[] b, Move m)
        {
            int from = m.Path[0], to = m.Path[m.Path.Length - 1]; sbyte p = b[from]; b[from] = 0; foreach (int t in m.Taken) b[t] = 0; if (p == 1 && to / Side == Side - 1) p = 2; else if (p == -1 && to / Side == 0) p = -2; b[to] = p;
        }

        private static List<Move> All(sbyte[] b, int side)
        {
            var all = new List<Move>(); var path = new List<int>(); var taken = new List<int>();
            for (int i = 0; i < Cells; i++) if (b[i] * side > 0) { path.Clear(); taken.Clear(); path.Add(i); sbyte p = b[i]; b[i] = 0; Jumps(b, side, p, path, taken, all); b[i] = p; }
            if (all.Count > 0) return all;
            for (int i = 0; i < Cells; i++) if (b[i] * side > 0) for (int w = 0; w < 4; w++) if (Goes(b[i], w)) { int to = Step(i, w); if (to >= 0 && b[to] == 0) all.Add(new Move { Path = new[] { i, to }, Taken = System.Array.Empty<int>() }); }
            return all;
        }
        private static void Jumps(sbyte[] b, int side, sbyte p, List<int> path, List<int> taken, List<Move> all)
        {
            int at = path[path.Count - 1]; bool more = false;
            // a man that has just come to the last row is king and stops
            if (path.Count == 1 || p == 2 || p == -2 || at / Side != (side > 0 ? Side - 1 : 0))
                for (int w = 0; w < 4; w++)
                {
                    if (!Goes(p, w)) continue; int over = Step(at, w); if (over < 0 || b[over] * side >= 0 || taken.Contains(over)) continue; int to = Step(over, w); if (to < 0 || b[to] != 0) continue;
                    more = true; path.Add(to); taken.Add(over); Jumps(b, side, p, path, taken, all); path.RemoveAt(path.Count - 1); taken.RemoveAt(taken.Count - 1);
                }
            if (!more && path.Count > 1) all.Add(new Move { Path = path.ToArray(), Taken = taken.ToArray() });
        }
        /// <summary>Ways 0 and 1 go up, 2 and 3 down.</summary>
        private static bool Goes(sbyte p, int way) => p == 2 || p == -2 || (p > 0) == way < 2;
        private static int Step(int at, int way) { int x = at % Side + (way % 2 == 0 ? -1 : 1), y = at / Side + (way < 2 ? 1 : -1); return x < 0 || y < 0 || x >= Side || y >= Side ? -1 : y * Side + x; }

        /// <summary>How many games of so many moves there are from here: the known numbers check the rules.</summary>
        public long Games(int deep) => Games(_at, Turn, deep);
        private static long Games(sbyte[] b, int side, int deep) { if (deep == 0) return 1; long n = 0; foreach (Move m in All(b, side)) { var next = (sbyte[])b.Clone(); Do(next, m); n += Games(next, -side, deep - 1); } return n; }

        public Move Choose(int ahead, System.Random dice)
        {
            Move best = null; int most = int.MinValue; foreach (Move m in Moves) { var next = (sbyte[])_at.Clone(); Do(next, m); int v = -Look(next, -Turn, ahead - 1, -1000000, 1000000) * 8 + dice.Next(8); if (v > most) { most = v; best = m; } } return best;
        }
        private static int Look(sbyte[] b, int side, int deep, int low, int high)
        {
            List<Move> all = All(b, side); if (all.Count == 0) return -100000 - deep; if (deep <= 0 && all[0].Taken.Length == 0) return Worth(b) * side;   // never judged in the middle of an exchange
            foreach (Move m in all) { var next = (sbyte[])b.Clone(); Do(next, m); int v = -Look(next, -side, deep - 1, -high, -low); if (v > low) low = v; if (low >= high) break; } return low;
        }
        private static int Worth(sbyte[] b) { int n = 0; for (int i = 0; i < Cells; i++) { int p = b[i], y = i / Side; if (p == 0) continue; int x = i % Side, mid = x > 1 && x < 6 && y > 1 && y < 6 ? 4 : 0; n += p == 1 ? 100 + y * 3 + mid + (y == 0 ? 8 : 0) : p == -1 ? -100 - (7 - y) * 3 - mid - (y == 7 ? 8 : 0) : p == 2 ? 165 + mid * 2 : -165 - mid * 2; } return n; }
    }
}
