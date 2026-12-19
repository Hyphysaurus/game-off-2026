using UnityEngine;

namespace ShiftJam
{
    /// <summary>Times given in words, set on a clock with hands, against the clock (D-0486). A time is counted in steps of five
    /// minutes from twelve, 0 to 143.</summary>
    public sealed class TimeRun
    {
        public const int Hour = 12, Round = 144;
        private readonly TimeSettings _s;
        private readonly System.Random _dice;
        public int Shown { get; private set; }
        public int Wanted { get; private set; }
        public int Done { get; private set; }
        public float Left { get; private set; }
        public bool Won => Done >= _s.times;
        public bool Over => Won || Left <= 0f;

        public TimeRun(TimeSettings s, int seed, int shown) { _s = s; _dice = new System.Random(seed); Left = s.seconds; Shown = shown; Next(); }
        /// <summary>Never near the time shown: at least an hour and ten minutes off, on the shorter way.</summary>
        private void Next() { do Wanted = _dice.Next(Round); while (Off(Wanted) < 14 || Wanted % Hour == Shown % Hour); }
        private int Off(int to) { int d = Mathf.Abs(to - Shown) % Round; return Mathf.Min(d, Round - d); }
        public void Turn(int steps) { if (!Over) Shown = ((Shown + steps) % Round + Round) % Round; }
        public void Tick(float dt) { if (!Over) Left -= dt; }
        public bool Set() { if (Over) return false; if (Shown != Wanted) { Left -= _s.wrongCosts; return false; } Done++; if (!Won) Next(); return true; }
        public static string Say(TimeSettings s, int time) => string.Format(s.minutes[time % Hour], s.hours[time / Hour], s.hours[(time / Hour + 1) % 12]);
    }
}
