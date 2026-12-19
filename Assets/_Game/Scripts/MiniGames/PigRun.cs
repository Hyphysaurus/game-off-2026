namespace ShiftJam
{
    /// <summary>One die, two sides (D-0485): roll as often as you like, the points add up, a one loses them and the turn; whoever keeps
    /// enough first wins. Side 0 is the player.</summary>
    public sealed class PigRun
    {
        private readonly PigSettings _s;
        private readonly System.Random _dice;
        private int _hold;
        public readonly int[] Points = new int[2];
        public int Turn { get; private set; }
        public int Pot { get; private set; }
        public int Face { get; private set; } = 6;
        public int Winner { get; private set; } = -1;
        public bool Over => Winner >= 0;

        public PigRun(PigSettings s, int seed) { _s = s; _dice = new System.Random(seed); Plan(); }
        private void Plan() => _hold = _s.holds + _dice.Next(-3, 4);

        /// <summary>The face that comes up; a one ends the turn.</summary>
        public int Roll() { if (Over) return Face; Face = _dice.Next(1, 7); if (Face == 1) Next(); else Pot += Face; return Face; }
        public void Keep() { if (Over || Pot == 0) return; Points[Turn] += Pot; if (Points[Turn] >= _s.goal) { Winner = Turn; Pot = 0; } else Next(); }
        private void Next() { Pot = 0; Turn = 1 - Turn; Plan(); }

        /// <summary>The computer keeps its points at about the same sum, sooner when they are enough to win, later when it is far behind.</summary>
        public bool Keeps(int side) => Points[side] + Pot >= _s.goal || (Points[1 - side] < _s.goal - 8 ? Pot >= _hold : Pot >= _hold + 8);
    }
}
