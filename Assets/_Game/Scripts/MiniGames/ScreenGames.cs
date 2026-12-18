using System;
using System.Collections.Generic;
using UnityEngine;

namespace ShiftJam
{
    public enum Blip { Hit, Bonk, Score, Lose, Win }

    public struct ScreenKeys { public Vector2 Move; public bool Fire, FireDown; }

    /// <summary>One game on the family computer (D-0424): it keeps its own state, steps it, and draws it. No Unity objects, so a
    /// game can be played through by a check outside play.</summary>
    public abstract class ScreenGame
    {
        protected const int Top = 11;   // the score line's height
        protected readonly System.Random Dice;
        protected ScreenGame(int seed) { Dice = new System.Random(seed); }
        public abstract string Id { get; }
        public abstract string Title { get; }
        public abstract string Hint { get; }
        /// <summary>The score that earns its coins.</summary>
        public abstract int Target { get; }
        public int Score { get; protected set; }
        public int Lives { get; protected set; }
        public bool Over { get; protected set; }
        public event Action<Blip> Heard;
        protected void Say(Blip b) => Heard?.Invoke(b);
        public abstract void Start();
        protected abstract void Step(float dt, ScreenKeys k);
        protected abstract void Picture(PixelScreen s);
        public abstract ScreenKeys Robot(float time);

        private const float Slice = 1f / 120f;
        private int _written = -1; private string _scoreText = "";
        public void Tick(float dt, ScreenKeys k)
        {
            dt = Mathf.Min(dt, 0.05f);
            while (dt > 0f && !Over) { Step(Mathf.Min(dt, Slice), k); k.FireDown = false; dt -= Slice; }
        }

        public void Draw(PixelScreen s)
        {
            s.Clear(PixelScreen.Night);
            Picture(s);
            s.Box(0, 0, PixelScreen.Width, Top - 1, PixelScreen.Night);
            if (_written != Score) { _written = Score; _scoreText = Score.ToString("0000"); }
            s.Text(_scoreText, 3, 3, PixelScreen.Mint);
            s.Middle(Title, 3, PixelScreen.Ink);
            for (int i = 0; i < Lives; i++) s.Box(PixelScreen.Width - 6 - i * 5, 4, 3, 3, PixelScreen.Amber);
            s.Box(0, Top - 1, PixelScreen.Width, 1, PixelScreen.Dim);
        }
    }

    /// <summary>A bat, a ball, a wall of bricks.</summary>
    public sealed class BrickGame : ScreenGame
    {
        private const int Columns = 10, Rows = 6, BrickW = 15, BrickH = 5, WallX = 5, WallY = Top + 8, BatY = 111;
        private static readonly Color32[] Paint = { PixelScreen.Rose, PixelScreen.Amber, PixelScreen.Gold, PixelScreen.Mint, PixelScreen.Sky, PixelScreen.Lilac };
        private readonly bool[] _bricks = new bool[Columns * Rows];
        private Vector2 _ball, _go;
        private float _bat, _batWide, _speed;
        private bool _held;
        private int _left, _wall;

        public BrickGame(int seed) : base(seed) { }
        public override string Id => "bricks";
        public override string Title => "BRICK BOUNCE";
        public override string Hint => "A/D MOVE   SPACE SERVE";
        public override int Target => 600;

        public override void Start() { Score = 0; Lives = 3; Over = false; _wall = 0; _bat = 80f; Fill(); Serve(); }
        private void Fill() { for (int i = 0; i < _bricks.Length; i++) _bricks[i] = true; _left = _bricks.Length; _batWide = Mathf.Max(16f, 26f - _wall * 3f); _speed = 62f + _wall * 10f; }
        private void Serve() { _held = true; }

        protected override void Step(float dt, ScreenKeys k)
        {
            _bat = Mathf.Clamp(_bat + k.Move.x * 130f * dt, _batWide * 0.5f + 1f, PixelScreen.Width - 1f - _batWide * 0.5f);
            if (_held)
            {
                _ball = new Vector2(_bat, BatY - 3f);
                if (k.FireDown) { _held = false; _go = new Vector2((float)Dice.NextDouble() - 0.5f, -1f).normalized; Say(Blip.Hit); }
                return;
            }
            Vector2 was = _ball;
            _ball += _go * (_speed * dt);
            if (_ball.x < 2f) { _ball.x = 2f; _go.x = Mathf.Abs(_go.x); Say(Blip.Bonk); }
            if (_ball.x > PixelScreen.Width - 2f) { _ball.x = PixelScreen.Width - 2f; _go.x = -Mathf.Abs(_go.x); Say(Blip.Bonk); }
            if (_ball.y < Top + 2f) { _ball.y = Top + 2f; _go.y = Mathf.Abs(_go.y); Say(Blip.Bonk); }
            if (_go.y > 0f && was.y <= BatY - 1f && _ball.y >= BatY - 2f && Mathf.Abs(_ball.x - _bat) < _batWide * 0.5f + 2f)
            {
                float off = Mathf.Clamp((_ball.x - _bat) / (_batWide * 0.5f), -1f, 1f);
                _go = new Vector2(off * 1.1f, -1f).normalized; _ball.y = BatY - 3f;
                _speed = Mathf.Min(_speed + 1.2f, 120f);
                Say(Blip.Hit);
            }
            if (_ball.y > PixelScreen.Height + 4f)
            {
                Lives--; Say(Blip.Lose);
                if (Lives <= 0) Over = true; else Serve();
                return;
            }
            int cx = Mathf.FloorToInt((_ball.x - WallX) / BrickW), cy = Mathf.FloorToInt((_ball.y - WallY) / BrickH);
            if (cx < 0 || cx >= Columns || cy < 0 || cy >= Rows || !_bricks[cy * Columns + cx]) return;
            _bricks[cy * Columns + cx] = false; _left--;
            Score += (Rows - cy) * 5;
            // it came in through the side it was outside of before
            bool side = was.x < WallX + cx * BrickW || was.x >= WallX + (cx + 1) * BrickW;
            if (side) { _go.x = -_go.x; _ball.x = was.x; } else { _go.y = -_go.y; _ball.y = was.y; }
            Say(Blip.Score);
            if (_left == 0) { _wall++; Score += 100; Say(Blip.Win); Fill(); Serve(); }
        }

        protected override void Picture(PixelScreen s)
        {
            for (int i = 0; i < _bricks.Length; i++) if (_bricks[i]) s.Box(WallX + i % Columns * BrickW, WallY + i / Columns * BrickH, BrickW - 1, BrickH - 1, Paint[i / Columns]);
            s.Box(Mathf.RoundToInt(_bat - _batWide * 0.5f), BatY, Mathf.RoundToInt(_batWide), 3, PixelScreen.Ink);
            s.Box(Mathf.RoundToInt(_ball.x) - 1, Mathf.RoundToInt(_ball.y) - 1, 3, 3, PixelScreen.Gold);
        }

        public override ScreenKeys Robot(float time) => new ScreenKeys { Move = new Vector2(Mathf.Clamp((_ball.x + Mathf.Sin(time * 3f) * 8f - _bat) * 0.4f, -1f, 1f), 0f), Fire = _held, FireDown = _held };
    }

    /// <summary>The worm that grows as it eats and must not bite itself.</summary>
    public sealed class WormGame : ScreenGame
    {
        private const int Cell = 5, Wide = PixelScreen.Width / Cell, High = (PixelScreen.Height - Top) / Cell;
        private readonly List<Vector2Int> _body = new List<Vector2Int>();
        private Vector2Int _go, _next, _queued, _apple;
        private float _clock;
        private int _grow;

        public WormGame(int seed) : base(seed) { }
        public override string Id => "worm";
        public override string Title => "HUNGRY WORM";
        public override string Hint => "W/A/S/D TURN";
        public override int Target => 150;

        public override void Start()
        {
            Score = 0; Lives = 0; Over = false; _clock = 0f; _grow = 3;
            _body.Clear(); _body.Add(new Vector2Int(Wide / 2, High / 2));
            _go = _next = Vector2Int.right; _queued = Vector2Int.zero;
            NewApple();
        }

        private void NewApple()
        {
            for (int i = 0; i < 2000; i++) { _apple = new Vector2Int(Dice.Next(Wide), Dice.Next(High)); if (!_body.Contains(_apple)) return; }
            Over = true;   // the whole screen is worm
        }

        protected override void Step(float dt, ScreenKeys k)
        {
            Vector2Int turn = Mathf.Abs(k.Move.x) > Mathf.Abs(k.Move.y) ? new Vector2Int(k.Move.x > 0.4f ? 1 : k.Move.x < -0.4f ? -1 : 0, 0) : new Vector2Int(0, k.Move.y > 0.4f ? -1 : k.Move.y < -0.4f ? 1 : 0);
            if (turn != Vector2Int.zero)
            {
                // a second turn inside one step waits for the next, so a quick corner never bites the neck
                if (_next == _go) { if (turn != _go && turn != -_go) _next = turn; }
                else if (turn != _next && turn != -_next) _queued = turn;
            }
            _clock += dt;
            if (_clock < Mathf.Max(0.065f, 0.15f - _body.Count * 0.0018f)) return;
            _clock = 0f;
            _go = _next;
            if (_queued != Vector2Int.zero) { _next = _queued; _queued = Vector2Int.zero; }
            Vector2Int head = _body[0] + _go;
            bool tailStays = _grow > 0;
            int bite = _body.IndexOf(head);
            if (head.x < 0 || head.x >= Wide || head.y < 0 || head.y >= High || (bite >= 0 && (tailStays || bite < _body.Count - 1))) { Over = true; Say(Blip.Lose); return; }
            _body.Insert(0, head);
            if (_grow > 0) _grow--; else _body.RemoveAt(_body.Count - 1);
            if (head != _apple) return;
            Score += 10; _grow += 2; Say(Blip.Score);
            NewApple();
        }

        protected override void Picture(PixelScreen s)
        {
            for (int i = _body.Count - 1; i >= 0; i--)
            {
                Vector2Int b = _body[i];
                s.Box(b.x * Cell, Top + b.y * Cell, Cell - 1, Cell - 1, i == 0 ? PixelScreen.Gold : (i & 1) == 0 ? PixelScreen.Mint : new Color32(60, 190, 140, 255));
            }
            if (_body.Count > 0)
            {
                Vector2Int h = _body[0];
                s.Dot(h.x * Cell + (_go.x > 0 ? 3 : 1), Top + h.y * Cell + 1, PixelScreen.Night);
            }
            s.Box(_apple.x * Cell + 1, Top + _apple.y * Cell + 1, 3, 3, PixelScreen.Rose);
            s.Dot(_apple.x * Cell + 2, Top + _apple.y * Cell, PixelScreen.Mint);
        }

        public override ScreenKeys Robot(float time)
        {
            Vector2Int h = _body[0], best = _go; int score = int.MaxValue;
            foreach (Vector2Int d in new[] { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down })
            {
                if (d == -_go) continue;
                Vector2Int n = h + d;
                if (n.x < 0 || n.x >= Wide || n.y < 0 || n.y >= High || _body.Contains(n)) continue;
                int far = Mathf.Abs(n.x - _apple.x) + Mathf.Abs(n.y - _apple.y);
                if (far < score) { score = far; best = d; }
            }
            return new ScreenKeys { Move = new Vector2(best.x, -best.y) };
        }
    }

    /// <summary>Bugs marching down; shoot them before they land.</summary>
    public sealed class BugGame : ScreenGame
    {
        private const int Columns = 8, Rows = 4, GapX = 14, GapY = 11, ShipY = 110;
        private static readonly string[][] Looks =
        {
            new[] { "..#...#..", "...#.#...", "..#####..", ".##.#.##.", "#########", "#.#####.#", "#.#...#.#", "...#.#..." },
            new[] { "#..#...#.", ".#..#.#..", ".#######.", "##.###.##", "#########", ".#######.", ".#.....#.", "#.......#" },
        };
        private static readonly string[] Ship = { "....#....", "...###...", "...###...", ".#######.", "#########", "#########" };
        private static readonly Color32[] Paint = { PixelScreen.Rose, PixelScreen.Lilac, PixelScreen.Sky, PixelScreen.Mint };
        private readonly bool[] _bugs = new bool[Columns * Rows];
        private readonly List<Vector2> _drops = new List<Vector2>();
        private Vector2 _swarm, _shot;
        private float _ship, _dir, _march, _hurt, _rain;
        private bool _flying;
        private int _left, _wave, _leg;

        public BugGame(int seed) : base(seed) { }
        public override string Id => "bugs";
        public override string Title => "BUG SWARM";
        public override string Hint => "A/D MOVE   SPACE SHOOT";
        public override int Target => 500;

        public override void Start() { Score = 0; Lives = 3; Over = false; _wave = 0; _ship = 80f; _hurt = 0f; NewSwarm(); }
        private void NewSwarm() { for (int i = 0; i < _bugs.Length; i++) _bugs[i] = true; _left = _bugs.Length; _swarm = new Vector2(14f, Top + 5f + Mathf.Min(3, _wave) * 6f); _dir = 1f; _march = 0f; _drops.Clear(); _flying = false; _rain = 1.5f; }

        protected override void Step(float dt, ScreenKeys k)
        {
            _hurt = Mathf.Max(0f, _hurt - dt);
            _ship = Mathf.Clamp(_ship + k.Move.x * 85f * dt, 6f, PixelScreen.Width - 6f);
            if (k.Fire && !_flying) { _flying = true; _shot = new Vector2(_ship, ShipY - 2f); Say(Blip.Hit); }
            if (_flying)
            {
                _shot.y -= 150f * dt;
                if (_shot.y < Top) _flying = false;
                int cx = Mathf.FloorToInt((_shot.x - _swarm.x + 2f) / GapX), cy = Mathf.FloorToInt((_shot.y - _swarm.y + 1f) / GapY);
                if (cx >= 0 && cx < Columns && cy >= 0 && cy < Rows && _bugs[cy * Columns + cx] && (_shot.x - _swarm.x + 2f) - cx * GapX < 12f)
                {
                    _bugs[cy * Columns + cx] = false; _left--; _flying = false;
                    Score += (Rows - cy) * 5; Say(Blip.Score);
                    if (_left == 0) { _wave++; Score += 50; Say(Blip.Win); NewSwarm(); return; }
                }
            }
            // the fewer are left, the quicker they march
            _march += dt;
            if (_march > Mathf.Max(0.05f, 0.5f * _left / _bugs.Length - _wave * 0.03f + 0.04f))
            {
                _march = 0f; _leg ^= 1;
                float low = float.MaxValue, high = float.MinValue, bottom = 0f;
                for (int i = 0; i < _bugs.Length; i++) if (_bugs[i]) { float x = _swarm.x + i % Columns * GapX; low = Mathf.Min(low, x); high = Mathf.Max(high, x + 9f); bottom = Mathf.Max(bottom, _swarm.y + i / Columns * GapY + 8f); }
                if ((_dir > 0f && high + 2f > PixelScreen.Width - 2f) || (_dir < 0f && low - 2f < 2f)) { _dir = -_dir; _swarm.y += 4f; bottom += 4f; } else _swarm.x += _dir * 2f;
                if (bottom >= ShipY) { Lives = 0; Over = true; Say(Blip.Lose); return; }
            }
            _rain -= dt;
            if (_rain <= 0f)
            {
                _rain = Mathf.Max(0.4f, 1.3f - _wave * 0.15f) * (0.6f + (float)Dice.NextDouble() * 0.8f);
                int pick = Dice.Next(_left);
                for (int i = 0; i < _bugs.Length; i++) if (_bugs[i] && pick-- == 0) { _drops.Add(_swarm + new Vector2(i % Columns * GapX + 4f, i / Columns * GapY + 8f)); break; }
            }
            for (int i = _drops.Count - 1; i >= 0; i--)
            {
                Vector2 d = _drops[i]; d.y += 48f * dt; _drops[i] = d;
                if (d.y > PixelScreen.Height) { _drops.RemoveAt(i); continue; }
                if (_hurt > 0f || d.y < ShipY || Mathf.Abs(d.x - _ship) > 5f) continue;
                _drops.RemoveAt(i); Lives--; _hurt = 1.5f; Say(Blip.Lose);
                if (Lives <= 0) Over = true;
                return;
            }
        }

        protected override void Picture(PixelScreen s)
        {
            for (int i = 0; i < _bugs.Length; i++) if (_bugs[i]) s.Sprite(Looks[_leg], Mathf.RoundToInt(_swarm.x) + i % Columns * GapX, Mathf.RoundToInt(_swarm.y) + i / Columns * GapY, Paint[i / Columns]);
            foreach (Vector2 d in _drops) s.Box(Mathf.RoundToInt(d.x), Mathf.RoundToInt(d.y), 1, 3, PixelScreen.Amber);
            if (_flying) s.Box(Mathf.RoundToInt(_shot.x), Mathf.RoundToInt(_shot.y), 1, 4, PixelScreen.Gold);
            if (_hurt <= 0f || (int)(_hurt * 10f) % 2 == 0) s.Sprite(Ship, Mathf.RoundToInt(_ship) - 4, ShipY, PixelScreen.Ink);
            s.Box(0, PixelScreen.Height - 2, PixelScreen.Width, 1, PixelScreen.Dim);
        }

        public override ScreenKeys Robot(float time) => new ScreenKeys { Move = new Vector2(Mathf.Sin(time * 0.9f), 0f), Fire = true };
    }
}
