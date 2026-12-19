using UnityEngine;

namespace ShiftJam
{
    /// <summary>One sum after the other, four answers on four pads, against the clock (D-0491). The pad that was right is never
    /// the next right one.</summary>
    public sealed class SumRun
    {
        public const int Pads = 4;
        private readonly SumSettings _s;
        private readonly System.Random _dice;
        private int _on = -1;
        public readonly int[] Answers = new int[Pads];
        public string Text { get; private set; }
        public int Right { get; private set; } = -1;
        public int Done { get; private set; }
        public float Left { get; private set; }
        public bool Won => Done >= _s.sums;
        public bool Over => Won || Left <= 0f;

        public SumRun(SumSettings s, int seed) { _s = s; _dice = new System.Random(seed); Left = s.seconds; Next(); }

        private void Next()
        {
            int a, b, is_; int kind = _dice.Next(3);
            if (kind == 2) { a = _dice.Next(2, _s.times + 1); b = _dice.Next(2, _s.times + 1); is_ = a * b; Text = a + " x " + b; }
            else { int sum = _dice.Next(8, _s.upTo + 1); a = _dice.Next(2, sum - 2); b = sum - a; if (kind == 0) { is_ = sum; Text = a + " + " + b; } else { is_ = b; Text = sum + " - " + a; } }
            int was = Right; do Right = _dice.Next(Pads); while (Right == was);
            for (int i = 0; i < Pads; i++) Answers[i] = -1; Answers[Right] = is_;
            // near misses: one or two off, ten off, or the next row of the table
            for (int i = 0; i < Pads; i++) while (Answers[i] < 0) { int[] off = { 1, 2, 10, kind == 2 ? a : 3 }; int w = is_ + off[_dice.Next(off.Length)] * (_dice.Next(2) * 2 - 1); if (w > 0 && System.Array.IndexOf(Answers, w) < 0) Answers[i] = w; }
        }
        public void Tick(float dt) { if (!Over) Left -= dt; }
        /// <summary>The pad under the toy, or -1. Only stepping onto another one counts. 1 right, -1 wrong, 0 nothing.</summary>
        public int Step(int pad) { if (Over || pad == _on) return 0; if (pad < 0) return 0; _on = pad; if (pad != Right) { Left -= _s.wrongCosts; return -1; } Done++; if (!Won) Next(); return 1; }
        /// <summary>Where it stands without that being an answer; -1 off every pad, so that the same one counts again.</summary>
        public void StandsOn(int pad) => _on = pad;
    }
}
