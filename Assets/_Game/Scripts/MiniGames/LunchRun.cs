using System.Collections.Generic;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Orders to stack piece by piece from the bottom up, against the clock (D-0513). Kind 0 is bread, at the bottom and on
    /// top.</summary>
    public sealed class LunchRun
    {
        public enum Event { None, Piece, Wrong, Order, Won, Lost }
        public const int Kinds = 6;
        private readonly LunchSettings _s;
        private readonly System.Random _dice;
        private float _shown;
        public readonly List<int> Order = new List<int>();
        public int Stacked { get; private set; }
        public int Done { get; private set; }
        public float Left { get; private set; }
        public bool Covered => Done >= _s.coveredFrom && _shown > _s.showsEach * Order.Count;
        public bool Won => Done >= _s.orders;
        public bool Over => Won || Left <= 0f;

        public LunchRun(LunchSettings s, int seed) { _s = s; _dice = new System.Random(seed); Left = s.seconds; Next(); }
        private void Next()
        {
            Order.Clear(); Stacked = 0; _shown = 0f; Order.Add(0); int n = Mathf.RoundToInt(Mathf.Lerp(_s.fillings.x, _s.fillings.y, Done / (float)Mathf.Max(1, _s.orders - 1))); for (int i = 0; i < n; i++) { int k; do k = _dice.Next(1, Kinds); while (k == Order[Order.Count - 1]); Order.Add(k); } Order.Add(0);
        }
        public Event Tick(float dt) { if (Over) return Event.None; Left -= dt; _shown += dt; return Left <= 0f ? Event.Lost : Event.None; }
        public Event Take(int kind)
        {
            if (Over) return Event.None; if (kind != Order[Stacked]) { Left -= _s.wrongCosts; _shown = 0f; return Left <= 0f ? Event.Lost : Event.Wrong; }   // the example is shown again
            if (++Stacked < Order.Count) return Event.Piece; Done++; if (Won) return Event.Won; Next(); return Event.Order;
        }
    }
}
