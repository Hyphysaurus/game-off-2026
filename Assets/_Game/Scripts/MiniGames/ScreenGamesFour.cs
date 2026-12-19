using System.Collections.Generic;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Push all the numbers one way; two alike become one, twice as big (D-0467).</summary>
    public sealed class MergeGame : ScreenGame
    {
        private const int N = 4, Cell = 24, Left = (PixelScreen.Width - N * Cell) / 2, Up = Top + 6;
        private static readonly Color32[] Paint = { PixelScreen.Dim, PixelScreen.Sky, PixelScreen.Mint, PixelScreen.Lilac, PixelScreen.Amber, PixelScreen.Rose, PixelScreen.Gold, PixelScreen.Ink };
        private readonly int[] _cells = new int[N * N], _try = new int[N * N];
        private readonly float[] _new = new float[N * N];
        private bool _ready;
        private float _next;

        public MergeGame(int seed) : base(seed) { }
        public override string Id => "merge";
        public override string Title => "NUMBER MERGE";
        public override string Hint => "W/A/S/D PUSH THE NUMBERS";
        public override int Target => 1500;

        public override void Start() { Score = 0; Lives = 0; Over = false; _ready = false; System.Array.Clear(_cells, 0, _cells.Length); System.Array.Clear(_new, 0, _new.Length); Add(); Add(); }

        private void Add()
        {
            int free = 0; foreach (int c in _cells) if (c == 0) free++; if (free == 0) return; int at = Dice.Next(free);
            for (int i = 0; i < _cells.Length; i++) if (_cells[i] == 0 && at-- == 0) { _cells[i] = Dice.Next(10) == 0 ? 4 : 2; _new[i] = 0.25f; return; }
        }

        /// <summary>Pushes a board one way (0 left, 1 right, 2 up, 3 down). Says what it scores, or -1 if nothing moves.</summary>
        private static int Push(int[] cells, int way, float[] fresh = null)
        {
            int score = 0; bool moved = false;
            for (int line = 0; line < N; line++)
            {
                int put = 0, last = 0;
                int Cell(int i) { int k = way % 2 == 0 ? i : N - 1 - i; return way < 2 ? line * N + k : k * N + line; }
                for (int i = 0; i < N; i++)
                {
                    int from = Cell(i), v = cells[from]; if (v == 0) continue; cells[from] = 0;
                    if (last == v) { int into = Cell(put - 1); cells[into] = v * 2; score += v * 2; last = 0; moved = true; if (fresh != null) fresh[into] = 0.25f; }
                    else { int to = Cell(put++); cells[to] = v; last = v; moved |= to != from; }
                }
            }
            return moved ? score : -1;
        }
        private bool Can(int way) { System.Array.Copy(_cells, _try, _cells.Length); return Push(_try, way) >= 0; }

        protected override void Step(float dt, ScreenKeys k)
        {
            for (int i = 0; i < _new.Length; i++) _new[i] = Mathf.Max(0f, _new[i] - dt); _next -= dt;
            float x = k.Move.x, y = k.Move.y, big = Mathf.Max(Mathf.Abs(x), Mathf.Abs(y)); if (big < 0.3f) { _ready = true; return; }
            if (big < 0.5f || (!_ready && _next > 0f)) return; _next = _ready ? 0.35f : 0.16f; _ready = false;
            int worth = Push(_cells, Mathf.Abs(x) >= Mathf.Abs(y) ? (x < 0f ? 0 : 1) : y > 0f ? 2 : 3, _new); if (worth < 0) return;
            Score += worth; Say(worth > 0 ? Blip.Score : Blip.Hit); Add(); if (!Can(0) && !Can(1) && !Can(2) && !Can(3)) { Over = true; Say(Blip.Lose); }
        }

        protected override void Picture(PixelScreen s)
        {
            s.Box(Left - 2, Up - 2, N * Cell + 3, N * Cell + 3, new Color32(18, 41, 46, 255));
            for (int i = 0; i < _cells.Length; i++)
            {
                int x = Left + i % N * Cell, y = Up + i / N * Cell, v = _cells[i], big = 0; s.Box(x, y, Cell - 1, Cell - 1, PixelScreen.Night); if (v == 0) continue; while (v >> (big + 1) > 0) big++;
                int grow = _new[i] > 0.12f ? 2 : 0; Color32 c = Paint[(big - 1) % Paint.Length]; s.Box(x + grow, y + grow, Cell - 1 - grow * 2, Cell - 1 - grow * 2, c);
                string t = v.ToString(); int size = t.Length < 3 ? 2 : 1; s.Text(t, x + (Cell - 1 - PixelScreen.WideOf(t, size)) / 2, y + (Cell - 1 - 5 * size) / 2, big == 1 ? PixelScreen.Ink : PixelScreen.Night, size);
            }
        }

        /// <summary>For the robot: keeps the big ones in one corner, down or left while it can.</summary>
        public override ScreenKeys Robot(float time)
        {
            if (!_ready) return default; int best = -1, worth = int.MinValue;
            for (int way = 0; way < 4; way++)
            {
                System.Array.Copy(_cells, _try, _cells.Length); int got = Push(_try, way); if (got < 0) continue; int free = 0, top = 0; for (int i = 0; i < _try.Length; i++) { if (_try[i] == 0) free++; top = Mathf.Max(top, _try[i]); }
                int w = got + free * 12 + (_try[(N - 1) * N] == top ? top : 0) - (way == 2 ? 60 : 0); if (w > worth) { worth = w; best = way; }
            }
            return new ScreenKeys { Move = best == 0 ? Vector2.left : best == 1 ? Vector2.right : best == 2 ? Vector2.up : best == 3 ? Vector2.down : Vector2.zero };
        }
    }

    /// <summary>Dig the whole garden, but not where a mole sleeps: the numbers say how many sleep next to a square (D-0467).</summary>
    public sealed class MoleGame : ScreenGame
    {
        private const int W = 16, H = 11, Cell = 9, Left = (PixelScreen.Width - W * Cell) / 2, Up = Top + 4;
        private const float FlagAfter = 0.35f;
        private static readonly string[] Mole = { ".###.", "#.#.#", "#####", "#.#.#", ".###." };
        private static readonly string[] Flag = { "##...", "####.", "##...", "#....", "#...." };
        private static readonly Color32[] Paint = { PixelScreen.Dim, PixelScreen.Sky, PixelScreen.Mint, PixelScreen.Rose, PixelScreen.Lilac, PixelScreen.Amber, PixelScreen.Gold, PixelScreen.Ink, PixelScreen.Ink };
        private readonly bool[] _mole = new bool[W * H], _open = new bool[W * H], _flag = new bool[W * H];
        private readonly Queue<int> _dig = new Queue<int>();
        private Vector2Int _at, _way;
        private float _repeat, _hold, _pause, _tapped;
        private int _level, _left;
        private bool _laid, _down, _tap;

        public MoleGame(int seed) : base(seed) { }
        public override string Id => "moles";
        public override string Title => "MOLE GARDEN";
        public override string Hint => "SPACE DIG   HOLD IT FOR A FLAG";
        public override int Target => 300;

        public override void Start() { Score = 0; Lives = 3; Over = false; _level = 0; Garden(); }
        private void Garden() { System.Array.Clear(_mole, 0, _mole.Length); System.Array.Clear(_open, 0, _open.Length); System.Array.Clear(_flag, 0, _flag.Length); _laid = false; _at = new Vector2Int(W / 2, H / 2); _pause = 0f; _down = false; _tapped = -1f; }

        private static IEnumerable<int> Near(int cell) { int x = cell % W, y = cell / W; for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) if ((dx != 0 || dy != 0) && x + dx >= 0 && y + dy >= 0 && x + dx < W && y + dy < H) yield return (y + dy) * W + x + dx; }
        private int Beside(int cell) { int n = 0; foreach (int c in Near(cell)) if (_mole[c]) n++; return n; }

        /// <summary>The moles go to sleep after the first dig, never beside it.</summary>
        private void Lay(int first)
        {
            var not = new HashSet<int>(Near(first)) { first }; int moles = Mathf.Min(40, 18 + _level * 5); _left = W * H - moles; _laid = true;
            while (moles > 0) { int c = Dice.Next(W * H); if (_mole[c] || not.Contains(c)) continue; _mole[c] = true; moles--; }
        }

        private void Dig(int cell)
        {
            if (_open[cell] || _flag[cell]) { Say(Blip.Bonk); return; } if (!_laid) Lay(cell);
            if (_mole[cell]) { _open[cell] = true; Lives--; Say(Blip.Lose); if (Lives <= 0) { _pause = 1.5f; for (int i = 0; i < _mole.Length; i++) if (_mole[i]) _open[i] = true; } return; }
            _open[cell] = true; _dig.Enqueue(cell); while (_dig.Count > 0) { int c = _dig.Dequeue(); _left--; Score++; if (Beside(c) > 0) continue; foreach (int n in Near(c)) if (!_open[n] && !_mole[n]) { _open[n] = true; _flag[n] = false; _dig.Enqueue(n); } }
            if (_left > 0) { Say(Blip.Hit); return; }
            Score += 50; Say(Blip.Win); _pause = 1.5f;
        }

        protected override void Step(float dt, ScreenKeys k)
        {
            if (_pause > 0f) { if ((_pause -= dt) > 0f) return; if (Lives <= 0) Over = true; else { _level++; Garden(); } return; }
            var way = new Vector2Int(Mathf.Abs(k.Move.x) > 0.5f ? (int)Mathf.Sign(k.Move.x) : 0, Mathf.Abs(k.Move.y) > 0.5f ? -(int)Mathf.Sign(k.Move.y) : 0);   // y is down the screen here
            if (way != _way) { _way = way; _repeat = 0.28f; Go(way); } else if (way != Vector2Int.zero && (_repeat -= dt) <= 0f) { _repeat = 0.09f; Go(way); }
            int cell = _at.y * W + _at.x; if (k.FireDown) { _down = true; _hold = 0f; } if (!_down) return;
            if (k.Fire) { _hold += dt; if (_hold < FlagAfter) return; _down = false; if (_open[cell]) return; _flag[cell] = !_flag[cell]; Say(Blip.Hit); return; }
            _down = false; Dig(cell);
        }
        private void Go(Vector2Int way) { _at = new Vector2Int(Mathf.Clamp(_at.x + way.x, 0, W - 1), Mathf.Clamp(_at.y + way.y, 0, H - 1)); }

        protected override void Picture(PixelScreen s)
        {
            for (int i = 0; i < _open.Length; i++)
            {
                int x = Left + i % W * Cell, y = Up + i / W * Cell;
                if (!_open[i]) { s.Box(x, y, Cell - 1, Cell - 1, new Color32(38, 92, 70, 255)); s.Box(x, y, Cell - 1, 1, new Color32(64, 134, 98, 255)); if (_flag[i]) s.Sprite(Flag, x + 2, y + 2, PixelScreen.Gold); continue; }
                s.Box(x, y, Cell - 1, Cell - 1, new Color32(22, 34, 40, 255)); if (_mole[i]) { s.Sprite(Mole, x + 2, y + 2, PixelScreen.Rose); continue; }
                int n = Beside(i); if (n > 0) s.Text(n.ToString(), x + 3, y + 2, Paint[n]);
            }
            s.Frame(Left + _at.x * Cell - 1, Up + _at.y * Cell - 1, Cell + 1, Cell + 1, PixelScreen.Gold);
            if (_pause > 0f && Lives > 0) { s.Box(38, 50, 84, 18, PixelScreen.Night); s.Middle("ALL DUG", 54, PixelScreen.Gold, 2); }
        }

        /// <summary>For the robot: only what a player sees. Digs what the numbers prove safe, otherwise guesses.</summary>
        public override ScreenKeys Robot(float time)
        {
            if (_tap) { _tap = false; return default; } if (_tapped < 0f || _tapped > time) _tapped = time; if (_pause > 0f) { _tapped = time; return default; }
            int to = Safe(), here = _at.y * W + _at.x; if (here == to || time - _tapped > 4f) { _tap = true; _tapped = time; return new ScreenKeys { Fire = true, FireDown = true }; }   // four seconds without getting there: digs where it stands
            int dx = to % W - _at.x, dy = to / W - _at.y; return new ScreenKeys { Move = dx != 0 ? new Vector2(Mathf.Sign(dx), 0f) : new Vector2(0f, -Mathf.Sign(dy)) };
        }
        private int Safe()
        {
            if (!_laid) return _at.y * W + _at.x; var bad = new HashSet<int>(); var good = new HashSet<int>(); for (int i = 0; i < _mole.Length; i++) if (_open[i] && _mole[i]) bad.Add(i);
            for (int round = 0; round < 6; round++)
                for (int i = 0; i < _open.Length; i++)
                {
                    if (!_open[i] || _mole[i]) continue; int n = Beside(i), known = 0, hidden = 0; foreach (int c in Near(i)) { if (bad.Contains(c)) known++; else if (!_open[c] && !good.Contains(c)) hidden++; } if (hidden == 0) continue;
                    if (n == known) { foreach (int c in Near(i)) if (!_open[c] && !bad.Contains(c)) good.Add(c); } else if (n - known == hidden) foreach (int c in Near(i)) if (!_open[c] && !good.Contains(c)) bad.Add(c);
                }
            int best = -1, far = int.MaxValue; foreach (int c in good) { int d = Mathf.Abs(c % W - _at.x) + Mathf.Abs(c / W - _at.y); if (d < far || (d == far && c < best)) { far = d; best = c; } } if (best >= 0) return best;
            for (int i = 0; i < _open.Length; i++) { if (_open[i] || bad.Contains(i)) continue; int lone = 8; foreach (int c in Near(i)) if (_open[c]) lone += 5; if (lone < far) { far = lone; best = i; } } return best < 0 ? _at.y * W + _at.x : best;
        }
    }
}
