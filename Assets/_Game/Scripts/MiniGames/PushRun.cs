using System.Collections.Generic;

namespace ShiftJam
{
    /// <summary>One board of boxes (D-0460), no scene objects. Squares are counted row by row from the way in.</summary>
    public sealed class PushRun
    {
        public readonly int Across, Deep, Door = -1;
        public readonly bool[] Wall, Mark;
        public readonly List<int> Boxes = new List<int>();
        public int Pushes { get; private set; }

        public PushRun(string board)
        {
            string[] rows = board.Replace("\r", "").Split('\n'); Deep = rows.Length; Across = rows[0].Length; Wall = new bool[Across * Deep]; Mark = new bool[Across * Deep];
            for (int y = 0; y < Deep; y++) for (int x = 0; x < Across; x++)
            {
                char c = x < rows[Deep - 1 - y].Length ? rows[Deep - 1 - y][x] : '#'; int i = y * Across + x;
                Wall[i] = c == '#'; Mark[i] = c == '.' || c == '*'; if (c == '$' || c == '*') Boxes.Add(i); if (c == '_') Door = i;
            }
        }
        public int On { get { int n = 0; foreach (int b in Boxes) if (Mark[b]) n++; return n; } }
        public bool Done => On == Boxes.Count;

        /// <summary>The square next to this one, or -1 off the board.</summary>
        public int Next(int i, int dx, int dy) { int x = i % Across + dx, y = i / Across + dy; return x < 0 || y < 0 || x >= Across || y >= Deep ? -1 : y * Across + x; }

        /// <summary>Which box would go when pushed from here, or -1; <paramref name="to"/> is where it goes.</summary>
        public int Pushable(int from, int dx, int dy, out int to)
        {
            to = -1; if (from < 0) return -1; int at = Next(from, dx, dy); if (at < 0) return -1; int box = Boxes.IndexOf(at); if (box < 0) return -1;
            to = Next(at, dx, dy); return to < 0 || to == Door || Wall[to] || Boxes.Contains(to) ? -1 : box;
        }
        public void Push(int box, int to) { Boxes[box] = to; Pushes++; }
    }
}
