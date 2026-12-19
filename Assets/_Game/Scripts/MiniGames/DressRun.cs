namespace ShiftJam
{
    /// <summary>A guest is seen for a moment, then dressed alike from memory (D-0492). Four slots, each with so many choices.</summary>
    public sealed class DressRun
    {
        public enum Phase { Look, Dress, Tell, Won, Lost }
        public const int Slots = 4;
        private readonly DressSettings _s;
        private readonly int[] _many;
        private readonly System.Random _dice;
        private float _clock;
        public readonly int[] Guest = new int[Slots], Mine = new int[Slots];
        public int Round { get; private set; }
        public int Lives { get; private set; }
        /// <summary>How many pieces were wrong just now.</summary>
        public int Wrong { get; private set; }
        public Phase Now { get; private set; }
        public bool Over => Now == Phase.Won || Now == Phase.Lost;

        public DressRun(DressSettings s, int[] many, int seed) { _s = s; _many = many; _dice = new System.Random(seed); Lives = s.lives; Next(); }
        /// <summary>Another guest, and something else on the doll in every slot.</summary>
        private void Next() { for (int i = 0; i < Slots; i++) { Guest[i] = _dice.Next(_many[i]); Mine[i] = (Guest[i] + 1 + _dice.Next(_many[i] - 1)) % _many[i]; } Now = Phase.Look; _clock = _s.seen[Round]; }

        /// <summary>True when something new begins.</summary>
        public bool Tick(float dt)
        {
            if (Over || Now == Phase.Dress || (_clock -= dt) > 0f) return false; if (Now == Phase.Look) { Now = Phase.Dress; return true; }
            if (Lives <= 0) { Now = Phase.Lost; return true; } if (++Round >= _s.seen.Length) { Now = Phase.Won; return true; } Next(); return true;
        }
        public void Change(int slot, int by) { if (Now == Phase.Dress) Mine[slot] = ((Mine[slot] + by) % _many[slot] + _many[slot]) % _many[slot]; }
        public void Done() { if (Now != Phase.Dress) return; Wrong = 0; for (int i = 0; i < Slots; i++) if (Mine[i] != Guest[i]) Wrong++; Lives = System.Math.Max(0, Lives - Wrong); Now = Phase.Tell; _clock = _s.tells; }
    }
}
