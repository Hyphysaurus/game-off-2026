namespace ShiftJam
{
    /// <summary>Twelve people, one of them is meant (D-0487). Things to ask about: 0..2 the three colours, 3 hat, 4 glasses,
    /// 5 moustache.</summary>
    public sealed class WhoRun
    {
        public const int People = 12, Things = 6, Colours = 3;
        private readonly WhoSettings _s;
        private readonly System.Random _dice;
        private int _who;
        /// <summary>Per person, one bit per thing.</summary>
        public readonly int[] Has = new int[People];
        /// <summary>Those it can still be.</summary>
        public readonly bool[] In = new bool[People];
        public int Found { get; private set; }
        public int Turns { get; private set; }
        public int Who => _who;
        public bool Won => Found >= _s.people;
        public bool Over => Won || Turns <= 0;

        public WhoRun(WhoSettings s, int seed) { _s = s; _dice = new System.Random(seed); Turns = s.turns; Line(); }

        /// <summary>A new row: four of each colour, half of them with a hat, glasses, a moustache; no two alike.</summary>
        private void Line()
        {
            do
            {
                var half = new int[Things - Colours][]; for (int t = 0; t < half.Length; t++) half[t] = Mixed(); int[] colour = Mixed();
                for (int i = 0; i < People; i++) { Has[i] = 1 << (colour[i] % Colours); for (int t = 0; t < half.Length; t++) if (half[t][i] < People / 2) Has[i] |= 1 << (Colours + t); }
            } while (Twins()); for (int i = 0; i < People; i++) In[i] = true; _who = _dice.Next(People);
        }
        private int[] Mixed() { var a = new int[People]; for (int i = 0; i < People; i++) a[i] = i; for (int i = People - 1; i > 0; i--) { int j = _dice.Next(i + 1); (a[i], a[j]) = (a[j], a[i]); } return a; }
        private bool Twins() { for (int i = 0; i < People; i++) for (int j = 0; j < i; j++) if (Has[i] == Has[j]) return true; return false; }

        public bool Ask(int thing) { bool yes = (Has[_who] >> thing & 1) == 1; if (Over) return yes; Turns--; for (int i = 0; i < People; i++) if ((Has[i] >> thing & 1) == 1 != yes) In[i] = false; return yes; }
        /// <summary>The right person ends this row; the next one stands there at once unless it was the last.</summary>
        public bool Name(int person)
        {
            if (Over) return false; if (person != _who) { In[person] = false; Turns = Turns > _s.wrongCosts ? Turns - _s.wrongCosts : 0; return false; } Turns--; Found++; if (!Over) Line(); return true;
        }
    }
}
