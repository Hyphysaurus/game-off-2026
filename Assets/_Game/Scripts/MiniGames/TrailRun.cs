using System.Collections.Generic;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>The hidden path over the tiles (D-0482). Tiles run from the lower left, row by row; the paths lead up and down in turn.</summary>
    public sealed class TrailRun
    {
        public const int W = 5, H = 7, Tiles = W * H;
        public enum Phase { Look, Cross, Off, Won, Lost }
        public enum Event { None, Step, Wrong, Go, Again, Across, Won, Lost }
        private readonly TrailSettings _s;
        private readonly System.Random _dice;
        private float _clock;
        public readonly List<int> Path = new List<int>();
        public int Round { get; private set; }
        public int Lives { get; private set; }
        /// <summary>The last tile of the path that was stepped on, counted along it; -1 none yet.</summary>
        public int Along { get; private set; }
        public int WrongTile { get; private set; } = -1;
        public Phase Now { get; private set; }
        public bool Over => Now == Phase.Won || Now == Phase.Lost;

        public TrailRun(TrailSettings s, int seed) { _s = s; _dice = new System.Random(seed); Lives = s.lives; Lay(); }

        private void Lay() { do Draw(); while (Path.Count > _s.longest); Look(); }
        private void Draw()
        {
            Path.Clear(); bool up = Round % 2 == 0; int x = _dice.Next(W), y = up ? 0 : H - 1, side = 0; Path.Add(y * W + x);
            while (y != (up ? H - 1 : 0))
            {
                // sideways now and then, never back, then on
                if (side == 0 && _dice.Next(5) < 3) side = x == 0 ? 1 : x == W - 1 ? -1 : _dice.Next(2) * 2 - 1;
                if (side != 0 && x + side >= 0 && x + side < W) { x += side; Path.Add(y * W + x); if (_dice.Next(2) == 0) continue; }
                side = 0; y += up ? 1 : -1; Path.Add(y * W + x);
            }
        }
        private void Look() { Now = Phase.Look; Along = -1; WrongTile = -1; _clock = _s.shown[Mathf.Min(Round, _s.shown.Length - 1)]; }

        /// <summary>The tile a place is on; both in tiles from the lower left corner. -1 beside them or near an edge between two.</summary>
        public int TileAt(Vector2 p) { int x = Mathf.FloorToInt(p.x), y = Mathf.FloorToInt(p.y); return x < 0 || y < 0 || x >= W || y >= H || Mathf.Abs(p.x - x - 0.5f) > _s.inner || Mathf.Abs(p.y - y - 0.5f) > _s.inner ? -1 : y * W + x; }
        public static bool Beside(Vector2 p) => p.x < 0f || p.y < 0f || p.x > W || p.y > H;

        /// <param name="ground">False in the air: jumping over a tile is not stepping on it.</param>
        public Event Tick(float dt, Vector2 toy, bool ground)
        {
            if (Over) return Event.None;
            if (Now == Phase.Look) { if ((_clock -= dt) > 0f) return Event.None; Now = Phase.Cross; return Event.Go; }
            if (Now == Phase.Off) { if (!Beside(toy)) return Event.None; Look(); return Event.Again; }
            int tile = ground ? TileAt(toy) : -1; if (tile < 0) return Event.None; int at = Path.IndexOf(tile); if (at >= 0 && at <= Along) return Event.None;
            if (at < 0 || at > Along + 2) { WrongTile = tile; Lives--; Now = Lives > 0 ? Phase.Off : Phase.Lost; return Lives > 0 ? Event.Wrong : Event.Lost; }   // one tile may be jumped over
            Along = at; if (at < Path.Count - 1) return Event.Step; Round++; if (Round >= _s.shown.Length) { Now = Phase.Won; return Event.Won; } Lay(); return Event.Across;
        }
    }
}
