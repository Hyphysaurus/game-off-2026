using System.Collections.Generic;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Six-sided cells, two sides, one stone a turn (D-0516): 1 joins left and right and begins, 2 joins near and far. One of
    /// them always gets across. Cells are row * 7 + column; row 0 is near, each row stands half a cell further to the right.</summary>
    public sealed class HexRun
    {
        public const int Side = 7, Cells = Side * Side;
        private static readonly Vector2Int[] Round = { new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1), new Vector2Int(1, -1), new Vector2Int(-1, 1) };
        private static readonly int[][] Near = Build();
        public readonly int[] Is = new int[Cells];
        public int Turn { get; private set; } = 1;
        public int Stones { get; private set; }
        public int Winner { get; private set; }
        private readonly int[] _far = new int[Cells];
        private readonly LinkedList<int> _queue = new LinkedList<int>();

        private static int[][] Build() { var all = new int[Cells][]; for (int i = 0; i < Cells; i++) { var n = new List<int>(); foreach (Vector2Int d in Round) { int x = i % Side + d.x, y = i / Side + d.y; if (x >= 0 && y >= 0 && x < Side && y < Side) n.Add(y * Side + x); } all[i] = n.ToArray(); } return all; }
        public static Vector3 At(int cell, float wide) => new Vector3((cell % Side + cell / Side * 0.5f - (Side - 1) * 0.75f) * wide, 0f, (cell / Side - (Side - 1) * 0.5f) * wide * 0.866f);

        public bool Put(int cell) { if (Winner != 0 || Is[cell] != 0) return false; Is[cell] = Turn; Stones++; if (Way(Turn) == 0) Winner = Turn; Turn = 3 - Turn; return true; }

        /// <summary>How many stones this side still needs to get across if the other one stood still.</summary>
        public int Way(int who)
        {
            for (int i = 0; i < Cells; i++) _far[i] = int.MaxValue; _queue.Clear(); for (int i = 0; i < Side; i++) { int c = who == 1 ? i * Side : i; if (Is[c] == 3 - who) continue; _far[c] = Is[c] == who ? 0 : 1; if (_far[c] == 0) _queue.AddFirst(c); else _queue.AddLast(c); }
            while (_queue.Count > 0) { int c = _queue.First.Value; _queue.RemoveFirst(); foreach (int n in Near[c]) { if (Is[n] == 3 - who) continue; int d = _far[c] + (Is[n] == who ? 0 : 1); if (d >= _far[n]) continue; _far[n] = d; if (Is[n] == who) _queue.AddFirst(n); else _queue.AddLast(n); } }
            int best = Cells; for (int i = 0; i < Side; i++) best = Mathf.Min(best, _far[who == 1 ? i * Side + Side - 1 : (Side - 1) * Side + i]); return best;
        }

        /// <summary>The cell after which this side is best off against the other's best answer; misjudged by up to so many steps.</summary>
        public int Think(float mistakes, System.Random dice)
        {
            int me = Turn, you = 3 - me, best = -1; float most = float.MinValue;
            for (int c = 0; c < Cells; c++)
            {
                if (Is[c] != 0) continue; Is[c] = me; float good; if (Way(me) == 0) good = 1000f; else { good = float.MaxValue; for (int a = 0; a < Cells; a++) { if (Is[a] != 0) continue; Is[a] = you; int mine = Way(me), yours = Way(you); Is[a] = 0; float g = yours == 0 ? -500f : yours - mine; if (g < good) good = g; } }
                Is[c] = 0; float x = c % Side - 3, y = c / Side - 3; good += (float)dice.NextDouble() * mistakes - (x * x + y * y + x * y) * 0.02f; if (good > most) { most = good; best = c; }
            }
            return best;
        }
    }
}
