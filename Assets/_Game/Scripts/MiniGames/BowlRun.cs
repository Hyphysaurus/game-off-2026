using System;
using System.Collections.Generic;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Bowling seen from above (D-0506): x across the lane, y along it, the line at 0. A pin that is touched falls and slides on,
    /// and takes others with it. Points as in real bowling, over fewer frames.</summary>
    public sealed class BowlRun
    {
        [Flags] public enum Event { None = 0, Threw = 1, Hit = 2, Strike = 4, Spare = 8, Ready = 16, Over = 32 }
        public const int Pins = 10;
        public const float Half = 2.05f, Head = 18f, Apart = 1.2f, Ball = 0.42f, Pin = 0.24f, Long = 24f;
        private const float Tick4 = 1f / 240f, Slows = 7f, Heavy = 4.3f, Lying = 0.2f;
        private static readonly Vector2[] Rack = Places();
        private readonly BowlSettings _s;
        private readonly Vector2[] _go = new Vector2[Pins];
        private readonly List<int> _throws = new List<int>();
        private Vector2 _ballGo;
        private float _swing, _rest, _left;
        private int _first;
        public readonly Vector2[] At = new Vector2[Pins], Falls = new Vector2[Pins];
        /// <summary>Seconds since the pin was touched; under 0 it stands.</summary>
        public readonly float[] Down = new float[Pins];
        /// <summary>Cleared away before the second ball.</summary>
        public readonly bool[] Gone = new bool[Pins];
        public Vector2 BallAt { get; private set; }
        public float Line { get; private set; }
        /// <summary>Degrees to the right.</summary>
        public float Aim { get; private set; }
        public bool Rolls { get; private set; }
        public bool Gutter { get; private set; }
        public int Frame { get; private set; }
        public bool Over => Frame >= _s.frames;
        public int Standing { get { int n = 0; for (int i = 0; i < Pins; i++) if (!Gone[i] && Down[i] < 0f) n++; return n; } }

        public BowlRun(BowlSettings s) { _s = s; Set(); }
        private static Vector2[] Places() { var all = new Vector2[Pins]; int n = 0; for (int row = 0; row < 4; row++) for (int i = 0; i <= row; i++) all[n++] = new Vector2((i - row * 0.5f) * Apart, Head + row * Apart * 0.866f); return all; }
        private void Set() { for (int i = 0; i < Pins; i++) { At[i] = Rack[i]; _go[i] = Vector2.zero; Down[i] = -1f; Gone[i] = false; } }

        public Event Tick(float dt, float stick, bool bowl)
        {
            if (Over) return Event.None; dt = Mathf.Min(dt, 0.1f);
            if (!Rolls)
            {
                _swing += dt; Aim = Mathf.Sin(_swing * Mathf.PI * 2f / _s.swingSeconds) * _s.swing; Line = Mathf.Clamp(Line + stick * _s.stepAside * dt, -Half + Ball, Half - Ball); BallAt = new Vector2(Line, 0f);
                if (!bowl) return Event.None; Rolls = true; Gutter = false; _rest = 0f; _first = Standing; float a = Aim * Mathf.Deg2Rad; _ballGo = new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * _s.ballSpeed; return Event.Threw;
            }
            Event what = Event.None; for (_left += dt; _left >= Tick4; _left -= Tick4) if (Step(stick)) what |= Event.Hit;
            bool still = BallAt.y > Long; for (int i = 0; i < Pins; i++) if (!Gone[i]) still &= _go[i].sqrMagnitude < 0.04f; _rest = still ? _rest + dt : 0f; if (_rest < 0.7f) return what; return what | Settle();
        }

        private bool Step(float stick)
        {
            bool hit = false; if (BallAt.y <= Long) { if (!Gutter && BallAt.y < Head - 1f) _ballGo.x += stick * _s.bend * Tick4; BallAt += _ballGo * Tick4; if (!Gutter && Mathf.Abs(BallAt.x) > Half) { Gutter = true; _ballGo = new Vector2(0f, _s.ballSpeed * 0.8f); BallAt = new Vector2(Mathf.Sign(BallAt.x) * (Half + Ball), BallAt.y); } }
            for (int i = 0; i < Pins; i++)
            {
                if (Gone[i]) continue; if (Down[i] >= 0f) { Down[i] += Tick4; float v = _go[i].magnitude; _go[i] *= v > 0f ? Mathf.Max(0f, v - Slows * Tick4) / v : 0f; At[i] += _go[i] * Tick4; }
                if (!Gutter && BallAt.y <= Long) { Vector2 d = At[i] - BallAt; float near = Ball + Pin; if (d.sqrMagnitude < near * near) { Vector2 n = d.normalized; float v = Vector2.Dot(_ballGo - _go[i], n); if (v > 0f) { float push = 1.75f * v / (1f + 1f / Heavy); _go[i] += n * push; _ballGo -= n * (push / Heavy); if (_ballGo.y < 3f) _ballGo.y = 3f; hit |= Fell(i); } } }
                // a pin that has fallen reaches further than one that stands
                for (int j = i + 1; j < Pins; j++) { if (Gone[j] || (Down[i] < 0f && Down[j] < 0f)) continue; Vector2 d = At[j] - At[i]; float near = Pin * 2f + (Down[i] > 0.08f != Down[j] > 0.08f ? Lying : 0f); if (d.sqrMagnitude >= near * near || d.sqrMagnitude < 1e-6f) continue; Vector2 n = d.normalized; float v = Vector2.Dot(_go[i] - _go[j], n); if (v <= 0.3f) continue; float push = v * 0.85f; _go[i] -= n * push; _go[j] += n * push; hit |= Fell(i) | Fell(j); }
            }
            return hit;
        }
        private bool Fell(int i) { if (Down[i] >= 0f) return false; Down[i] = 0f; Falls[i] = _go[i].sqrMagnitude > 0.001f ? _go[i].normalized : Vector2.up; return true; }

        private Event Settle()
        {
            Rolls = false; int got = _first - Standing; _throws.Add(got); BallAt = new Vector2(Line, 0f); bool last = Frame == _s.frames - 1; int from = Begins(Frame), n = _throws.Count - from; Event what = Event.Ready;
            bool all = Standing == 0; if (all) what |= _first == Pins ? Event.Strike : Event.Spare;
            bool done = last ? n == 3 || (n == 2 && _throws[from] + _throws[from + 1] < Pins) : n == 2 || all; if (done) Frame++; if (done || all) Set(); else for (int i = 0; i < Pins; i++) if (Down[i] >= 0f) Gone[i] = true;
            return Over ? what | Event.Over : what;
        }
        private int Begins(int frame) { int at = 0; for (int f = 0; f < frame; f++) at += _throws[at] == Pins ? 1 : 2; return at; }
        /// <summary>A strike counts the next two balls as well, a spare the next one; the last frame has up to three balls.</summary>
        public int Points { get { int sum = 0, at = 0; int T(int i) => i < _throws.Count ? _throws[i] : 0; for (int f = 0; f < _s.frames; f++) { if (f == _s.frames - 1) return sum + T(at) + T(at + 1) + T(at + 2); if (T(at) == Pins) { sum += Pins + T(at + 1) + T(at + 2); at++; } else { int two = T(at) + T(at + 1); sum += two == Pins ? Pins + T(at + 2) : two; at += 2; } } return sum; } }
        /// <summary>For the checks: the points of balls that are given.</summary>
        public static int Count(BowlSettings s, params int[] balls) { var r = new BowlRun(s); r._throws.AddRange(balls); return r.Points; }
    }
}
