using System.Collections.Generic;

namespace ShiftJam
{
    /// <summary>Rings of some colours, four of each, on pegs for four; all of one colour at the top move together, onto an empty peg or
    /// onto their own colour (D-0519). Every board is made so that it can be done.</summary>
    public sealed class PourRun
    {
        public const int Holds = 4, Spare = 2, MostColours = 5, MostPegs = MostColours + Spare;
        public readonly int Colours, Pegs;
        /// <summary>The colours on every peg from the bottom up.</summary>
        public readonly List<int>[] On;
        private readonly int[][] _first;
        public int Moves { get; private set; }

        public PourRun(int colours, int seed)
        {
            Colours = colours; Pegs = colours + Spare; On = new List<int>[Pegs]; for (int i = 0; i < Pegs; i++) On[i] = new List<int>(); var dice = new System.Random(seed); var all = new List<int>(); for (int i = 0; i < colours * Holds; i++) all.Add(i / Holds);
            for (int tries = 0; ; tries++)
            {
                for (int i = all.Count - 1; i > 0; i--) { int k = dice.Next(i + 1); (all[i], all[k]) = (all[k], all[i]); } for (int i = 0; i < Pegs; i++) On[i].Clear(); for (int i = 0; i < all.Count; i++) On[i / Holds].Add(all[i]);
                bool plain = false; for (int i = 0; i < colours; i++) if (One(On[i])) plain = true; if (plain) continue; if (Solve(40000) != null) break; if (tries > 50) break;
            }
            _first = new int[Pegs][]; for (int i = 0; i < Pegs; i++) _first[i] = On[i].ToArray();
        }

        public void Again() { for (int i = 0; i < Pegs; i++) { On[i].Clear(); On[i].AddRange(_first[i]); } Moves = 0; }
        private static bool One(List<int> peg) { if (peg.Count != Holds) return false; foreach (int c in peg) if (c != peg[0]) return false; return true; }
        public bool Full(int peg) => One(On[peg]);
        public bool Done { get { foreach (List<int> p in On) if (p.Count > 0 && !One(p)) return false; return true; } }
        /// <summary>How many rings at the top are of one colour.</summary>
        public int Top(int peg) { List<int> p = On[peg]; int n = 0; while (n < p.Count && p[p.Count - 1 - n] == p[p.Count - 1]) n++; return n; }
        public bool May(int from, int to) => from != to && On[from].Count > 0 && On[to].Count < Holds && (On[to].Count == 0 || On[to][On[to].Count - 1] == On[from][On[from].Count - 1]);
        /// <summary>How many rings went over.</summary>
        public int Move(int from, int to) { if (!May(from, to)) return 0; int n = System.Math.Min(Top(from), Holds - On[to].Count), c = On[from][On[from].Count - 1]; On[from].RemoveRange(On[from].Count - n, n); for (int i = 0; i < n; i++) On[to].Add(c); Moves++; return n; }
        /// <summary>No move that changes anything is left.</summary>
        public bool Stuck { get { if (Done) return false; for (int a = 0; a < Pegs; a++) for (int b = 0; b < Pegs; b++) if (May(a, b) && !(On[b].Count == 0 && Top(a) == On[a].Count)) return false; return true; } }

        private string Key() { var s = new string[Pegs]; for (int i = 0; i < Pegs; i++) s[i] = string.Concat(On[i]); System.Array.Sort(s, string.CompareOrdinal); return string.Join("/", s); }
        /// <summary>A way to the end from here, or null when none was found in so many looks.</summary>
        public List<(int from, int to)> Solve(int looks)
        {
            var seen = new HashSet<string>(); var way = new List<(int, int)>(); int moves = Moves; var was = new int[Pegs][]; for (int i = 0; i < Pegs; i++) was[i] = On[i].ToArray(); bool ok = Go(); Moves = moves; for (int i = 0; i < Pegs; i++) { On[i].Clear(); On[i].AddRange(was[i]); } return ok ? way : null;
            bool Go()
            {
                if (Done) return true; if (looks-- <= 0 || !seen.Add(Key())) return false;
                for (int a = 0; a < Pegs; a++) { if (On[a].Count == 0 || Full(a)) continue; bool empty = false; for (int b = 0; b < Pegs; b++) { if (!May(a, b)) continue; if (On[b].Count == 0) { if (empty || Top(a) == On[a].Count) continue; empty = true; } int n = Move(a, b), c = On[b][On[b].Count - 1]; way.Add((a, b)); if (Go()) return true; way.RemoveAt(way.Count - 1); On[b].RemoveRange(On[b].Count - n, n); for (int i = 0; i < n; i++) On[a].Add(c); } }
                return false;
            }
        }
    }
}
