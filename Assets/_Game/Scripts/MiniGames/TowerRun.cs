using System.Collections.Generic;

namespace ShiftJam
{
    /// <summary>The ring tower (D-0461), no scene objects. Ring 0 is the smallest; it starts on peg 0 and belongs on peg 2.</summary>
    public sealed class TowerRun
    {
        public readonly List<int>[] Pegs = { new List<int>(), new List<int>(), new List<int>() };
        private readonly int _rings;
        private int _from = -1;
        public int Held { get; private set; } = -1;
        public int Moves { get; private set; }
        public int Fewest => (1 << _rings) - 1;
        public bool Done => Pegs[2].Count == _rings;

        public TowerRun(int rings) { _rings = rings; for (int i = rings - 1; i >= 0; i--) Pegs[0].Add(i); }
        private int Top(int peg) => Pegs[peg].Count == 0 ? int.MaxValue : Pegs[peg][Pegs[peg].Count - 1];
        public bool CanTake(int peg) => Held < 0 && !Done && Pegs[peg].Count > 0;
        public bool CanPut(int peg) => Held >= 0 && Held < Top(peg);
        public void Take(int peg) { if (!CanTake(peg)) return; Held = Top(peg); Pegs[peg].RemoveAt(Pegs[peg].Count - 1); _from = peg; }
        public void Put(int peg) { if (!CanPut(peg)) return; Pegs[peg].Add(Held); Held = -1; if (peg != _from) Moves++; }
    }
}
