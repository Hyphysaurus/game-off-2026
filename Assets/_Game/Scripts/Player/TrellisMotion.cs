using System;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The way of a body on a trellis, as sums only (TrellisClimber moves the player by it; a check can run it without Play). It holds a place on the lattice,
    /// along and aside, and slides that by the stick: up a wall while pushing at it, and any way under a roof. The feet follow from the place: in front of a
    /// wall, hanging under a roof, and evenly from the one to the other round the bend. World units; Scale is the body's size.
    /// </summary>
    public sealed class TrellisMotion
    {
        /// <summary>Speeds and lengths, the climber's own units.</summary>
        [Serializable]
        public sealed class Numbers
        {
            [Tooltip("Along the lattice; and with Sprint.")] [Min(0.1f)] public float speed = 7f;
            [Min(0.1f)] public float fast = 10f;
            [Tooltip("How soon it is that fast.")] [Min(1f)] public float gathers = 45f;
            [Tooltip("The hands over the feet: on a wall, and hanging under a roof.")] [Min(0.3f)] public float handsHigh = 1.54f;
            [Min(0.3f)] public float hang = 2.15f;
            [Tooltip("The middle of the body off a wall.")] [Min(0.1f)] public float off = 0.42f;
            [Tooltip("So near an edge or a hole it stops.")] [Min(0f)] public float edge = 0.25f;
            [Tooltip("The stick keeps its meaning round the bend until it is let go, or turned this far (degrees).")] [Range(10f, 120f)] public float turned = 40f;
        }

        private readonly Numbers _s; private bool _kept; private Vector2 _keptStick, _keptWay; private float _surge; private Vector2 _surgeWay;
        public TrellisMotion(Numbers numbers) { _s = numbers; }

        public float Scale = 1f;
        public TrellisShape On { get; private set; }
        public float Along { get; private set; }
        public float Aside { get; private set; }
        /// <summary>Speed: x along, y aside.</summary>
        public Vector2 Speed { get; private set; }
        /// <summary>From 0 on an upright wall to 1 under a flat roof.</summary>
        public float Roof { get; private set; }
        /// <summary>Hanging, more than climbing.</summary>
        public bool Hangs { get; private set; }
        /// <summary>Where the stick wants to go, x along and y aside, at most 1 long.</summary>
        public Vector2 Wants { get; private set; }

        public Vector3 Place => On.At(Along, Aside);
        public Vector3 Out => On.Out(Along);
        /// <summary>Its speed in the world.</summary>
        public Vector3 Going => On.On(Along) * Speed.x + On.Across * Speed.y;

        public void Take(TrellisShape on, float along, float aside, Vector3 came)
        {
            On = on; Along = along; Aside = aside; _kept = false; _surge = 0f; Look(); Hangs = Roof > 0.7f; Vector2 v = new Vector2(Vector3.Dot(came, on.On(along)), Vector3.Dot(came, on.Across)); Speed = Vector2.ClampMagnitude(v, _s.fast * Scale); Wants = Vector2.zero;
        }

        private void Look() => Roof = Mathf.Clamp01(-On.Out(Along).y);

        /// <summary>Where the feet are for a place on a lattice.</summary>
        public Vector3 Feet(TrellisShape on, float along, float aside)
        {
            Vector3 n = on.Out(along); float roof = Mathf.Clamp01(-n.y); n.y = 0f; return on.At(along, aside) + n * (_s.off * Scale) + Vector3.down * (Mathf.Lerp(_s.handsHigh, _s.hang, roof) * Scale);
        }

        /// <param name="stick">As the hand holds it; <paramref name="wish"/>: the same in the world, flat, at most 1 long.</param>
        public void Step(Vector2 stick, Vector3 wish, bool run, float dt)
        {
            Vector2 want = Meant(wish); float push = Mathf.Min(1f, stick.magnitude);
            if (_kept) { if (push > 0.3f && Vector2.Angle(stick, _keptStick) < _s.turned) want = _keptWay * push; else _kept = false; }
            Wants = Vector2.ClampMagnitude(want, 1f);
            if (_surge > 0f) { _surge -= dt; Speed = _surgeWay; } else Speed = Vector2.MoveTowards(Speed, Wants * ((run ? _s.fast : _s.speed) * Scale), _s.gathers * Scale * dt);

            // one way after the other: along the rim of a hole it slides on
            for (float left = Mathf.Min(dt, 0.1f); left > 1e-6f;)
            {
                float h = Mathf.Min(left, 1f / 60f), edge = _s.edge * Scale; left -= h; Vector2 v = Speed;
                float to = Along + v.x * h; if (v.x != 0f && !May(to + Mathf.Sign(v.x) * edge, Aside)) { v.x = 0f; to = Along; } Along = to;
                float side = Aside + v.y * h; if (v.y != 0f && !May(Along, side + Mathf.Sign(v.y) * edge)) { v.y = 0f; side = Aside; } Aside = side; Speed = v;
            }
            Look(); bool was = Hangs; Hangs = Hangs ? Roof > 0.6f : Roof > 0.75f;
            if (Hangs != was && push > 0.3f && !_kept && Wants.sqrMagnitude > 0.01f) { _kept = true; _keptStick = stick; _keptWay = Wants.normalized; }   // round the bend "at the wall" becomes "away from it": the stick stays "on"
        }

        /// <summary>On a wall at it is up; under a roof it is where the stick points.</summary>
        private Vector2 Meant(Vector3 wish)
        {
            float aside = Vector3.Dot(wish, On.Across); if (!Hangs) { Vector3 n = On.Out(Along); n.y = 0f; return new Vector2(-Vector3.Dot(wish, n.normalized), aside); }
            Vector3 t = On.On(Along); t.y = 0f; return new Vector2(Vector3.Dot(wish, t.normalized), aside);
        }

        private bool May(float along, float aside) => On.Holds(along, aside);

        /// <summary>A leap on the lattice, the way the stick is held (up without one).</summary>
        public void Surge(float far, float seconds) { Vector2 way = Wants.sqrMagnitude > 0.05f ? Wants.normalized : Vector2.right; _surge = seconds; _surgeWay = way * (far * Scale / Mathf.Max(0.05f, seconds)); }
        public bool Surges => _surge > 0f;

        /// <summary>The place whose feet are nearest to these. <paramref name="far"/>: how far off they are.</summary>
        public bool Nearest(TrellisShape on, Vector3 feet, out float along, out float aside, out float far)
        {
            along = aside = 0f; far = float.MaxValue; float edge = _s.edge * Scale, most = on.Wide * 0.5f - edge; Vector3 middle = on.At(0f, 0f); float u = Mathf.Clamp(Vector3.Dot(feet - middle, on.Across), -most, most);
            for (float a = edge; a <= on.Length - edge; a += 0.15f * Scale) { if (!on.Holds(a, u)) continue; float d = (Feet(on, a, u) - feet).magnitude; if (d < far) { far = d; along = a; aside = u; } }
            return far < float.MaxValue;
        }
    }
}
