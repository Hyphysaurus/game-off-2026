using System.Collections.Generic;

namespace ShiftJam
{
    /// <summary>Mancala, the Kalah rules (D-0476). Holes 0 to 5 are side 0's with its store at 6, 7 to 12 side 1's with its store at 13;
    /// marbles go round in that order, past the other side's store.</summary>
    public sealed class KalahRun
    {
        public const int Holes = 14;
        public readonly int[] In = new int[Holes];
        public int Turn { get; private set; }
        public bool Over { get; private set; }

        public KalahRun(int each) { for (int i = 0; i < Holes; i++) In[i] = i % 7 == 6 ? 0 : each; }
        private KalahRun(KalahRun from) { System.Array.Copy(from.In, In, Holes); Turn = from.Turn; Over = from.Over; }
        public static int Store(int side) => side * 7 + 6;
        public bool Can(int hole) => !Over && hole >= Turn * 7 && hole < Turn * 7 + 6 && In[hole] > 0;

        /// <summary>Plays a hole. Every marble that changes holes is noted, in its order.</summary>
        public bool Play(int hole, List<(int from, int to)> moves = null)
        {
            if (!Can(hole)) return false; int hand = In[hole], at = hole, mine = Store(Turn), theirs = Store(1 - Turn); In[hole] = 0;
            while (hand > 0) { at = (at + 1) % Holes; if (at == theirs) continue; In[at]++; hand--; moves?.Add((hole, at)); }
            // the last one into an own empty hole takes what lies across
            if (at >= Turn * 7 && at < mine && In[at] == 1 && In[12 - at] > 0) { Take(at, mine, moves); Take(12 - at, mine, moves); }
            if (at != mine) Turn = 1 - Turn; bool low = true, high = true; for (int i = 0; i < 6; i++) { low &= In[i] == 0; high &= In[7 + i] == 0; }
            if (low || high) { Over = true; for (int i = 0; i < 6; i++) { Take(i, 6, moves); Take(7 + i, 13, moves); } }
            return true;
        }
        private void Take(int from, int to, List<(int, int)> moves) { for (; In[from] > 0; In[from]--) { In[to]++; moves?.Add((from, to)); } }

        /// <summary>The best hole when both sides look this many turns ahead.</summary>
        public int Best(int ahead, System.Random dice) { int pick = -1, worth = int.MinValue, side = Turn; for (int i = 0, start = dice.Next(6); i < 6; i++) { int h = side * 7 + (start + i) % 6; if (!Can(h)) continue; var t = new KalahRun(this); t.Play(h); int w = t.Worth(side, ahead - 1, int.MinValue + 1, int.MaxValue); if (w > worth) { worth = w; pick = h; } } return pick; }
        private int Worth(int side, int ahead, int low, int high)
        {
            if (Over || ahead <= 0) return In[Store(side)] - In[Store(1 - side)]; bool mine = Turn == side; int best = mine ? int.MinValue + 1 : int.MaxValue, first = Turn * 7;
            for (int h = first; h < first + 6; h++) { if (!Can(h)) continue; var t = new KalahRun(this); t.Play(h); int w = t.Worth(side, ahead - 1, low, high); if (mine) { if (w > best) best = w; if (w > low) low = w; } else { if (w < best) best = w; if (w < high) high = w; } if (low >= high) break; }
            return best;
        }
        public int Any(System.Random dice) { int n = 0; for (int i = 0; i < 6; i++) if (Can(Turn * 7 + i)) n++; n = dice.Next(n); for (int i = 0; i < 6; i++) if (Can(Turn * 7 + i) && n-- == 0) return Turn * 7 + i; return -1; }
        public int Computer(float careless, System.Random dice) => dice.NextDouble() < careless ? Any(dice) : Best(2, dice);
    }
}
