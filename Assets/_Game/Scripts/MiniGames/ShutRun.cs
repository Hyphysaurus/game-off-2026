namespace ShiftJam
{
    /// <summary>Shut the box (D-0497): one to nine stand up, two dice say how much of them goes down; one die once six or less are
    /// left. It ends when nothing fits.</summary>
    public sealed class ShutRun
    {
        public const int Numbers = 9;
        private readonly System.Random _dice;
        /// <summary>Down for good, and down for this roll only.</summary>
        public readonly bool[] Down = new bool[Numbers], Picked = new bool[Numbers];
        public int First { get; private set; }
        /// <summary>0 when one die was rolled.</summary>
        public int Second { get; private set; }
        public int Rolled => First + Second;
        public bool Rolls { get; private set; } = true;
        public bool Over { get; private set; }

        public ShutRun(int seed) { _dice = new System.Random(seed); }
        public int Left { get { int n = 0; for (int i = 0; i < Numbers; i++) if (!Down[i]) n += i + 1; return n; } }
        public int ToGo { get { int n = Rolled; for (int i = 0; i < Numbers; i++) if (Picked[i]) n -= i + 1; return n; } }

        public void Roll() { if (!Rolls || Over) return; bool one = Left <= 6; First = _dice.Next(6) + 1; Second = one ? 0 : _dice.Next(6) + 1; Rolls = false; Over = !Fits(Rolled, Numbers - 1); }
        private bool Fits(int sum, int from) { if (sum == 0) return true; for (int i = from; i >= 0; i--) if (!Down[i] && i + 1 <= sum && Fits(sum - i - 1, i - 1)) return true; return false; }

        /// <summary>Puts a number down for this roll, or up again. False: it is down already or too much.</summary>
        public bool Pick(int i)
        {
            if (Rolls || Over || Down[i]) return false; if (Picked[i]) { Picked[i] = false; return true; } if (i + 1 > ToGo) return false; Picked[i] = true; if (ToGo > 0) return true;
            for (int n = 0; n < Numbers; n++) { Down[n] |= Picked[n]; Picked[n] = false; } Rolls = true; Over = Left == 0; return true;
        }
    }
}
