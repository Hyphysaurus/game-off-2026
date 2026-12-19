namespace ShiftJam
{
    /// <summary>The rules of the pairs (D-0434), no Unity objects. Cards 0 and 1 are a pair, 2 and 3, and so on; At says which
    /// card lies on which place.</summary>
    public sealed class PairsRun
    {
        public readonly int[] At;
        private readonly bool[] _open, _found;
        private int _first = -1, _second = -1;
        public int Found { get; private set; }
        public int Misses { get; private set; }
        public int Pairs => At.Length / 2;
        public bool Done => Found == Pairs;
        /// <summary>Two different cards lie open and wait to be closed.</summary>
        public bool Waiting => _second >= 0;

        public PairsRun(int cards, int seed)
        {
            At = new int[cards]; _open = new bool[cards]; _found = new bool[cards];
            var dice = new System.Random(seed);
            for (int i = 0; i < cards; i++) At[i] = i;
            for (int i = cards - 1; i > 0; i--) { int j = dice.Next(i + 1); (At[i], At[j]) = (At[j], At[i]); }
        }

        public bool Open(int place) => _open[place] || _found[place];
        public bool IsFound(int place) => _found[place];

        public void Close()
        {
            if (!Waiting) return;
            _open[_first] = _open[_second] = false; _first = _second = -1;
        }

        /// <summary>Turns the card on a place: 0 nothing, 1 turned, 2 a pair, 3 a miss.</summary>
        public int Turn(int place)
        {
            if (Waiting) Close();
            if (place < 0 || place >= At.Length || Open(place)) return 0;
            _open[place] = true;
            if (_first < 0) { _first = place; return 1; }
            if (At[_first] / 2 == At[place] / 2)
            {
                _found[_first] = _found[place] = true; _open[_first] = _open[place] = false; _first = -1; Found++;
                return 2;
            }
            _second = place; Misses++;
            return 3;
        }
    }
}
