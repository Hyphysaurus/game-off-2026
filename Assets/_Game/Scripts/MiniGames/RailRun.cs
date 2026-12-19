using System.Collections.Generic;

namespace ShiftJam
{
    /// <summary>One board of the rail puzzle (D-0472), no Unity objects. Cells run from the bottom left, row by row. A piece is straight
    /// or a bend; its turn is in quarter turns to the right. Sides: 0 up, 1 right, 2 down, 3 left. The train comes in from the
    /// left at row From and has to leave on the right at row To.</summary>
    public sealed class RailRun
    {
        public const int Side = 5, Cells = Side * Side;
        public readonly bool[] Bend = new bool[Cells];
        public readonly int[] Turn = new int[Cells];
        public readonly int From, To;
        /// <summary>How the board was made: the turns that solve it, and the line's cells.</summary>
        public readonly int[] Answer = new int[Cells];
        public readonly List<int> Line = new List<int>();
        /// <summary>The cells joined to the train now, from the first on.</summary>
        public readonly List<int> Joined = new List<int>();
        public bool Done { get; private set; }

        public RailRun(int shortest, int seed)
        {
            var dice = new System.Random(seed); From = dice.Next(Side); var way = new List<int>();
            for (int tries = 0; tries < 5000; tries++)
            {
                Line.Clear(); way.Clear(); int at = From * Side, side = 3; var used = new bool[Cells];
                while (true)
                {
                    Line.Add(at); used[at] = true; if (at % Side == Side - 1 && Line.Count >= shortest && dice.Next(3) > 0) { way.Add(1); break; }
                    var open = new List<int>(); for (int d = 0; d < 4; d++) { int n = Next(at, d); if (n >= 0 && !used[n]) open.Add(d); } if (open.Count == 0) { way.Clear(); break; }
                    int go = open[dice.Next(open.Count)]; way.Add(go); side = go; at = Next(at, go);
                }
                if (way.Count == Line.Count && way.Count > 0 && Line.Count <= shortest + 4) break;
            }
            To = Line[Line.Count - 1] / Side;
            for (int i = 0; i < Cells; i++) { Bend[i] = dice.Next(5) > 1; Turn[i] = Answer[i] = dice.Next(4); }
            for (int i = 0, came = 3; i < Line.Count; i++) { int cell = Line[i], leaves = way[i]; Bend[cell] = (came + leaves) % 2 == 1; Answer[cell] = !Bend[cell] ? leaves % 2 : (came + 1) % 4 == leaves ? came : leaves; Turn[cell] = dice.Next(4); came = (leaves + 2) % 4; }
            Follow(); if (Done) { TurnOne(Line[Line.Count / 2]); }
        }

        private static int Next(int cell, int side) { int x = cell % Side + (side == 1 ? 1 : side == 3 ? -1 : 0), y = cell / Side + (side == 0 ? 1 : side == 2 ? -1 : 0); return x < 0 || y < 0 || x >= Side || y >= Side ? -1 : y * Side + x; }
        /// <summary>Where a train that comes in on this side leaves, or -1 if there is no rail.</summary>
        public int Leaves(int cell, int side) { int a = Turn[cell] % 4, b = (a + (Bend[cell] ? 1 : 2)) % 4; return side == a ? b : side == b ? a : -1; }

        public void TurnOne(int cell) { if (Done) return; Turn[cell] = (Turn[cell] + 1) % 4; Follow(); }

        private void Follow()
        {
            Joined.Clear(); Done = false; int at = From * Side, side = 3;
            while (at >= 0 && Joined.Count <= Cells) { int leaves = Leaves(at, side); if (leaves < 0) return; Joined.Add(at); if (leaves == 1 && at == To * Side + Side - 1) { Done = true; return; } at = Next(at, leaves); side = (leaves + 2) % 4; }
        }

        /// <summary>How often a piece has to be turned until it lies as in the answer.</summary>
        public int Needs(int cell) => Bend[cell] ? (Answer[cell] - Turn[cell] + 4) % 4 : (Answer[cell] - Turn[cell] + 4) % 2;
    }
}
