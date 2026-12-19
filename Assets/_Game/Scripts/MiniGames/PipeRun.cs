using System.Collections.Generic;

namespace ShiftJam
{
    /// <summary>A square of pipes that belong together, every piece turned at random (D-0505). The tap is in the middle; the ends are
    /// flowers. Ways: 0 up, 1 right, 2 down, 3 left.</summary>
    public sealed class PipeRun
    {
        public const int Side = 6, Cells = Side * Side, Tap = Side / 2 * Side + Side / 2;
        /// <summary>The openings of each piece before it is turned, one bit a way; and how often it is turned to the right.</summary>
        public readonly int[] Shape = new int[Cells], Turned = new int[Cells];
        public readonly bool[] Wet = new bool[Cells];
        public int Turns { get; private set; }
        public int Flowers { get; private set; }
        public int Watered { get; private set; }
        public bool Won { get; private set; }

        public PipeRun(int seed)
        {
            var dice = new System.Random(seed); var used = new bool[Cells]; var grow = new List<int> { Tap }; used[Tap] = true; var free = new List<int>(4);
            while (grow.Count > 0)
            {
                // mostly on from the newest piece, now and then from any: long arms with some branches; never more than three openings
                int at = dice.NextDouble() < 0.6 ? grow.Count - 1 : dice.Next(grow.Count), cell = grow[at]; free.Clear(); for (int w = 0; w < 4; w++) { int to = Beside(cell, w); if (to >= 0 && !used[to]) free.Add(w); }
                if (free.Count == 0 || Count(Shape[cell]) >= 3) { grow.RemoveAt(at); if (grow.Count == 0) for (int i = 0; i < Cells && grow.Count == 0; i++) if (used[i]) for (int w = 0; w < 4; w++) { int to = Beside(i, w); if (to >= 0 && !used[to]) { Join(i, w, to); used[to] = true; grow.Add(to); break; } } continue; }
                int way = free[dice.Next(free.Count)], next = Beside(cell, way); Join(cell, way, next); used[next] = true; grow.Add(next);
            }
            for (int i = 0; i < Cells; i++) if (Flower(i)) Flowers++;
            do { for (int i = 0; i < Cells; i++) Turned[i] = dice.Next(4); Flow(); } while (Won);
        }
        private void Join(int a, int way, int b) { Shape[a] |= 1 << way; Shape[b] |= 1 << (way + 2) % 4; }
        private static int Count(int bits) { int n = 0; for (; bits != 0; bits &= bits - 1) n++; return n; }
        public static int Beside(int cell, int way) { int x = cell % Side + (way == 1 ? 1 : way == 3 ? -1 : 0), y = cell / Side + (way == 0 ? 1 : way == 2 ? -1 : 0); return x < 0 || y < 0 || x >= Side || y >= Side ? -1 : y * Side + x; }
        public bool Flower(int cell) => cell != Tap && Count(Shape[cell]) == 1;
        public bool Open(int cell, int way) => (Shape[cell] >> (way - Turned[cell] + 4) % 4 & 1) != 0;

        public void Turn(int cell, int by) { if (Won) return; Turned[cell] = (Turned[cell] + by + 4) % 4; Turns++; Flow(); }
        private void Flow()
        {
            System.Array.Clear(Wet, 0, Cells); var next = new Stack<int>(); next.Push(Tap); Wet[Tap] = true; int all = 0; Watered = 0;
            while (next.Count > 0) { int at = next.Pop(); all++; if (Flower(at)) Watered++; for (int w = 0; w < 4; w++) { int to = Beside(at, w); if (to >= 0 && !Wet[to] && Open(at, w) && Open(to, (w + 2) % 4)) { Wet[to] = true; next.Push(to); } } } Won = all == Cells;
        }
    }
}
