using System.Collections.Generic;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Stones fall on six houses; a bolt bursts where the cross stood, and what is in the burst is gone (D-0528).</summary>
    public sealed class SkyGame : ScreenGame
    {
        private const float Ground = 112f, BoltSpeed = 230f, BurstFor = 0.85f, BurstSize = 10f, CrossSpeed = 105f;
        private static readonly Vector2 Gun = new Vector2(80f, 106f);
        private static readonly float[] HouseX = { 12f, 33f, 54f, 106f, 127f, 148f };
        private static readonly string[] House = { "...#...", "..###..", ".#####.", "#######", ".##.##.", ".##.##." }, Barrel = { "...#...", "...#...", "..###..", ".#####.", "#######" };
        private struct Stone { public Vector2 From, At, Go; }
        private struct Bolt { public Vector2 At, To; }
        private struct Burst { public Vector2 At; public float Age, Size; }
        private readonly List<Stone> _stones = new List<Stone>();
        private readonly List<Bolt> _bolts = new List<Bolt>();
        private readonly List<Burst> _bursts = new List<Burst>();
        private readonly bool[] _house = new bool[HouseX.Length];
        private Vector2 _cross;
        private float _next, _pause, _cool;
        private int _wave, _toCome, _ammo;
        private bool _tap;

        public SkyGame(int seed) : base(seed) { }
        public override string Id => "sky";
        public override string Title => "FALLING STONES";
        public override string Hint => "WASD AIM   SPACE FIRE";
        public override int Target => 900;

        public override void Start() { Score = 0; Over = false; _wave = 0; for (int i = 0; i < _house.Length; i++) _house[i] = true; Lives = _house.Length; _cross = new Vector2(80f, 60f); _stones.Clear(); _bolts.Clear(); _bursts.Clear(); Wave(); }
        private void Wave() { _toCome = 8 + _wave * 2; _ammo = 14 + _wave * 2; _next = 1f; _pause = 0f; }
        private float Size(Burst b) => b.Size * Mathf.Sin(Mathf.Clamp01(b.Age / BurstFor) * Mathf.PI);

        protected override void Step(float dt, ScreenKeys k)
        {
            if (_pause > 0f) { if ((_pause -= dt) > 0f) return; if (Lives <= 0) { Over = true; return; } _wave++; if (_wave % 2 == 0) for (int i = 0; i < _house.Length; i++) if (!_house[i]) { _house[i] = true; Lives++; break; } Wave(); return; }
            _cross += new Vector2(k.Move.x, -k.Move.y) * (CrossSpeed * dt); _cross = new Vector2(Mathf.Clamp(_cross.x, 3f, PixelScreen.Width - 4f), Mathf.Clamp(_cross.y, Top + 4f, 96f)); _cool -= dt;
            if (k.FireDown && _cool <= 0f) { if (_ammo > 0) { _ammo--; _cool = 0.18f; _bolts.Add(new Bolt { At = Gun, To = _cross }); Say(Blip.Hit); } else Say(Blip.Bonk); }
            if (_toCome > 0 && (_next -= dt) <= 0f) { _toCome--; _next = Mathf.Max(0.35f, 1.5f - _wave * 0.11f) * (0.6f + (float)Dice.NextDouble() * 0.8f); var from = new Vector2(Dice.Next(8, PixelScreen.Width - 8), Top); float to = HouseX[Dice.Next(HouseX.Length)]; _stones.Add(new Stone { From = from, At = from, Go = (new Vector2(to, Ground) - from).normalized * (11f + _wave * 2.4f) }); }
            for (int i = _bolts.Count - 1; i >= 0; i--) { Bolt b = _bolts[i]; b.At = Vector2.MoveTowards(b.At, b.To, BoltSpeed * dt); if (b.At == b.To) { _bolts.RemoveAt(i); _bursts.Add(new Burst { At = b.To, Size = BurstSize }); } else _bolts[i] = b; }
            for (int i = _bursts.Count - 1; i >= 0; i--) { Burst b = _bursts[i]; b.Age += dt; if (b.Age >= BurstFor) _bursts.RemoveAt(i); else _bursts[i] = b; }
            for (int i = _stones.Count - 1; i >= 0; i--)
            {
                Stone s = _stones[i]; s.At += s.Go * dt; _stones[i] = s; bool hit = false; foreach (Burst b in _bursts) { float r = Size(b) + 1f; if ((b.At - s.At).sqrMagnitude < r * r) { hit = true; break; } }
                if (hit) { _stones.RemoveAt(i); Score += 10; Say(Blip.Score); _bursts.Add(new Burst { At = s.At, Size = BurstSize * 0.6f }); continue; } if (s.At.y < Ground - 6f) continue;
                _stones.RemoveAt(i); _bursts.Add(new Burst { At = s.At, Size = BurstSize * 0.6f }); for (int h = 0; h < _house.Length; h++) if (_house[h] && Mathf.Abs(HouseX[h] - s.At.x) < 8f) { _house[h] = false; Lives--; Say(Blip.Lose); } if (Lives <= 0) { _pause = 1.4f; return; }
            }
            if (_toCome > 0 || _stones.Count > 0 || _bursts.Count > 0 || _bolts.Count > 0) return; Score += Lives * 10 + _ammo * 2; _pause = 1.4f; Say(Blip.Win);
        }

        private static void Line(PixelScreen s, Vector2 a, Vector2 b, Color32 c) { int n = Mathf.CeilToInt((b - a).magnitude); for (int i = 0; i <= n; i++) { Vector2 p = Vector2.Lerp(a, b, n == 0 ? 0f : i / (float)n); s.Dot((int)p.x, (int)p.y, c); } }
        protected override void Picture(PixelScreen s)
        {
            s.Box(0, (int)Ground, PixelScreen.Width, PixelScreen.Height - (int)Ground, new Color32(38, 92, 70, 255)); for (int i = 0; i < 24; i++) s.Dot((i * 53 + 11) % PixelScreen.Width, Top + 3 + i * 29 % 80, PixelScreen.Dim);
            for (int i = 0; i < _house.Length; i++) if (_house[i]) s.Sprite(House, (int)HouseX[i] - 3, (int)Ground - 6, PixelScreen.Sky); else s.Box((int)HouseX[i] - 3, (int)Ground - 1, 7, 1, PixelScreen.Dim); s.Sprite(Barrel, (int)Gun.x - 3, (int)Ground - 5, PixelScreen.Mint); string left = _ammo.ToString(); s.Text(left, 80 - PixelScreen.WideOf(left) / 2, (int)Ground + 2, _ammo > 3 ? PixelScreen.Ink : PixelScreen.Rose);
            foreach (Stone t in _stones) { Line(s, Vector2.Lerp(t.From, t.At, 0.55f), t.At, new Color32(130, 70, 60, 255)); s.Box((int)t.At.x - 1, (int)t.At.y - 1, 3, 3, PixelScreen.Amber); } foreach (Bolt b in _bolts) { Vector2 back = b.At + (Gun - b.At).normalized * Mathf.Min(8f, (Gun - b.At).magnitude); Line(s, back, b.At, PixelScreen.Ink); s.Dot((int)b.To.x, (int)b.To.y, PixelScreen.Rose); }
            foreach (Burst b in _bursts) { int r = Mathf.RoundToInt(Size(b)); for (int y = -r; y <= r; y++) for (int x = -r; x <= r; x++) { int d = x * x + y * y; if (d <= r * r) s.Dot((int)b.At.x + x, (int)b.At.y + y, d > (r - 2) * (r - 2) ? PixelScreen.Rose : PixelScreen.Gold); } }
            int cx = (int)_cross.x, cy = (int)_cross.y; s.Box(cx - 4, cy, 3, 1, PixelScreen.Mint); s.Box(cx + 2, cy, 3, 1, PixelScreen.Mint); s.Box(cx, cy - 4, 1, 3, PixelScreen.Mint); s.Box(cx, cy + 2, 1, 3, PixelScreen.Mint);
            if (_pause > 0f && Lives > 0) { s.Middle("NIGHT " + (_wave + 1) + " OVER", 48, PixelScreen.Gold, 2); s.Middle("HOUSES " + Lives, 64, PixelScreen.Ink); }
        }

        /// <summary>For the robot: aims where the lowest stone nobody has fired at will be.</summary>
        public override ScreenKeys Robot(float time)
        {
            if (_tap) { _tap = false; return default; } int best = -1; float low = float.MinValue; Vector2 aim = Vector2.zero;
            for (int i = 0; i < _stones.Count; i++) { Stone t = _stones[i]; if (t.At.y < Top + 12f) continue; Vector2 p = t.At + t.Go * ((t.At - Gun).magnitude / BoltSpeed + 0.2f + (t.At - _cross).magnitude / CrossSpeed); bool done = false; foreach (Bolt b in _bolts) done |= (b.To - t.At).magnitude < 11f; foreach (Burst b in _bursts) done |= b.Age < 0.4f && (b.At - t.At).magnitude < 9f; if (done || t.At.y < low || p.y > 98f) continue; low = t.At.y; best = i; aim = p; }
            if (best < 0) return default; Vector2 d = aim - _cross; if (d.magnitude < 3.5f) { _tap = true; return new ScreenKeys { Fire = true, FireDown = true }; } d = d.normalized; return new ScreenKeys { Move = new Vector2(d.x, -d.y) };
        }
    }

    /// <summary>A small flyer in a cave that gets narrower and faster: hold to rise, let go to sink (D-0528).</summary>
    public sealed class CaveGame : ScreenGame
    {
        private const int Wide = 4, Count = PixelScreen.Width / Wide + 2;
        private const float At = 36f, Rise = 190f, Sink = 150f, Fastest = 62f;
        private static readonly string[] Flyer = { "#......", "##.##..", "#######", "##.##..", "#......" }, Gem = { ".#.", "###", ".#." };
        private readonly int[] _top = new int[Count], _low = new int[Count], _gem = new int[Count];
        private float _y, _pace, _shift, _pause, _mid, _slope;
        private int _first, _made, _block, _safe;
        private bool _up, _hangs;

        public CaveGame(int seed) : base(seed) { }
        public override string Id => "cave";
        public override string Title => "CAVE FLYER";
        public override string Hint => "HOLD SPACE TO RISE";
        public override int Target => 700;

        private float Speed => 44f + _made * 0.035f;
        public override void Start() { Score = 0; Lives = 3; Over = false; _made = 0; Cave(); }
        private void Cave() { _mid = 64f; _slope = 0f; _first = 0; _shift = 0f; _block = 26; _safe = 30; for (int i = 0; i < Count; i++) Column(i); _y = _mid; _pace = 0f; _pause = 0f; }

        private void Column(int i)
        {
            _made++; if (_safe > 0) _safe--; float gap = _safe > 0 ? 64f : Mathf.Max(27f, 60f - _made * 0.028f); if (Dice.Next(7) == 0) _slope = ((float)Dice.NextDouble() * 2f - 1f) * (_safe > 0 ? 0.4f : 2f); _mid += _slope; float least = Top + 6f + gap * 0.5f, most = PixelScreen.Height - 6f - gap * 0.5f; if (_mid < least || _mid > most) { _mid = Mathf.Clamp(_mid, least, most); _slope = -_slope; }
            _top[i] = Mathf.RoundToInt(_mid - gap * 0.5f + (float)Dice.NextDouble() * 2f); _low[i] = Mathf.RoundToInt(_mid + gap * 0.5f - (float)Dice.NextDouble() * 2f); _gem[i] = 0; _block--;
            // now and then a stone hangs or stands in the way
            if (_block <= 0 && _block > -3 && _safe <= 0) { if (_block == 0) _hangs = Dice.Next(2) == 0; int by = Mathf.RoundToInt(gap * 0.36f); if (_hangs) _top[i] += by; else _low[i] -= by; } else if (_block <= -3) _block = Dice.Next(18, 34); else if (_block == 10 || _block == 14) _gem[i] = Mathf.RoundToInt(_mid + ((float)Dice.NextDouble() - 0.5f) * gap * 0.5f);
        }

        protected override void Step(float dt, ScreenKeys k)
        {
            if (_pause > 0f) { if ((_pause -= dt) > 0f) return; if (Lives <= 0) Over = true; else Cave(); return; }
            _up = k.Fire || k.Move.y > 0.5f; _pace = Mathf.Clamp(_pace + (_up ? -Rise : Sink) * dt, -Fastest, Fastest); _y += _pace * dt; _shift += Speed * dt; while (_shift >= Wide) { _shift -= Wide; Column(_first); _first = (_first + 1) % Count; Score++; }
            for (int x = (int)At - 2; x <= (int)At + 4; x += 2) { int c = (_first + (int)((x + _shift) / Wide)) % Count; if (_gem[c] > 0 && Mathf.Abs(_gem[c] - _y) < 6f) { _gem[c] = 0; Score += 10; Say(Blip.Score); } if (_y - 2f > _top[c] && _y + 2f < _low[c]) continue; Lives--; _pause = 1.1f; Say(Blip.Lose); return; }
        }

        protected override void Picture(PixelScreen s)
        {
            var rock = new Color32(64, 52, 78, 255); var edge = new Color32(136, 108, 160, 255);
            for (int i = 0; i < Count; i++) { int c = (_first + i) % Count, x = Mathf.RoundToInt(i * Wide - _shift); s.Box(Mathf.Max(0, x), Top, x < 0 ? Wide + x : Wide, _top[c] - Top, rock); s.Box(Mathf.Max(0, x), _top[c] - 1, x < 0 ? Wide + x : Wide, 1, edge); s.Box(Mathf.Max(0, x), _low[c], x < 0 ? Wide + x : Wide, PixelScreen.Height - _low[c], rock); s.Box(Mathf.Max(0, x), _low[c], x < 0 ? Wide + x : Wide, 1, edge); if (_gem[c] > 0) s.Sprite(Gem, x, _gem[c] - 1, PixelScreen.Gold); }
            bool hurt = _pause > 0f; s.Sprite(Flyer, (int)At - 3, (int)_y - 2, hurt ? PixelScreen.Rose : PixelScreen.Mint); if (_up && !hurt) s.Box((int)At - 7, (int)_y, 3, 1, PixelScreen.Amber);
        }

        /// <summary>For the robot: steers for the middle of what comes next.</summary>
        public override ScreenKeys Robot(float time)
        {
            float top = 0f, low = PixelScreen.Height; for (int i = 0; i < 4; i++) { int c = (_first + (int)((At + 2f + _shift) / Wide) + i) % Count; top = Mathf.Max(top, _top[c]); low = Mathf.Min(low, _low[c]); } return new ScreenKeys { Move = new Vector2(0f, _y + _pace * 0.16f > (top + low) * 0.5f ? 1f : 0f) };
        }
    }
}
