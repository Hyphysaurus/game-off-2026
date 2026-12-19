using System.Collections.Generic;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>One board of ice (D-0504): whatever is pushed slides until a block or the edge stops it, or it falls into the hole.</summary>
    public sealed class IceRun
    {
        public static readonly Vector2Int[] Ways = { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };
        private readonly HashSet<Vector2Int> _blocks = new HashSet<Vector2Int>();
        public int Across { get; }
        public int Deep { get; }
        public Vector2Int Start { get; }
        public Vector2Int Hole { get; }
        public Vector2Int At { get; private set; }
        public int Slides { get; private set; }
        public bool Done => At == Hole;
        public IEnumerable<Vector2Int> Blocks => _blocks;

        public IceRun(string board)
        {
            string[] rows = board.Split('/'); Deep = rows.Length; Across = rows[0].Length;
            for (int r = 0; r < Deep; r++) for (int x = 0; x < rows[r].Length; x++) { var at = new Vector2Int(x, Deep - 1 - r); switch (rows[r][x]) { case '#': _blocks.Add(at); break; case 'P': Start = at; break; case 'G': Hole = at; break; } }
            At = Start;
        }

        public Vector2Int Ends(Vector2Int from, Vector2Int way) { while (true) { Vector2Int to = from + way; if (to.x < 0 || to.y < 0 || to.x >= Across || to.y >= Deep || _blocks.Contains(to)) return from; from = to; if (from == Hole) return from; } }
        /// <summary>False: there is something right beside it that way.</summary>
        public bool Slide(Vector2Int way) { if (Done) return false; Vector2Int to = Ends(At, way); if (to == At) return false; At = to; Slides++; return true; }
        public void Again() { At = Start; Slides = 0; }

        /// <summary>The fewest slides into the hole from the start, or -1.</summary>
        public int Fewest()
        {
            var seen = new Dictionary<Vector2Int, int> { { Start, 0 } }; var next = new Queue<Vector2Int>(); next.Enqueue(Start);
            while (next.Count > 0) { Vector2Int at = next.Dequeue(); if (at == Hole) return seen[at]; foreach (Vector2Int w in Ways) { Vector2Int to = Ends(at, w); if (!seen.ContainsKey(to)) { seen[to] = seen[at] + 1; next.Enqueue(to); } } } return -1;
        }
    }
}
