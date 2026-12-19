using System.Collections.Generic;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Tiles in three layers; two alike that are free go away (D-0531). Every deal can be cleared: it is dealt by taking pairs
    /// away backwards.</summary>
    public sealed class TwinRun
    {
        public enum Event { None, Take, Drop, Pair, Blocked, Dealt, Won, Lost }
        /// <summary>Tiles across and down in each layer, the lowest first; each lies in the middle of the one under it.</summary>
        public static readonly Vector2Int[] Layers = { new Vector2Int(8, 4), new Vector2Int(6, 2), new Vector2Int(2, 2) };
        public const int Tiles = 48, Kinds = 12;
        private readonly TwinSettings _s;
        private readonly System.Random _dice;
        private static readonly Vector3Int[] Places = Make();
        private static readonly Dictionary<Vector3Int, int> Index = Look();
        public readonly int[] Kind = new int[Tiles];
        public readonly bool[] Gone = new bool[Tiles];
        public int Left { get; private set; } = Tiles;
        public int Deals { get; private set; }
        public int Held { get; private set; } = -1;
        public bool Won => Left == 0;
        public bool Over { get; private set; }

        public TwinRun(TwinSettings s, int seed) { _s = s; _dice = new System.Random(seed); Deals = s.deals; var kinds = new List<int>(); for (int i = 0; i < Tiles / 2; i++) kinds.Add(i % Kinds); while (!Deal(kinds)) { } }

        private static Vector3Int[] Make() { var all = new List<Vector3Int>(); for (int z = 0; z < Layers.Length; z++) { Vector2Int n = Layers[z], off = (Layers[0] - n) / 2; for (int y = 0; y < n.y; y++) for (int x = 0; x < n.x; x++) all.Add(new Vector3Int(x + off.x, y + off.y, z)); } return all.ToArray(); }
        private static Dictionary<Vector3Int, int> Look() { var d = new Dictionary<Vector3Int, int>(); for (int i = 0; i < Places.Length; i++) d[Places[i]] = i; return d; }
        /// <summary>x across, y away, z the layer.</summary>
        public static Vector3Int Place(int i) => Places[i];
        public static int TileAt(Vector3Int p) => Index.TryGetValue(p, out int i) ? i : -1;
        private static bool There(Vector3Int p, bool[] gone) => Index.TryGetValue(p, out int i) && !gone[i];
        public static bool Free(int i, bool[] gone) { Vector3Int p = Places[i]; return !gone[i] && !There(p + new Vector3Int(0, 0, 1), gone) && (!There(p + Vector3Int.left, gone) || !There(p + Vector3Int.right, gone)); }
        public bool Free(int i) => Free(i, Gone);

        private bool Deal(List<int> pairs)
        {
            for (int again = 0; again < 60; again++)
            {
                for (int i = pairs.Count - 1; i > 0; i--) { int k = _dice.Next(i + 1); (pairs[i], pairs[k]) = (pairs[k], pairs[i]); }
                var gone = (bool[])Gone.Clone(); int n = 0; var free = new List<int>(); for (; n < pairs.Count; n++) { free.Clear(); for (int i = 0; i < Tiles; i++) if (Free(i, gone)) free.Add(i); if (free.Count < 2) break; int a = free[_dice.Next(free.Count)], b; do b = free[_dice.Next(free.Count)]; while (b == a); Kind[a] = Kind[b] = pairs[n]; gone[a] = gone[b] = true; } if (n == pairs.Count) return true;
            }
            return false;
        }
        public bool Fits() { for (int a = 0; a < Tiles; a++) if (Free(a)) for (int b = a + 1; b < Tiles; b++) if (Kind[a] == Kind[b] && Free(b)) return true; return false; }

        public Event Choose(int i)
        {
            if (Over || i < 0 || Gone[i]) return Event.None; if (!Free(i)) return Event.Blocked; if (Held == i) { Held = -1; return Event.Drop; } if (Held < 0 || Kind[Held] != Kind[i]) { Held = i; return Event.Take; }
            Gone[Held] = Gone[i] = true; Held = -1; Left -= 2; if (Left == 0) { Over = true; return Event.Won; } if (Fits()) return Event.Pair;
            if (Deals > 0) { Deals--; var count = new int[Kinds]; var pairs = new List<int>(); for (int t = 0; t < Tiles; t++) if (!Gone[t] && ++count[Kind[t]] % 2 == 0) pairs.Add(Kind[t]); if (Deal(pairs)) return Event.Dealt; } Over = true; return Event.Lost;
        }
    }
}
