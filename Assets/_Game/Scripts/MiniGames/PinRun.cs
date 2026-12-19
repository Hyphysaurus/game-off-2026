using System;
using System.Collections.Generic;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Where everything on the pinball table is (D-0470): x from -5 to 5, y from the player (0) up the table. The lander
    /// builds the table from this, the rules bounce the ball off it, so they cannot disagree.</summary>
    public static class PinTable
    {
        public struct Wall { public Vector2 A, B; public Wall(float ax, float ay, float bx, float by) { A = new Vector2(ax, ay); B = new Vector2(bx, by); } }
        public const float Ball = 0.3f, Bumper = 0.8f, Target = 0.35f, Flipper = 1.9f, FlipperThick = 0.18f, Rest = -25f * Mathf.Deg2Rad, Up = 30f * Mathf.Deg2Rad, High = 18f;
        public static readonly Wall[] Walls = MakeWalls();
        /// <summary>Shuts the plunger's lane once the ball is out of it.</summary>
        public static readonly Wall Gate = new Wall(4f, 12f, 5f, 13f);
        public static readonly Wall[] Slings = { new Wall(-3.9f, 6.6f, -3f, 4.9f), new Wall(2.9f, 6.6f, 2f, 4.9f) };
        public static readonly Vector2[] Bumpers = { new Vector2(-2.2f, 11.2f), new Vector2(1.2f, 11.2f), new Vector2(-0.5f, 8.9f) };
        public static readonly Vector2[] Targets = { new Vector2(-4.8f, 7.6f), new Vector2(-4.8f, 8.9f), new Vector2(-4.8f, 10.2f), new Vector2(3.8f, 7.6f), new Vector2(3.8f, 8.9f), new Vector2(3.8f, 10.2f) };
        public static readonly Vector2[] Pivots = { new Vector2(-2.9f, 2.6f), new Vector2(1.9f, 2.6f) };

        private static Wall[] MakeWalls()
        {
            var all = new List<Wall> { new Wall(-5f, 4.2f, -5f, 13f), new Wall(5f, 0f, 5f, 13f), new Wall(4f, 0f, 4f, 12f), new Wall(-5f, 4.2f, -2.9f, 2.75f), new Wall(4f, 4.2f, 1.9f, 2.75f) };
            for (int i = 0; i < 16; i++) { float a = Mathf.PI * i / 16f, b = Mathf.PI * (i + 1) / 16f; all.Add(new Wall(5f * Mathf.Cos(a), 13f + 5f * Mathf.Sin(a), 5f * Mathf.Cos(b), 13f + 5f * Mathf.Sin(b))); }
            return all.ToArray();
        }
    }

    /// <summary>A game of pinball (D-0470), no scene objects and no engine physics: the same anywhere, at any frame rate.</summary>
    public sealed class PinRun
    {
        [Flags] public enum Heard { None = 0, Shot = 1, Bump = 2, Target = 4, Drained = 8, All = 16 }
        private const float Step = 1f / 480f, Fastest = 30f;
        private readonly PinSettings _s;
        private readonly System.Random _dice;
        private readonly bool[] _press = new bool[2];
        private Vector2 _at, _go;
        private float _rest, _still;
        private bool _lane;
        public readonly bool[] Down = new bool[PinTable.Targets.Length];
        /// <summary>The flippers' angles, seen from their own side.</summary>
        public readonly float[] Angle = { PinTable.Rest, PinTable.Rest };
        /// <summary>The bumper hit last, for its blink.</summary>
        public int Bumped { get; private set; } = -1;
        public Vector2 Ball => _at;
        public Vector2 Speed => _go;
        public bool Waiting { get; private set; }
        public int Points { get; private set; }
        public int Left { get; private set; }
        public bool Over { get; private set; }

        public PinRun(PinSettings s, int seed) { _s = s; _dice = new System.Random(seed); Left = s.balls; Lay(); }
        private void Lay() { _at = new Vector2(4.5f, 0.4f); _go = Vector2.zero; _lane = Waiting = true; _still = 0f; }
        private float Dice(float a, float b) => a + (float)_dice.NextDouble() * (b - a);

        public Heard Tick(float dt, bool left, bool right, bool shoot)
        {
            Heard heard = Heard.None; if (Over) return heard; _press[0] = left; _press[1] = right;
            if (Waiting && shoot) { Waiting = false; Left--; _go = new Vector2(0f, Dice(_s.plunger.x, _s.plunger.y)); heard |= Heard.Shot; }
            for (_rest += Mathf.Min(dt, 0.05f); _rest >= Step; _rest -= Step) heard |= Small();
            return heard;
        }

        private Heard Small()
        {
            Heard heard = Heard.None; float spin0 = Turn(0), spin1 = Turn(1); if (Waiting || Over) return heard;
            _go.y -= _s.pull * Step; _at += _go * Step; if (_lane && _at.x < 3.7f) _lane = false;
            foreach (PinTable.Wall w in PinTable.Walls) Hit(Near(w.A, w.B), PinTable.Ball, 0.45f, Vector2.zero, 0f); if (!_lane) Hit(Near(PinTable.Gate.A, PinTable.Gate.B), PinTable.Ball, 0.45f, Vector2.zero, 0f);
            foreach (PinTable.Wall w in PinTable.Slings) { bool hard = _go.sqrMagnitude > 4f; if (Hit(Near(w.A, w.B), PinTable.Ball, 0.5f, Vector2.zero, hard ? _s.slingKick : 0f) && hard) { Points += _s.sling; heard |= Heard.Bump; } }
            for (int i = 0; i < PinTable.Bumpers.Length; i++) if (Hit(PinTable.Bumpers[i], PinTable.Bumper + PinTable.Ball, 0.6f, Vector2.zero, _s.bumperKick)) { Points += _s.bumper; Bumped = i; heard |= Heard.Bump; }
            for (int i = 0; i < Down.Length; i++)
            {
                if (Down[i] || !Hit(PinTable.Targets[i], PinTable.Target + PinTable.Ball, 0.5f, Vector2.zero, 0f)) continue;
                Down[i] = true; Points += _s.target; heard |= Heard.Target; if (Array.TrueForAll(Down, d => d)) { Points += _s.allTargets; Array.Clear(Down, 0, Down.Length); heard |= Heard.All; }
            }
            for (int s = 0; s < 2; s++)
            {
                float side = s == 0 ? 1f : -1f, spin = (s == 0 ? spin0 : spin1) * side; Vector2 pivot = PinTable.Pivots[s], near = Near(pivot, pivot + new Vector2(side * Mathf.Cos(Angle[s]), Mathf.Sin(Angle[s])) * PinTable.Flipper), arm = near - pivot;
                Hit(near, PinTable.Ball + PinTable.FlipperThick, 0.35f, new Vector2(-spin * arm.y, spin * arm.x), 0f);
            }
            _go = Vector2.ClampMagnitude(_go, Fastest); _still = _go.sqrMagnitude < 0.16f ? _still + Step : 0f; if (_still > 2f) { _still = 0f; _go += new Vector2(Dice(-4f, 4f), 5f); }   // it never stays stuck
            if (_lane) { if (_go.y < 0f && _at.y < 0.4f) { _at = new Vector2(4.5f, 0.4f); _go = new Vector2(0f, Dice(_s.plunger.x, _s.plunger.y)); } return heard; }
            if (_at.y > 0.3f) return heard;
            heard |= Heard.Drained; if (Left > 0) Lay(); else Over = true; return heard;
        }

        private float Turn(int s) { float was = Angle[s]; Angle[s] = Mathf.MoveTowards(was, _press[s] ? PinTable.Up : PinTable.Rest, (_press[s] ? _s.flipUp : _s.flipDown) * Step); return (Angle[s] - was) / Step; }
        private Vector2 Near(Vector2 a, Vector2 b) { Vector2 d = b - a; return a + d * Mathf.Clamp01(Vector2.Dot(_at - a, d) / d.sqrMagnitude); }

        private bool Hit(Vector2 near, float apart, float bounce, Vector2 moving, float kick)
        {
            Vector2 off = _at - near; float far = off.magnitude; if (far >= apart || far < 0.00001f) return false;
            Vector2 n = off / far; _at = near + n * apart; float into = Vector2.Dot(_go - moving, n); if (into >= 0f) return false;
            _go -= n * ((1f + bounce) * into); float away = Vector2.Dot(_go, n); if (away < kick) _go += n * (kick - away); return true;
        }
    }
}
