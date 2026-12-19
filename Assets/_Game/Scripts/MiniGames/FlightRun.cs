using UnityEngine;

namespace ShiftJam
{
    /// <summary>The helicopter's flight and the ring course (D-0437). It asks the room what is in the way through
    /// <see cref="Look"/>, so the checks can fly the real room too.</summary>
    public sealed class FlightRun
    {
        /// <summary>Is something in the way of this move? How much of it is free, and which way the thing faces.</summary>
        public delegate bool Look(Vector3 from, Vector3 move, out float free, out Vector3 face);

        private readonly FlightSettings _s;
        private readonly Vector3[] _rings, _ways;
        private readonly Look _look;
        private Vector3 _speed;
        private float _turnSpeed;
        public Vector3 At { get; private set; }
        public float Heading { get; private set; }
        public Vector3 Speed => _speed;
        public float TurnSpeed => _turnSpeed;
        public int Next { get; private set; }
        public float Seconds { get; private set; }
        public int Bumps { get; private set; }
        /// <summary>How hard it bumped in the last tick.</summary>
        public float Bump { get; private set; }
        public bool Done => Next >= _rings.Length;
        public Vector3 Ahead => Quaternion.Euler(0f, Heading, 0f) * Vector3.forward;

        public FlightRun(FlightSettings s, Vector3 at, float heading, Vector3[] rings, Vector3[] ways, Look look)
        { _s = s; At = at; Heading = heading; _rings = rings; _ways = ways; _look = look; }

        public void Tick(float dt, Vector2 stick, bool climb)
        {
            Bump = 0f;
            if (Done) return;
            dt = Mathf.Min(dt, 0.05f);
            Seconds += dt;
            _turnSpeed = Mathf.Lerp(_turnSpeed, stick.x * _s.turn, 1f - Mathf.Exp(-_s.turnQuickness * dt));
            Heading = Mathf.Repeat(Heading + _turnSpeed * dt, 360f);
            Vector3 want = Ahead * (stick.y > 0f ? stick.y * _s.speed : stick.y * _s.back);
            Vector3 flat = Vector3.Lerp(new Vector3(_speed.x, 0f, _speed.z), want, 1f - Mathf.Exp(-_s.quickness * dt));
            float up = Mathf.Lerp(_speed.y, climb ? _s.climb : -_s.sink, 1f - Mathf.Exp(-_s.climbQuickness * dt));
            _speed = new Vector3(flat.x, up, flat.z);

            Vector3 was = At, move = _speed * dt;
            for (int i = 0; i < 3 && move.sqrMagnitude > 1e-8f; i++)
            {
                if (!_look(At, move, out float free, out Vector3 face)) { At += move; break; }
                At += move * Mathf.Clamp01(free);
                float into = -Vector3.Dot(_speed, face);
                if (into > 0f)
                {
                    bool floor = face.y > 0.7f;   // coming to rest on something is no bump
                    _speed += face * (into * (floor ? 1f : 1.35f));
                    if (!floor && into > 6f) { Bump = Mathf.Max(Bump, into); Bumps++; }
                }
                move = Vector3.ProjectOnPlane(move * (1f - Mathf.Clamp01(free)), face) + face * 0.01f;
            }

            Vector3 ring = _rings[Next], way = _ways[Next];
            float a = Vector3.Dot(was - ring, way), b = Vector3.Dot(At - ring, way);
            if (a * b > 0f || Mathf.Approximately(a, b)) return;
            if ((Vector3.Lerp(was, At, a / (a - b)) - ring).magnitude <= _s.ringReach) Next++;
        }

        /// <summary>A pilot for the checks: turns to the next ring, slows when it points elsewhere, climbs when it is higher.</summary>
        public (Vector2, bool) Robot(float skill)
        {
            Vector3 to = _rings[Mathf.Min(Next, _rings.Length - 1)] - At; Vector3 way = _ways[Mathf.Min(Next, _ways.Length - 1)];
            if (Vector3.Dot(to, way) > 14f) to -= way * 10f;   // in from the front
            float off = Mathf.DeltaAngle(Heading, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg), far = new Vector2(to.x, to.z).magnitude;
            float go = Mathf.Abs(off) < 25f ? 1f : Mathf.Abs(off) < 60f ? 0.4f : 0f;
            if (far < 14f && Mathf.Abs(to.y) > 7f) go = 0f;
            return (new Vector2(Mathf.Clamp(off / 22f, -1f, 1f), go * skill), to.y + _speed.y * -0.25f > 0f);
        }
    }
}
