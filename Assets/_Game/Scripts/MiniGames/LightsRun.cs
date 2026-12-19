namespace ShiftJam
{
    /// <summary>The floor lights (D-0457), no scene objects: four by four, one bit a light. A press switches a light and those
    /// next to it. Every board made here can be done.</summary>
    public sealed class LightsRun
    {
        public const int Across = 4, Count = Across * Across;
        private static byte[] _least;
        private readonly int _start, _allowed;
        public int Lit { get; private set; }
        public int Left { get; private set; }
        public bool Cleared => Lit == 0;
        public bool Lost => Lit != 0 && Left <= 0;

        public LightsRun(int least, int spare, int seed)
        {
            var dice = new System.Random(seed); byte[] table = Least; int n = 0;
            for (int i = 1; i < table.Length; i++) if (table[i] == least) n++;
            int pick = n > 0 ? dice.Next(n) : 0; _start = 1; for (int i = 1; i < table.Length; i++) if (table[i] == least && pick-- == 0) { _start = i; break; }
            _allowed = table[_start] + spare; Again();
        }
        public void Again() { Lit = _start; Left = _allowed; }
        public bool On(int i) => (Lit & (1 << i)) != 0;
        public int Number { get { int n = 0; for (int i = 0; i < Count; i++) if (On(i)) n++; return n; } }
        public void Press(int i) { if (Cleared || Lost) return; Lit ^= Mask(i); Left--; }

        public static int Mask(int i)
        {
            int x = i % Across, y = i / Across, m = 1 << i;
            if (x > 0) m |= 1 << (i - 1); if (x < Across - 1) m |= 1 << (i + 1); if (y > 0) m |= 1 << (i - Across); if (y < Across - 1) m |= 1 << (i + Across);
            return m;
        }

        /// <summary>For every picture of lights the fewest presses that put it out; 255 when nothing does. Order never matters and
        /// pressing twice is pressing not at all, so every set of presses is tried once.</summary>
        public static byte[] Least
        {
            get
            {
                if (_least != null) return _least;
                var table = new byte[1 << Count]; for (int i = 0; i < table.Length; i++) table[i] = 255;
                for (int set = 0; set < table.Length; set++)
                {
                    int lit = 0; byte n = 0; for (int i = 0; i < Count; i++) if ((set & (1 << i)) != 0) { lit ^= Mask(i); n++; }
                    if (n < table[lit]) table[lit] = n;
                }
                return _least = table;
            }
        }
    }
}
