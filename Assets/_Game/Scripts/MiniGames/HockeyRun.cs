using UnityEngine;

namespace ShiftJam
{
    /// <summary>The puck table's rules (D-0435), no Unity objects. The player has the near half (y under 0), the house the far
    /// one. Each pusher keeps to its half.</summary>
    public sealed class HockeyRun
    {
        private readonly HockeySettings _s;
        private readonly System.Random _dice;
        public Vector2 Puck { get; private set; }
        public Vector2 Speed { get; private set; }
        public Vector2 Mine { get; private set; }
        public Vector2 Its { get; private set; }
        public int MyGoals { get; private set; }
        public int ItsGoals { get; private set; }
        public bool Over => MyGoals >= _s.goals || ItsGoals >= _s.goals;
        /// <summary>What happened in the last tick, for the sounds: how hard a pusher or a wall was hit; 1 my goal, -1 its goal.</summary>
        public float Hit { get; private set; }
        public float Wall { get; private set; }
        public int Goal { get; private set; }
        private Vector2 _mineSpeed, _itsSpeed, _myError, _itsError;
        private float _wait, _still, _errorAt, _clock;

        public HockeyRun(HockeySettings s, int seed)
        {
            _s = s; _dice = new System.Random(seed);
            Mine = new Vector2(0f, -s.half.y + 5f); Its = new Vector2(0f, s.half.y - 5f);
            Face(-1f);
        }

        /// <summary>The puck lies still on one side.</summary>
        private void Face(float side) { Puck = new Vector2(0f, side * _s.half.y * 0.35f); Speed = Vector2.zero; _wait = _s.wait; _still = 0f; }

        /// <param name="stick">Which way my pusher goes, or:</param>
        /// <param name="to">where it wants to be (the mouse), when <paramref name="point"/>.</param>
        public void Tick(float dt, Vector2 stick, Vector2 to, bool point)
        {
            Hit = Wall = 0f; Goal = 0;
            if (Over) return;
            dt = Mathf.Min(dt, 0.1f); int steps = Mathf.CeilToInt(dt / 0.004f);
            for (int i = 0; i < steps && Goal == 0; i++) Step(dt / steps, stick, to, point);
        }

        private void Step(float dt, Vector2 stick, Vector2 to, bool point)
        {
            _clock += dt;
            if (_clock >= _errorAt) { _errorAt = _clock + 0.45f; _itsError = Off(); _myError = Off(); }
            Vector2 want = point ? Vector2.ClampMagnitude((to - Mine) / 0.03f, _s.mySpeed) : Vector2.ClampMagnitude(stick, 1f) * (_s.mySpeed * 0.75f);
            _mineSpeed = Vector2.MoveTowards(_mineSpeed, want, 900f * dt);
            Mine = Move(Mine, ref _mineSpeed, dt, -1f);
            Vector2 go = Think(Its, Puck, Speed, 1f, _itsError);
            _itsSpeed = Vector2.MoveTowards(_itsSpeed, Vector2.ClampMagnitude((go - Its) / 0.05f, _s.itsSpeed), 260f * dt);
            Its = Move(Its, ref _itsSpeed, dt, 1f);
            if (_wait > 0f) { _wait -= dt; return; }

            Speed *= Mathf.Exp(-_s.drag * dt);
            Puck += Speed * dt;
            Push(Mine, _mineSpeed); Push(Its, _itsSpeed);
            Speed = Vector2.ClampMagnitude(Speed, _s.topSpeed);
            Vector2 p = Puck, v = Speed; float side = _s.half.x - _s.puck, end = _s.half.y - _s.puck;
            if (Mathf.Abs(p.x) > side) { p.x = Mathf.Sign(p.x) * side; if (v.x * p.x > 0f) { Wall = Mathf.Max(Wall, Mathf.Abs(v.x)); v.x *= -_s.bounce; } }
            bool mouth = Mathf.Abs(p.x) < _s.goalHalf - _s.puck * 0.6f;
            if (Mathf.Abs(p.y) > _s.half.y + _s.puck * 0.5f) { Scored(p.y > 0f); return; }
            if (Mathf.Abs(p.y) > end && !mouth)
            {
                if (Mathf.Abs(p.y) > _s.half.y - 0.2f) p.x = Mathf.Clamp(p.x, -_s.goalHalf + _s.puck, _s.goalHalf - _s.puck);   // already in the mouth: it stays in
                else { p.y = Mathf.Sign(p.y) * end; if (v.y * p.y > 0f) { Wall = Mathf.Max(Wall, Mathf.Abs(v.y)); v.y *= -_s.bounce; } }
            }
            Puck = p; Speed = v;
            _still = v.magnitude < 1.5f ? _still + dt : 0f;
            if (_still > 6f) Face(p.y > 0f ? -1f : 1f);   // left lying: the other side has it
        }

        private Vector2 Off() => new Vector2((float)_dice.NextDouble() * 2f - 1f, 0f) * _s.itsError;

        private Vector2 Move(Vector2 at, ref Vector2 speed, float dt, float side)
        {
            Vector2 to = at + speed * dt; float r = _s.pusher;
            var kept = new Vector2(Mathf.Clamp(to.x, -_s.half.x + r, _s.half.x - r), side > 0f ? Mathf.Clamp(to.y, r, _s.half.y - r) : Mathf.Clamp(to.y, -_s.half.y + r, -r));
            if (kept.x != to.x) speed.x = 0f;
            if (kept.y != to.y) speed.y = 0f;
            return kept;
        }

        private void Push(Vector2 by, Vector2 speed)
        {
            Vector2 off = Puck - by; float d = off.magnitude, reach = _s.puck + _s.pusher;
            if (d >= reach) return;
            Vector2 n = d > 1e-4f ? off / d : Vector2.up;
            Puck = by + n * reach;
            float into = Vector2.Dot(Speed - speed, n);
            if (into >= 0f) return;
            Speed -= n * (into * 1.85f);
            Hit = Mathf.Max(Hit, -into);
        }

        private void Scored(bool mine)
        {
            if (mine) { MyGoals++; Goal = 1; } else { ItsGoals++; Goal = -1; }
            Face(mine ? 1f : -1f);   // whoever let it in has the puck
        }

        /// <summary>Where a pusher wants to be: behind the puck and through it when it is on its side, else before its goal.</summary>
        private Vector2 Think(Vector2 me, Vector2 puck, Vector2 speed, float side, Vector2 off)
        {
            float py = puck.y * side, my = me.y * side, vy = speed.y * side;   // seen with my goal at the top
            if (py < 0.5f || vy < -14f)
            {
                float meet = puck.x; if (vy > 6f) meet += speed.x * Mathf.Clamp((_s.half.y - 4.5f - py) / vy, 0f, 0.5f);
                return new Vector2(Mathf.Clamp(meet * 0.6f + off.x * 0.6f, -_s.goalHalf, _s.goalHalf), (_s.half.y - 4.5f) * side);
            }
            if (my > py + 1.2f) return new Vector2(puck.x + off.x * 0.5f, (py - 1.5f) * side);             // behind it: through it
            float round = puck.x + (me.x >= puck.x ? 1f : -1f) * (_s.puck + _s.pusher + 0.6f);             // beside it: round it
            return new Vector2(Mathf.Clamp(round, -_s.half.x, _s.half.x), (py + 5f) * side);
        }

        /// <summary>For the checks: plays my side as the house plays its own.</summary>
        public Vector2 Robot() => Think(Mine, Puck, Speed, -1f, _myError);
    }
}
