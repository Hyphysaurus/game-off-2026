namespace ShiftJam
{
    /// <summary>Nine balls, one of them heavier (or lighter), a pair of scales and two weighings (D-0495).</summary>
    public sealed class WeighRun
    {
        public enum Phase { Weigh, Point, Tell, Won, Lost }
        public const int Balls = 9, Room = 4;
        private readonly WeighSettings _s;
        private readonly System.Random _dice;
        private float _clock;
        /// <summary>For each ball: 0 off the scales, -1 left, 1 right.</summary>
        public readonly int[] Where = new int[Balls];
        public int Odd { get; private set; }
        public bool Heavy { get; private set; }
        public int Found { get; private set; }
        public int Used { get; private set; }
        public bool Right { get; private set; }
        public Phase Now { get; private set; }
        public bool Over => Now == Phase.Won || Now == Phase.Lost;

        public WeighRun(WeighSettings s, int seed) { _s = s; _dice = new System.Random(seed); Next(); }
        private void Next() { Odd = _dice.Next(Balls); Heavy = _dice.Next(2) == 0; Used = 0; System.Array.Clear(Where, 0, Balls); Now = Phase.Weigh; }

        public int On(int side) { int n = 0; foreach (int w in Where) if (w == side) n++; return n; }
        /// <summary>Off, left, right, off again; a full side is passed over.</summary>
        public bool Move(int ball)
        {
            if (Now != Phase.Weigh) return false; int to = Where[ball];
            do to = to == 0 ? -1 : to == -1 ? 1 : 0; while (to != 0 && On(to) >= Room && to != Where[ball]); if (to == Where[ball]) return false; Where[ball] = to; return true;
        }
        public bool CanWeigh => Now == Phase.Weigh && On(-1) > 0 && On(1) > 0;
        /// <summary>-1 the left side goes down, 1 the right, 0 level.</summary>
        public int Weigh()
        {
            int left = 0, right = 0; for (int i = 0; i < Balls; i++) { int w = i == Odd ? Heavy ? 11 : 9 : 10; if (Where[i] < 0) left += w; else if (Where[i] > 0) right += w; }
            if (++Used >= _s.weighings) Now = Phase.Point; return left > right ? -1 : right > left ? 1 : 0;
        }
        public void Point(int ball) { if (Now != Phase.Point) return; Right = ball == Odd; if (Right) Found++; Now = Phase.Tell; _clock = _s.tells; }
        /// <summary>True when something new begins.</summary>
        public bool Tick(float dt) { if (Now != Phase.Tell || (_clock -= dt) > 0f) return false; if (!Right) Now = Phase.Lost; else if (Found >= _s.sets) Now = Phase.Won; else Next(); return true; }
    }
}
