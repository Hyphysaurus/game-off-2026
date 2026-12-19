using UnityEngine;

namespace ShiftJam
{
    /// <summary>Two trays of twelve things that differ in some places, against the clock (D-0523). Places are row * 4 + column, row 0
    /// near; a thing is its kind, -1 is nothing.</summary>
    public sealed class SpotRun
    {
        public enum Event { None, Found, Wrong, Round, Won, Lost }
        public const int Across = 4, Down = 3, Places = Across * Down, Each = 2;
        private readonly SpotSettings _s;
        private readonly System.Random _dice;
        private readonly int _kinds;
        public readonly int[] Left = new int[Places], Right = new int[Places];
        public readonly bool[] Found = new bool[Places];
        public int Round { get; private set; }
        public int ToFind { get; private set; }
        public float Seconds { get; private set; }
        public bool Won => Round >= _s.rounds.Length;
        public bool Over => Won || Seconds <= 0f;

        public SpotRun(SpotSettings s, int kinds, int seed) { _s = s; _kinds = kinds; _dice = new System.Random(seed); Seconds = s.seconds; Deal(); }
        private void Deal()
        {
            var used = new int[_kinds]; for (int i = 0; i < Places; i++) { int k; do k = _dice.Next(_kinds); while (used[k] >= Each); used[k]++; Left[i] = Right[i] = k; Found[i] = false; }
            ToFind = Mathf.Min(_s.rounds[Round], Places); bool none = false; for (int n = 0; n < ToFind; n++) { int at; do at = _dice.Next(Places); while (Right[at] != Left[at]); int k; if (!none && _dice.Next(4) == 0) { k = -1; none = true; } else { do k = _dice.Next(_kinds); while (k == Left[at] || used[k] > Each); used[k]++; } Right[at] = k; }
        }
        public Event Tick(float dt) { if (Over) return Event.None; Seconds -= dt; return Seconds <= 0f ? Event.Lost : Event.None; }
        public Event Choose(int at)
        {
            if (Over || Found[at]) return Event.None; if (Right[at] == Left[at]) { Seconds -= _s.wrongCosts; return Seconds <= 0f ? Event.Lost : Event.Wrong; }
            Found[at] = true; if (--ToFind > 0) return Event.Found; Round++; if (Won) return Event.Won; Deal(); return Event.Round;
        }
    }
}
