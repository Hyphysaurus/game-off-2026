using System;
using System.Collections.Generic;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>The rules of the toy tank battle (D-0428), without any Unity object: x to the right, y away. Shells bounce off
    /// walls once. Enemies only hurt the player, the player only them.</summary>
    public sealed class TankBattle
    {
        public const float Radius = 3.3f, ShellRadius = 0.5f, Muzzle = 5.2f;

        public sealed class Tank
        {
            public Vector2 Pos; public float Heading, Turret;   // degrees, 0 is away, clockwise
            public bool Alive, Mine, Still; public int Hits;
            internal float Cool, Safe, Error, Think; internal Vector2 Goal;
            public bool Safe_ => Safe > 0f;
        }
        public sealed class Shell { public Vector2 Pos, Go; public int Bounces; public bool Mine, Alive; }

        private readonly TankSettings _s;
        private readonly System.Random _dice;
        private readonly Rect[] _walls;
        private float _pause;
        public readonly Vector2 Half;
        public readonly List<Tank> Tanks = new List<Tank>();   // the first is the player's
        public readonly List<Shell> Shells = new List<Shell>();
        public int Wave { get; private set; }
        public bool Won { get; private set; }
        public bool Lost => !Me.Alive;
        public bool Over => Won || Lost;
        public Tank Me => Tanks[0];
        public event Action<Vector2> Fired, Bounced;
        public event Action<Tank> Struck;
        public event Action NewWave;

        public TankBattle(TankSettings s, Vector2 half, Rect[] walls, int seed)
        {
            _s = s; Half = half; _walls = walls; _dice = new System.Random(seed);
            Tanks.Add(new Tank { Pos = new Vector2(-half.x + 7f, -half.y + 7f), Heading = 45f, Turret = 45f, Alive = true, Mine = true, Hits = s.hits });
            Next(0);
        }

        private float Roll(float a, float b) => a + (float)_dice.NextDouble() * (b - a);
        public static Vector2 Way(float degrees) { float a = degrees * Mathf.Deg2Rad; return new Vector2(Mathf.Sin(a), Mathf.Cos(a)); }
        public static float Angle(Vector2 way) => Mathf.Atan2(way.x, way.y) * Mathf.Rad2Deg;

        private void Next(int wave)
        {
            Wave = wave;
            Tanks.RemoveRange(1, Tanks.Count - 1);
            Shells.Clear();
            int still = _s.waves[wave].x, all = still + _s.waves[wave].y;
            for (int i = 0; i < all; i++)
            {
                // the place furthest from the player and from the others out of a handful
                Vector2 best = Vector2.zero; float far = -1f;
                for (int k = 0; k < 24; k++)
                {
                    Vector2 p = Free();
                    float near = (p - Me.Pos).magnitude * 0.6f;
                    for (int j = 1; j < Tanks.Count; j++) near = Mathf.Min(near, (p - Tanks[j].Pos).magnitude);
                    if (near > far) { far = near; best = p; }
                }
                Tanks.Add(new Tank { Pos = best, Goal = best, Alive = true, Hits = 1, Still = i < still, Heading = 180f, Turret = 180f, Cool = Roll(1.5f, 3f) });
            }
            Me.Safe = _s.safeSeconds;
            NewWave?.Invoke();
        }

        private Vector2 Free()
        {
            for (int k = 0; k < 60; k++)
            {
                var p = new Vector2(Roll(-Half.x + Radius + 1f, Half.x - Radius - 1f), Roll(-Half.y + Radius + 1f, Half.y - Radius - 1f));
                if ((Out(p) - p).sqrMagnitude < 1e-6f) return p;
            }
            return Vector2.zero;
        }

        /// <summary>The nearest place to p where a tank touches no wall.</summary>
        private Vector2 Out(Vector2 p)
        {
            foreach (Rect w in _walls)
            {
                var near = new Vector2(Mathf.Clamp(p.x, w.xMin, w.xMax), Mathf.Clamp(p.y, w.yMin, w.yMax));
                Vector2 d = p - near; float m = d.magnitude;
                if (m >= Radius) continue;
                p = m > 1e-4f ? near + d / m * Radius : new Vector2(p.x, w.yMax + Radius);
            }
            p.x = Mathf.Clamp(p.x, -Half.x + Radius, Half.x - Radius); p.y = Mathf.Clamp(p.y, -Half.y + Radius, Half.y - Radius);
            return p;
        }

        /// <summary>Nothing stands between two points for a shell.</summary>
        public bool Clear(Vector2 a, Vector2 b)
        {
            int n = Mathf.CeilToInt((b - a).magnitude / 0.4f);
            for (int i = 0; i <= n; i++)
            {
                Vector2 p = Vector2.Lerp(a, b, n == 0 ? 0f : i / (float)n);
                foreach (Rect w in _walls) if (p.x > w.xMin - ShellRadius && p.x < w.xMax + ShellRadius && p.y > w.yMin - ShellRadius && p.y < w.yMax + ShellRadius) return false;
            }
            return true;
        }

        public void Tick(float dt, Vector2 drive, float aim, bool fire)
        {
            dt = Mathf.Min(dt, 0.05f);
            while (dt > 0f && !Over) { Step(Mathf.Min(dt, 1f / 120f), drive, aim, fire); dt -= 1f / 120f; }
        }

        private void Step(float dt, Vector2 drive, float aim, bool fire)
        {
            foreach (Tank t in Tanks) { t.Cool -= dt; t.Safe -= dt; }
            Drive(Me, drive, _s.speed, _s.turnSpeed, dt);
            Me.Turret = Mathf.MoveTowardsAngle(Me.Turret, aim, _s.turretSpeed * dt);
            int flying = 0; foreach (Shell sh in Shells) if (sh.Mine) flying++;
            if (fire && Me.Cool <= 0f && flying < _s.shells) { Fire(Me); Me.Cool = _s.reload; }
            for (int i = 1; i < Tanks.Count; i++) if (Tanks[i].Alive) Think(Tanks[i], dt);
            for (int i = 0; i < Tanks.Count; i++)
                for (int j = i + 1; j < Tanks.Count; j++)
                {
                    if (!Tanks[i].Alive || !Tanks[j].Alive) continue;
                    Vector2 d = Tanks[j].Pos - Tanks[i].Pos; float m = d.magnitude;
                    if (m >= Radius * 2f || m < 1e-4f) continue;
                    Vector2 push = d / m * ((Radius * 2f - m) * 0.5f);
                    Tanks[i].Pos = Out(Tanks[i].Pos - push); Tanks[j].Pos = Out(Tanks[j].Pos + push);
                }
            for (int i = Shells.Count - 1; i >= 0; i--) { Fly(Shells[i], dt); if (!Shells[i].Alive) Shells.RemoveAt(i); if (Over) return; }
            for (int i = 1; i < Tanks.Count; i++) if (Tanks[i].Alive) return;
            if ((_pause += dt) < _s.betweenWaves) return;   // the last one has time to fall over
            _pause = 0f;
            if (Wave + 1 < _s.waves.Length) Next(Wave + 1); else Won = true;
        }

        private void Drive(Tank t, Vector2 way, float speed, float turn, float dt)
        {
            float how = Mathf.Min(1f, way.magnitude);
            if (how < 0.15f) return;
            float want = Angle(way);
            t.Heading = Mathf.MoveTowardsAngle(t.Heading, want, turn * dt);
            float straight = Mathf.Max(0f, Mathf.Cos(Mathf.DeltaAngle(t.Heading, want) * Mathf.Deg2Rad));
            t.Pos = Out(t.Pos + Way(t.Heading) * (speed * how * straight * dt));
        }

        private void Think(Tank t, float dt)
        {
            Vector2 to = Me.Pos - t.Pos;
            t.Turret = Mathf.MoveTowardsAngle(t.Turret, Angle(to) + t.Error, _s.enemyTurretSpeed * dt);
            if (!t.Still)
            {
                t.Think -= dt;
                if (t.Think <= 0f || (t.Goal - t.Pos).magnitude < 2f) { t.Goal = Free(); t.Think = Roll(2f, 4.5f); }
                Drive(t, t.Goal - t.Pos, _s.enemySpeed, 150f, dt);
            }
            if (t.Cool > 0f || Mathf.Abs(Mathf.DeltaAngle(t.Turret, Angle(to) + t.Error)) > 3f || !Clear(t.Pos + Way(t.Turret) * Muzzle, Me.Pos)) return;
            Fire(t);
            t.Cool = Roll(_s.enemyReload.x, _s.enemyReload.y); t.Error = Roll(-_s.enemyError, _s.enemyError);
        }

        private void Fire(Tank t)
        {
            Vector2 way = Way(t.Turret), from = t.Pos + way * Muzzle;
            // a barrel through a wall does not shoot through it
            if (!Clear(t.Pos, from) || Mathf.Abs(from.x) > Half.x || Mathf.Abs(from.y) > Half.y) from = t.Pos;
            Shells.Add(new Shell { Pos = from, Go = way * _s.shellSpeed, Bounces = _s.bounces, Mine = t.Mine, Alive = true });
            Fired?.Invoke(from);
        }

        private void Fly(Shell s, float dt)
        {
            Vector2 p = s.Pos + s.Go * dt; bool turnX = Mathf.Abs(p.x) > Half.x - ShellRadius, turnY = Mathf.Abs(p.y) > Half.y - ShellRadius;
            foreach (Rect w in _walls)
            {
                if (p.x <= w.xMin - ShellRadius || p.x >= w.xMax + ShellRadius || p.y <= w.yMin - ShellRadius || p.y >= w.yMax + ShellRadius) continue;
                bool fromSide = s.Pos.x <= w.xMin - ShellRadius || s.Pos.x >= w.xMax + ShellRadius;
                if (fromSide) turnX = true; else turnY = true;
            }
            if (turnX || turnY)
            {
                if (s.Bounces-- <= 0) { s.Alive = false; return; }
                if (turnX) s.Go.x = -s.Go.x;
                if (turnY) s.Go.y = -s.Go.y;
                Bounced?.Invoke(s.Pos);
                return;
            }
            s.Pos = p;
            foreach (Tank t in Tanks)
            {
                if (!t.Alive || t.Mine == s.Mine || (t.Pos - p).magnitude > Radius + ShellRadius) continue;
                s.Alive = false;
                if (t.Safe > 0f) return;
                t.Hits--; t.Safe = _s.safeSeconds; if (t.Hits <= 0) t.Alive = false;
                Struck?.Invoke(t);
                return;
            }
        }

        /// <summary>The nearest living enemy in plain sight, or null.</summary>
        public Tank Seen()
        {
            Tank best = null; float near = float.MaxValue;
            for (int i = 1; i < Tanks.Count; i++)
            {
                float d = (Tanks[i].Pos - Me.Pos).magnitude;
                if (Tanks[i].Alive && d < near && Clear(Me.Pos, Tanks[i].Pos)) { near = d; best = Tanks[i]; }
            }
            return best;
        }
    }
}
