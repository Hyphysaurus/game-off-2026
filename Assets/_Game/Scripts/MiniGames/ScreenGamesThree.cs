using System.Collections.Generic;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Eat every crumb in the maze; three chasers, and four sweets that turn the chase round for a while (D-0440).</summary>
    public sealed class CrumbGame : ScreenGame
    {
        private const int W = 19, H = 13, Cell = 8, Left = (PixelScreen.Width - W * Cell) / 2, Up = Top + 2, Chasers = 3;
        private static readonly string[] Maze =
        {
            "###################", "#o.......#.......o#", "#.##.###.#.###.##.#", "#.................#", "#.##.#.#####.#.##.#", "#....#...#...#....#",
            "####.###.#.###.####", "#....#.......#....#", "#.##.#.##.##.#.##.#", "#..#.....P.....#..#", "##.#.#.#####.#.#.##", "#o...#.......#...o#", "###################",
        };
        private static readonly string[] Mouse = { ".##.##.", ".##.##.", "..###..", ".#.#.#.", ".#####.", "..###..", "...#..." };
        private static readonly string[] Chaser = { "..###..", ".#####.", "#.#.#.#", "#######", "#######", "#######", "#.#.#.#" };
        private static readonly Color32 Wall = new Color32(38, 76, 120, 255);
        private static readonly Color32[] Paint = { PixelScreen.Rose, PixelScreen.Amber, PixelScreen.Lilac };
        private static readonly Vector2Int[] Ways = { Vector2Int.up, Vector2Int.left, Vector2Int.down, Vector2Int.right };   // y is down the screen here

        private struct Walker { public Vector2Int At, Way; public float Gone, Away; }
        private readonly int[] _food = new int[W * H];   // 0 nothing, 1 crumb, 2 sweet
        private readonly Walker[] _chasers = new Walker[Chasers];
        private Walker _me;
        private Vector2Int _wish;
        private float _brave, _dead, _wait;
        private int _left, _level, _eaten;
        private readonly int[] _near = new int[W * H], _far = new int[W * H];
        private readonly Queue<int> _queue = new Queue<int>();

        public CrumbGame(int seed) : base(seed) { }
        public override string Id => "crumbs";
        public override string Title => "CRUMB CHASE";
        public override string Hint => "W/A/S/D RUN";
        public override int Target => 300;

        private static bool Open(Vector2Int c) => c.x >= 0 && c.x < W && c.y >= 0 && c.y < H && Maze[c.y][c.x] != '#';
        private static int At(Vector2Int c) => c.y * W + c.x;

        public override void Start() { Score = 0; Lives = 3; Over = false; _level = 0; Fill(); Home(); }
        private void Fill()
        {
            _left = 0;
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) { char c = Maze[y][x]; _food[y * W + x] = c == '.' ? 1 : c == 'o' ? 2 : 0; if (c == '.' || c == 'o') _left++; }
        }
        private void Home()
        {
            _me = new Walker { At = new Vector2Int(9, 9) }; _wish = Vector2Int.zero; _brave = 0f; _dead = 0f; _wait = 0.8f;
            for (int i = 0; i < Chasers; i++) _chasers[i] = new Walker { At = new Vector2Int(5 + i * 4, 3), Away = i * 1.5f };
        }

        private static Vector2 Place(Walker w) => (Vector2)w.At + (Vector2)w.Way * w.Gone;

        protected override void Step(float dt, ScreenKeys k)
        {
            if (_dead > 0f) { _dead -= dt; if (_dead <= 0f) { if (Lives <= 0) Over = true; else Home(); } return; }
            if (k.Move.magnitude > 0.5f) _wish = Mathf.Abs(k.Move.x) > Mathf.Abs(k.Move.y) ? new Vector2Int(k.Move.x > 0f ? 1 : -1, 0) : new Vector2Int(0, k.Move.y > 0f ? -1 : 1);
            if (_wait > 0f) { _wait -= dt; return; }
            _brave = Mathf.Max(0f, _brave - dt);

            if (_wish != Vector2Int.zero && _wish == -_me.Way) { _me.At += _me.Way; _me.Way = _wish; _me.Gone = 1f - _me.Gone; }   // back the way it came, at once
            if (_me.Way == Vector2Int.zero) { if (_wish != Vector2Int.zero && Open(_me.At + _wish)) _me.Way = _wish; }
            else
            {
                _me.Gone += dt * 6.4f;
                if (_me.Gone >= 1f)
                {
                    _me.Gone -= 1f; _me.At += _me.Way; Eat();
                    if (_wish != Vector2Int.zero && Open(_me.At + _wish)) _me.Way = _wish;
                    else if (!Open(_me.At + _me.Way)) { _me.Way = Vector2Int.zero; _me.Gone = 0f; }
                }
            }

            for (int i = 0; i < Chasers; i++)
            {
                ref Walker c = ref _chasers[i];
                if (c.Away > 0f) { c.Away -= dt; continue; }
                if (c.Way == Vector2Int.zero) c.Way = Choose(c, i);
                c.Gone += dt * (_brave > 0f ? 2.8f : Mathf.Min(6f, 4.5f + _level * 0.3f));
                if (c.Gone >= 1f) { c.Gone -= 1f; c.At += c.Way; c.Way = Choose(c, i); }
                if ((Place(c) - Place(_me)).magnitude > 0.65f) continue;
                if (_brave > 0f) { _eaten++; Score += 25 * _eaten; Say(Blip.Win); c = new Walker { At = new Vector2Int(9, 3), Away = 2.5f }; }
                else { Lives--; _dead = 0.9f; Say(Blip.Lose); return; }
            }
        }

        private void Eat()
        {
            int i = At(_me.At), food = _food[i]; if (food == 0) return;
            _food[i] = 0; _left--; Score += food == 2 ? 10 : 3;
            if (food == 2) { _brave = Mathf.Max(3f, 6f - _level * 0.5f); _eaten = 0; Say(Blip.Score); } else Say(Blip.Hit);
            if (_left > 0) return;
            _level++; Score += 100; Say(Blip.Win); Fill(); Home();
        }

        /// <summary>Not back, if there is another way; mostly towards the player (away when it is brave), sometimes anywhere.</summary>
        private Vector2Int Choose(Walker c, int who)
        {
            Vector2Int best = -c.Way; float least = float.MaxValue; bool wild = Dice.NextDouble() < 0.12f + who * 0.16f;
            foreach (Vector2Int w in Ways)
            {
                if (!Open(c.At + w) || (w == -c.Way && c.Way != Vector2Int.zero)) continue;
                float far = ((Vector2)(c.At + w) - Place(_me)).sqrMagnitude;
                float cost = wild ? (float)Dice.NextDouble() : _brave > 0f ? -far : far;
                if (cost < least) { least = cost; best = w; }
            }
            return best;
        }

        protected override void Picture(PixelScreen s)
        {
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    int px = Left + x * Cell, py = Up + y * Cell;
                    if (Maze[y][x] == '#')
                    {
                        s.Box(px + 1, py + 1, Cell - 2, Cell - 2, Wall);
                        if (x + 1 < W && Maze[y][x + 1] == '#') s.Box(px + Cell - 1, py + 1, 2, Cell - 2, Wall);
                        if (y + 1 < H && Maze[y + 1][x] == '#') s.Box(px + 1, py + Cell - 1, Cell - 2, 2, Wall);
                    }
                    else if (_food[y * W + x] == 1) s.Box(px + 3, py + 3, 2, 2, PixelScreen.Ink);
                    else if (_food[y * W + x] == 2) s.Box(px + 2, py + 2, 4, 4, PixelScreen.Gold);
                }
            for (int i = 0; i < Chasers; i++)
                Sprite(s, Chaser, _chasers[i], _brave > 0f ? (_brave < 1.5f && (int)(_brave * 8f) % 2 == 0 ? PixelScreen.Ink : PixelScreen.Sky) : Paint[i]);
            if (_dead <= 0f || (int)(_dead * 12f) % 2 == 0) Sprite(s, Mouse, _me, PixelScreen.Mint);
        }
        private static void Sprite(PixelScreen s, string[] rows, Walker w, Color32 c)
        {
            Vector2 p = Place(w); s.Sprite(rows, Left + Mathf.RoundToInt(p.x * Cell), Up + Mathf.RoundToInt(p.y * Cell), c);
        }

        private void Spread(int[] steps)
        {
            while (_queue.Count > 0)
            {
                int i = _queue.Dequeue(); var c = new Vector2Int(i % W, i / W);
                foreach (Vector2Int w in Ways) if (Open(c + w) && steps[At(c + w)] < 0) { steps[At(c + w)] = steps[i] + 1; _queue.Enqueue(At(c + w)); }
            }
        }

        /// <summary>For the robot: to the nearest crumb it can reach before any chaser could; else to where they are furthest.</summary>
        public override ScreenKeys Robot(float time)
        {
            if (_dead > 0f) return default;
            for (int i = 0; i < W * H; i++) _far[i] = _near[i] = -1;
            if (_brave < 1f) foreach (Walker c in _chasers) { int i = At(c.At + c.Way); if (_far[i] < 0) { _far[i] = 0; _queue.Enqueue(i); } }
            Spread(_far);
            Vector2Int from = _me.At + _me.Way; int start = At(from); _near[start] = 0; _queue.Enqueue(start);
            int goal = -1; var back = new int[W * H];
            while (_queue.Count > 0 && goal < 0)
            {
                int i = _queue.Dequeue(); var c = new Vector2Int(i % W, i / W);
                if (i != start && _food[i] != 0) { goal = i; break; }
                foreach (Vector2Int w in Ways)
                {
                    if (!Open(c + w)) continue; int n = At(c + w);
                    if (_near[n] >= 0 || (_far[n] >= 0 && _far[n] <= _near[i] + 2)) continue;
                    _near[n] = _near[i] + 1; back[n] = i; _queue.Enqueue(n);
                }
            }
            _queue.Clear();
            Vector2Int go = Vector2Int.zero;
            if (goal >= 0) { while (back[goal] != start) goal = back[goal]; go = new Vector2Int(goal % W, goal / W) - from; }
            else { int far = -1; foreach (Vector2Int w in Ways) if (Open(from + w) && _far[At(from + w)] > far) { far = _far[At(from + w)]; go = w; } }
            return new ScreenKeys { Move = new Vector2(go.x, -go.y) };
        }
    }

    /// <summary>Set the lander down softly on the flat place before the fuel is gone (D-0440).</summary>
    public sealed class MoonGame : ScreenGame
    {
        private const float Softest = 13f, Straightest = 9f;
        private static readonly string[] Ship = { "..###..", ".#####.", ".#.#.#.", ".#####.", "#.###.#", "#.....#" };
        private readonly int[] _ground = new int[PixelScreen.Width];
        private readonly Vector2Int[] _stars = new Vector2Int[24];
        private Vector2 _at, _go;
        private float _fuel, _pause, _clock;
        private int _pad, _wide, _level;
        private bool _up, _down, _crashed;

        public MoonGame(int seed) : base(seed) { }
        public override string Id => "moon";
        public override string Title => "MOON DROP";
        public override string Hint => "A/D SIDEWAYS  SPACE ENGINE";
        public override int Target => 400;
        private float Pull => 9f + _level * 0.8f;

        public override void Start() { Score = 0; Lives = 3; Over = false; _level = 0; Land(); }

        private void Land()
        {
            _wide = Mathf.Max(14, 26 - _level * 2); _pad = Dice.Next(8, PixelScreen.Width - _wide - 8);
            float h = 92f + Dice.Next(16), slope = 0f;
            for (int x = 0; x < _ground.Length; x++)
            {
                if (x % 6 == 0) slope = (float)(Dice.NextDouble() - 0.5) * 3.2f;
                h = Mathf.Clamp(h + slope, 74f, 114f); _ground[x] = (int)h;
            }
            int flat = _ground[_pad + _wide / 2]; for (int x = _pad; x < _pad + _wide; x++) _ground[x] = flat;
            for (int i = 0; i < _stars.Length; i++) _stars[i] = new Vector2Int(Dice.Next(PixelScreen.Width), Dice.Next(Top + 2, 74));
            Drop();
        }
        private void Drop()
        {
            _at = new Vector2(Dice.Next(20, PixelScreen.Width - 20), Top + 10); _go = new Vector2((float)(Dice.NextDouble() - 0.5) * 16f, 0f);
            _fuel = Mathf.Max(55f, 100f - _level * 6f); _pause = 0f; _crashed = false;
        }

        protected override void Step(float dt, ScreenKeys k)
        {
            _clock += dt;
            if (_pause > 0f)
            {
                _pause -= dt; if (_pause > 0f) return;
                if (!_crashed) { _level++; Land(); } else if (Lives <= 0) Over = true; else Drop();
                return;
            }
            _up = (k.Fire || k.Move.y > 0.5f) && _fuel > 0f; float side = _fuel > 0f && Mathf.Abs(k.Move.x) > 0.3f ? Mathf.Sign(k.Move.x) : 0f;
            _fuel = Mathf.Max(0f, _fuel - dt * ((_up ? 9f : 0f) + (side != 0f ? 3f : 0f)));
            _go += new Vector2(side * 14f, Pull - (_up ? 26f : 0f)) * dt;
            _at += _go * dt;
            if (_at.x < 4f || _at.x > PixelScreen.Width - 4f) { _at.x = Mathf.Clamp(_at.x, 4f, PixelScreen.Width - 4f); _go.x *= -0.4f; }
            if (_at.y < Top + 4f) { _at.y = Top + 4f; _go.y = Mathf.Max(0f, _go.y); }
            int left = Mathf.Clamp((int)_at.x - 3, 0, PixelScreen.Width - 1), right = Mathf.Clamp((int)_at.x + 3, 0, PixelScreen.Width - 1); bool touch = false;
            for (int x = left; x <= right; x++) touch |= _at.y + 3f >= _ground[x];
            if (!touch) return;
            _up = false; _down = left >= _pad && right < _pad + _wide && _go.y <= Softest && Mathf.Abs(_go.x) <= Straightest;
            _crashed = !_down; _pause = 1.3f;
            if (_down) { Score += 50 + Mathf.RoundToInt(_fuel * 0.5f); Say(Blip.Win); } else { Lives--; Say(Blip.Lose); }
        }

        protected override void Picture(PixelScreen s)
        {
            foreach (Vector2Int p in _stars) s.Dot(p.x, p.y, PixelScreen.Dim);
            for (int x = 0; x < _ground.Length; x++) { s.Box(x, _ground[x], 1, PixelScreen.Height - _ground[x], new Color32(44, 52, 66, 255)); s.Dot(x, _ground[x], PixelScreen.Ink); }
            s.Box(_pad, _ground[_pad], _wide, 2, PixelScreen.Gold);
            int px = Mathf.RoundToInt(_at.x) - 3, py = Mathf.RoundToInt(_at.y) - 3;
            if (_pause > 0f && _crashed) { for (int i = 0; i < 9; i++) s.Box(px + 3 + Mathf.RoundToInt(Mathf.Cos(i * 2.4f) * (1.3f - _pause) * (6 + i)), py + 3 - Mathf.RoundToInt((1.3f - _pause) * (4 + i % 4 * 4)), 2, 2, i % 2 == 0 ? PixelScreen.Rose : PixelScreen.Amber); }
            else
            {
                s.Sprite(Ship, px, py, PixelScreen.Ink);
                if (_up) s.Box(px + 2, py + 5, 3, (int)(_clock * 20f) % 2 == 0 ? 4 : 2, PixelScreen.Amber);
            }
            s.Text("FUEL", 4, 14, PixelScreen.Dim); s.Frame(22, 14, 42, 5, PixelScreen.Dim); s.Box(23, 15, Mathf.RoundToInt(_fuel * 0.4f), 3, _fuel > 25f ? PixelScreen.Mint : PixelScreen.Rose);
            s.Text("FALL " + Mathf.Max(0, Mathf.RoundToInt(_go.y)), 72, 14, _go.y <= Softest ? PixelScreen.Mint : PixelScreen.Rose);
            s.Text("DRIFT " + Mathf.Abs(Mathf.RoundToInt(_go.x)), 112, 14, Mathf.Abs(_go.x) <= Straightest ? PixelScreen.Mint : PixelScreen.Rose);
            if (_pause > 0f && !_crashed) s.Middle("LANDED", 40, PixelScreen.Gold, 2);
        }

        /// <summary>For the robot: over the pad first, then down at a speed that shrinks with the height.</summary>
        public override ScreenKeys Robot(float time)
        {
            float off = _pad + _wide * 0.5f - _at.x, want = Mathf.Clamp(off * 0.6f, -16f, 16f), high = _ground[_pad] - _at.y - 3f;
            bool over = Mathf.Abs(off) < _wide * 0.5f - 4f;
            float fall = over ? Mathf.Clamp(high * 0.5f, 6f, 22f) : high > 34f ? 9f : 0f;
            return new ScreenKeys { Move = new Vector2(Mathf.Abs(want - _go.x) > 2f ? Mathf.Sign(want - _go.x) : 0f, 0f), Fire = _go.y > fall };
        }
    }
}
