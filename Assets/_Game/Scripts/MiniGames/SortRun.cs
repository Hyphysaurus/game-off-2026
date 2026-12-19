using UnityEngine;

namespace ShiftJam
{
    /// <summary>Pieces of three colours on a belt, each into the box of its colour (D-0483). Boxes: 0 left, 1 near, 2 right.</summary>
    public sealed class SortRun
    {
        public const int Colours = 3, Ahead = 4;
        public enum Event { None, Right, Wrong, Late, Swap }
        private readonly SortSettings _s;
        private readonly System.Random _dice;
        private float _pause;
        private bool _swap;
        /// <summary>The colour of each box.</summary>
        public readonly int[] Box = { 0, 1, 2 };
        /// <summary>The pieces to come, the one to sort first: colour and shape.</summary>
        public readonly int[] Colour = new int[Ahead], Shape = new int[Ahead];
        public int Sorted { get; private set; }
        public int Lives { get; private set; }
        public float Left { get; private set; }
        public float Whole => Mathf.Max(_s.shortest, _s.first - _s.less * Sorted);
        public bool Waits => _pause > 0f;
        public bool Over => Lives <= 0;

        public SortRun(SortSettings s, int seed) { _s = s; _dice = new System.Random(seed); Lives = s.lives; for (int i = 0; i < Ahead; i++) Fill(i); Left = Whole + 0.6f; }
        private void Fill(int i) { Colour[i] = _dice.Next(Colours); Shape[i] = _dice.Next(3); if (i > 1 && Colour[i] == Colour[i - 1] && Colour[i] == Colour[i - 2]) Colour[i] = (Colour[i] + 1) % Colours; }
        private void Next() { for (int i = 1; i < Ahead; i++) { Colour[i - 1] = Colour[i]; Shape[i - 1] = Shape[i]; } Fill(Ahead - 1); Left = Whole; }

        /// <param name="box">The box it is sent to now, or -1.</param>
        public Event Tick(float dt, int box)
        {
            if (Over) return Event.None;
            if (_swap) { _swap = false; int a = _dice.Next(3), b = (a + 1 + _dice.Next(2)) % 3; (Box[a], Box[b]) = (Box[b], Box[a]); _pause = _s.swapSeconds; return Event.Swap; }
            if (_pause > 0f) { _pause -= dt; return Event.None; }
            if (box >= 0) { bool right = Box[box] == Colour[0]; if (right) { Sorted++; _swap = Sorted % _s.swapAfter == 0; } else Lives--; Next(); return right ? Event.Right : Event.Wrong; }
            if ((Left -= dt) > 0f) return Event.None; Lives--; Next(); return Event.Late;
        }
    }
}
