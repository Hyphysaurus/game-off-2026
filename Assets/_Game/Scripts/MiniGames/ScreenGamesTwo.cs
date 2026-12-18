using UnityEngine;

namespace ShiftJam
{
    /// <summary>Across the road and over the river on the logs, hop by hop (D-0429).</summary>
    public sealed class RoadGame : ScreenGame
    {
        private const int Lane = 9, Rows = 12, Hop = 8, Bottom = Top + (Rows - 1) * Lane;
        private static readonly string[] Frog = { "#..##..#", "#.####.#", ".######.", ".#.##.#.", ".######.", "#.####.#", "#......#" };
        // rows counted from the bottom: 1 to 5 road, 7 to 10 river; speed, length and gap of what moves there
        private static readonly int[] Speed = { 0, 22, -30, 18, -38, 26, 0, 16, -22, 28, -18, 0 }, Long = { 0, 12, 10, 20, 10, 14, 0, 34, 26, 40, 30, 0 }, Gap = { 0, 42, 46, 48, 56, 44, 0, 30, 30, 34, 28, 0 };
        private static readonly Color32[] Cars = { PixelScreen.Rose, PixelScreen.Gold, PixelScreen.Sky, PixelScreen.Lilac, PixelScreen.Amber };
        private static readonly Color32 River = new Color32(22, 54, 110, 255), Log = new Color32(170, 110, 62, 255), Grass = new Color32(24, 78, 52, 255);
        private float _x, _wait, _clock, _dead;
        private int _row, _best, _level;

        public RoadGame(int seed) : base(seed) { }
        public override string Id => "road";
        public override string Title => "ROAD HOP";
        public override string Hint => "W/A/S/D HOP";
        public override int Target => 320;
        public override void Start() { Score = 0; Lives = 3; Over = false; _level = 0; _clock = (float)Dice.NextDouble() * 20f; Home(); }
        private void Home() { _x = PixelScreen.Width / 2 - 4; _row = 0; _best = 0; _wait = 0.15f; _dead = 0f; }

        private float Pace(int row) => Speed[row] * (1f + _level * 0.18f);
        /// <summary>Where thing i of a row starts; they come round again off the screen.</summary>
        private float Thing(int row, int i, out bool there, float later = 0f)
        {
            float lap = Long[row] + Gap[row]; int n = Mathf.CeilToInt((PixelScreen.Width + lap) / lap) + 1;
            there = i < n;
            return Mathf.Repeat(i * lap + (_clock + later) * Pace(row), n * lap) - lap;
        }
        private bool On(int row, float a, float b, float later = 0f)
        {
            for (int i = 0; ; i++) { float x = Thing(row, i, out bool there, later); if (!there) return false; if (b > x && a < x + Long[row]) return true; }
        }

        protected override void Step(float dt, ScreenKeys k)
        {
            _clock += dt;
            if (_dead > 0f) { _dead -= dt; if (_dead <= 0f) { if (Lives <= 0) Over = true; else Home(); } return; }
            _wait -= dt;
            if (_wait <= 0f && k.Move.magnitude > 0.5f)
            {
                _wait = 0.17f;
                if (Mathf.Abs(k.Move.y) >= Mathf.Abs(k.Move.x)) _row = Mathf.Clamp(_row + (k.Move.y > 0f ? 1 : -1), 0, Rows - 1);
                else _x = Mathf.Clamp(_x + (k.Move.x > 0f ? Hop : -Hop), 0f, PixelScreen.Width - Hop);
                Say(Blip.Hit);
                if (_row > _best) { _best = _row; Score += 10; }
                if (_row == Rows - 1) { Score += 50; _level++; Say(Blip.Win); Home(); return; }
            }
            if (_row >= 7 && _row <= 10)
            {
                _x += Pace(_row) * dt;
                if (!On(_row, _x + 3f, _x + 5f) || _x < -6f || _x > PixelScreen.Width - 2f) Die();
            }
            else if (_row >= 1 && _row <= 5 && On(_row, _x + 1f, _x + 7f)) Die();
        }
        private void Die() { Lives--; _dead = 0.8f; Say(Blip.Lose); }

        protected override void Picture(PixelScreen s)
        {
            for (int r = 0; r < Rows; r++)
            {
                int y = Bottom - r * Lane;
                if (r == 0 || r == 6 || r == Rows - 1) { s.Box(0, y, PixelScreen.Width, Lane, Grass); continue; }
                bool river = r >= 7;
                if (river) s.Box(0, y, PixelScreen.Width, Lane, River);
                else if (r < 5) for (int x = 2; x < PixelScreen.Width; x += 12) s.Box(x, y, 5, 1, PixelScreen.Dim);
                for (int i = 0; ; i++)
                {
                    int x = Mathf.RoundToInt(Thing(r, i, out bool there)); if (!there) break;
                    s.Box(x, y + 1, Long[r], Lane - 2, river ? Log : Cars[r - 1]);
                    if (!river) s.Box(x + (Speed[r] > 0 ? Long[r] - 4 : 2), y + 2, 2, Lane - 4, PixelScreen.Night);
                }
            }
            if (_dead <= 0f || (int)(_dead * 12f) % 2 == 0) s.Sprite(Frog, Mathf.RoundToInt(_x), Bottom - _row * Lane + 1, _dead > 0f ? PixelScreen.Rose : PixelScreen.Mint);
        }

        private struct Spot { public int Row; public float X; public int First; }
        private static readonly Vector2[] Ways = { Vector2.up, Vector2.zero, Vector2.left, Vector2.right, Vector2.down };

        /// <summary>For the robot: can one stand here from now for one hop's time? A log carries x along.</summary>
        private bool Safe(int row, ref float x, float from, float seconds)
        {
            for (int i = 0; i <= 4; i++)
            {
                float at = from + seconds * i / 4f;
                if (row >= 7 && row <= 10)
                {
                    if (i > 0) x += Pace(row) * seconds / 4f;
                    if (!On(row, x + 2f, x + 3f, at) || !On(row, x + 5f, x + 6f, at) || x < -4f || x > PixelScreen.Width - 4f) return false;
                }
                else if (row >= 1 && row <= 5 && On(row, x - 1f, x + 9f, at)) return false;
            }
            return true;
        }

        /// <summary>For the robot: looks fourteen hops ahead for a safe way and takes the one that gets furthest.</summary>
        public override ScreenKeys Robot(float time)
        {
            if (_dead > 0f || _wait > 1f / 60f) return default;
            const float Beat = 0.2f;
            var now = new System.Collections.Generic.List<Spot> { new Spot { Row = _row, X = _x, First = -1 } };
            var seen = new System.Collections.Generic.HashSet<int>();
            int way = 1, far = -1;
            for (int depth = 0; depth < 14 && now.Count > 0; depth++)
            {
                var next = new System.Collections.Generic.List<Spot>(); seen.Clear();
                far = -1;   // only a way that is still alive this far ahead counts
                foreach (Spot s in now)
                    for (int w = 0; w < Ways.Length; w++)
                    {
                        var n = new Spot { Row = s.Row + (int)Ways[w].y, X = Mathf.Clamp(s.X + Ways[w].x * Hop, s.Row >= 7 && s.Row <= 10 ? -4f : 0f, PixelScreen.Width - Hop), First = s.First < 0 ? w : s.First };
                        if (n.Row < 0) continue;
                        if (n.Row >= Rows - 1) return new ScreenKeys { Move = Ways[n.First] };
                        if (!Safe(n.Row, ref n.X, depth * Beat, Beat) || !seen.Add(n.Row * 1000 + Mathf.RoundToInt(n.X) + 10)) continue;
                        next.Add(n);
                        if (n.Row > far) { far = n.Row; way = n.First; }
                    }
                now = next;
            }
            return new ScreenKeys { Move = Ways[way] };
        }
    }

    /// <summary>Falling blocks; full rows go (D-0429).</summary>
    public sealed class FallGame : ScreenGame
    {
        private const int W = 10, H = 18, Cell = 6, Left = (PixelScreen.Width - W * Cell) / 2, Up = Top + 1;
        private static readonly Color32[] Paint = { PixelScreen.Sky, PixelScreen.Gold, PixelScreen.Lilac, PixelScreen.Mint, PixelScreen.Rose, PixelScreen.Amber, PixelScreen.Ink };
        private static readonly Vector2Int[][] Shapes =
        {
            new[] { new Vector2Int(-1, 0), new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(2, 0) }, new[] { new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(0, 1), new Vector2Int(1, 1) },
            new[] { new Vector2Int(-1, 0), new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(0, 1) }, new[] { new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(-1, 1), new Vector2Int(0, 1) },
            new[] { new Vector2Int(-1, 0), new Vector2Int(0, 0), new Vector2Int(0, 1), new Vector2Int(1, 1) }, new[] { new Vector2Int(-1, 0), new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(-1, 1) },
            new[] { new Vector2Int(-1, 0), new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(1, 1) },
        };
        private readonly int[] _well = new int[W * H];   // 0 empty, else colour + 1
        private int _kind, _next, _turn, _x, _y, _rows, _held, _aimTurn, _aimX;
        private float _fall, _repeat;
        private bool _wasTurn;

        public FallGame(int seed) : base(seed) { }
        public override string Id => "fall";
        public override string Title => "BLOCK FALL";
        public override string Hint => "A/D MOVE  S DROP  SPACE TURN";
        public override int Target => 300;

        public override void Start()
        {
            Score = 0; Lives = 0; Over = false; _rows = 0; _held = 0; _wasTurn = false;
            System.Array.Clear(_well, 0, _well.Length);
            _next = Dice.Next(7); New();
        }

        private static Vector2Int Turned(int kind, int i, int turn)
        {
            Vector2Int c = Shapes[kind][i];
            if (kind != 1) for (int k = 0; k < (turn & 3); k++) c = new Vector2Int(-c.y, c.x);
            return c;
        }
        private bool Fits(int kind, int turn, int x, int y)
        {
            for (int i = 0; i < 4; i++)
            {
                Vector2Int c = Turned(kind, i, turn); int cx = x + c.x, cy = y + c.y;
                if (cx < 0 || cx >= W || cy >= H || (cy >= 0 && _well[cy * W + cx] != 0)) return false;
            }
            return true;
        }
        private void New()
        {
            _kind = _next; _next = Dice.Next(7); _turn = 0; _x = W / 2 - 1; _y = 0; _fall = 0f;
            if (!Fits(_kind, 0, _x, _y)) { Over = true; Say(Blip.Lose); return; }
            Plan();
        }

        protected override void Step(float dt, ScreenKeys k)
        {
            bool turn = k.FireDown || (k.Move.y > 0.6f && !_wasTurn);
            _wasTurn = k.Move.y > 0.6f;
            if (turn)
                foreach (int kick in new[] { 0, 1, -1, 2, -2 })
                    if (Fits(_kind, _turn + 1, _x + kick, _y)) { _turn = (_turn + 1) & 3; _x += kick; Say(Blip.Hit); break; }
            int way = k.Move.x > 0.5f ? 1 : k.Move.x < -0.5f ? -1 : 0;
            _repeat -= dt;
            if (way != 0 && (way != _held || _repeat <= 0f)) { _repeat = way != _held ? 0.2f : 0.06f; if (Fits(_kind, _turn, _x + way, _y)) _x += way; }
            _held = way;
            _fall += dt * (k.Move.y < -0.5f ? 22f : 1.6f + _rows * 0.12f);
            if (_fall < 1f) return;
            _fall = 0f;
            if (Fits(_kind, _turn, _x, _y + 1)) { _y++; return; }
            for (int i = 0; i < 4; i++) { Vector2Int c = Turned(_kind, i, _turn); if (_y + c.y >= 0) _well[(_y + c.y) * W + _x + c.x] = _kind + 1; }
            int full = 0;
            for (int y = H - 1; y >= 0; y--)
            {
                bool all = true; for (int x = 0; x < W; x++) all &= _well[y * W + x] != 0;
                if (!all) continue;
                full++;
                for (int up = y; up > 0; up--) System.Array.Copy(_well, (up - 1) * W, _well, up * W, W);
                System.Array.Clear(_well, 0, W);
                y++;
            }
            if (full > 0) { _rows += full; Score += full * full * 10 + 10; Say(full >= 3 ? Blip.Win : Blip.Score); } else Say(Blip.Bonk);
            New();
        }

        protected override void Picture(PixelScreen s)
        {
            s.Frame(Left - 1, Up - 1, W * Cell + 2, H * Cell + 2, PixelScreen.Dim);
            for (int i = 0; i < _well.Length; i++) if (_well[i] != 0) Square(s, i % W, i / W, Paint[_well[i] - 1]);
            int low = _y; while (Fits(_kind, _turn, _x, low + 1)) low++;
            for (int i = 0; i < 4 && !Over; i++)
            {
                Vector2Int c = Turned(_kind, i, _turn);
                if (low + c.y >= 0) s.Frame(Left + (_x + c.x) * Cell, Up + (low + c.y) * Cell, Cell - 1, Cell - 1, PixelScreen.Dim);
            }
            for (int i = 0; i < 4; i++) { Vector2Int c = Turned(_kind, i, _turn); if (_y + c.y >= 0) Square(s, _x + c.x, _y + c.y, Paint[_kind]); }
            s.Text("NEXT", 122, 22, PixelScreen.Dim);
            for (int i = 0; i < 4; i++) { Vector2Int c = Shapes[_next][i]; s.Box(127 + c.x * Cell, 34 + c.y * Cell, Cell - 1, Cell - 1, Paint[_next]); }
            s.Text("ROWS", 14, 22, PixelScreen.Dim); s.Text(_rows.ToString(), 14, 30, PixelScreen.Ink);
        }
        private static void Square(PixelScreen s, int x, int y, Color32 c) => s.Box(Left + x * Cell, Up + y * Cell, Cell - 1, Cell - 1, c);

        /// <summary>For the robot: the turn and column that leave the fewest holes and the lowest stack.</summary>
        private void Plan()
        {
            float best = float.MaxValue;
            for (int t = 0; t < 4; t++)
                for (int x = -1; x <= W; x++)
                {
                    if (!Fits(_kind, t, x, 0)) continue;
                    int y = 0; while (Fits(_kind, t, x, y + 1)) y++;
                    float cost = 0f;
                    for (int i = 0; i < 4; i++)
                    {
                        Vector2Int c = Turned(_kind, i, t); int cx = x + c.x, cy = y + c.y;
                        cost += H - cy;
                        for (int d = Mathf.Max(0, cy + 1); d < H && _well[d * W + cx] == 0; d++)
                        {
                            bool own = false; for (int j = 0; j < 4; j++) { Vector2Int o = Turned(_kind, j, t); own |= x + o.x == cx && y + o.y == d; }
                            if (own) break;
                            cost += 6f;
                        }
                    }
                    if (cost < best) { best = cost; _aimTurn = t; _aimX = x; }
                }
        }

        public override ScreenKeys Robot(float time)
        {
            var k = new ScreenKeys();
            if (_turn != _aimTurn && _kind != 1) k.FireDown = k.Fire = (int)(time * 60f) % 4 == 0;
            else if (_x != _aimX) k.Move.x = (int)(time * 60f) % 2 == 0 ? 0f : Mathf.Sign(_aimX - _x);
            else k.Move.y = -1f;
            return k;
        }
    }
}
