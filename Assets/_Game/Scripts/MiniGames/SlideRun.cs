using System;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>The sliding picture (D-0465), no scene objects: nine places, row by row from the top left; piece 8 is the gap.</summary>
    public sealed class SlideRun
    {
        public const int Side = 3, Gap = Side * Side - 1;
        /// <summary>Which piece lies at each place.</summary>
        public readonly int[] At = new int[Side * Side];
        public int Moves { get; private set; }
        public bool Done { get { for (int i = 0; i < At.Length; i++) if (At[i] != i) return false; return true; } }

        public SlideRun() { for (int i = 0; i < At.Length; i++) At[i] = i; }

        /// <summary>Mixed by real moves, so it can always be solved.</summary>
        public void Mix(int steps, int seed)
        {
            var dice = new System.Random(seed); Vector2Int last = Vector2Int.zero; Vector2Int[] ways = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
            for (int i = 0; i < steps || Done;) { Vector2Int way = ways[dice.Next(4)]; if (way == -last || !Slide(way)) continue; last = way; i++; }
            Moves = 0;
        }

        /// <summary>The piece beside the gap moves this way (y up) into it.</summary>
        public bool Slide(Vector2Int way)
        {
            if (way.x != 0 && way.y != 0) return false; int gap = Array.IndexOf(At, Gap), column = gap % Side - way.x, row = gap / Side + way.y;
            if (way == Vector2Int.zero || column < 0 || row < 0 || column >= Side || row >= Side) return false;
            int from = row * Side + column; At[gap] = At[from]; At[from] = Gap; Moves++; return true;
        }
    }
}
