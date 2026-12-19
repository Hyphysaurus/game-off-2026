using System.Collections.Generic;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>The chickens (D-0458), no scene objects. Flat: the middle of the yard is zero, the pen on the +y side.</summary>
    public sealed class HerdRun
    {
        public sealed class Bird { public Vector2 At, Going, To; public float Rest, Dart; public bool Home, Scared; }
        private readonly HerdSettings _s;
        private readonly System.Random _dice;
        private readonly (Vector2 a, Vector2 b)[] _rails;
        public readonly List<Bird> Birds = new List<Bird>();
        public float Time { get; private set; }
        public int Homes { get; private set; }
        public bool All => Homes == Birds.Count;

        public HerdRun(HerdSettings s, IEnumerable<Vector2> at, int seed)
        {
            _s = s; _dice = new System.Random(seed); foreach (Vector2 p in at) Birds.Add(new Bird { At = p, To = p });
            float h = s.penHalf, f = s.penFrom, g = s.gateHalf, e = s.half;
            _rails = new[] { (new Vector2(-h, f), new Vector2(-h, e)), (new Vector2(h, f), new Vector2(h, e)), (new Vector2(-h, f), new Vector2(-g, f)), (new Vector2(g, f), new Vector2(h, f)) };
        }
        public IReadOnlyList<(Vector2 a, Vector2 b)> Rails => _rails;
        private float R(float a, float b) => a + (float)_dice.NextDouble() * (b - a);
        public bool InPen(Vector2 p, float by) => Mathf.Abs(p.x) < _s.penHalf - by && p.y > _s.penFrom + by;

        /// <param name="toy">Null when nobody is herding.</param>
        /// <returns>How many came home now.</returns>
        public int Tick(float dt, Vector2? toy)
        {
            if (toy != null) Time += dt; int came = 0; float edge = _s.half - 0.7f;
            foreach (Bird b in Birds)
            {
                Vector2 want; float quick = 12f; b.Scared = false;
                Vector2 off = toy != null ? b.At - toy.Value : Vector2.zero; float near = toy != null ? off.magnitude : 99f;
                if (!b.Home && b.Dart > 0f) { b.Dart -= dt; b.Scared = true; want = b.To * _s.dart; quick = 60f; if (b.Dart <= 0f) { b.To = b.At; b.Rest = 0f; } }
                else if (!b.Home && near < _s.fear)
                {
                    b.Scared = true; quick = 30f; want = off.normalized * (_s.run * Mathf.Clamp01((_s.fear - near) / _s.fear * 2.5f)); bool wall = Mathf.Max(Mathf.Abs(b.At.x), Mathf.Abs(b.At.y)) > edge - 0.3f;
                    if (wall && near < _s.pinned) { Vector2 side = new Vector2(-off.y, off.x).normalized * (R(0f, 1f) < 0.5f ? 1f : -1f); Vector2 past = (-off.normalized + side * 1.3f).normalized; b.To = Vector2.Dot(past, -b.At) > 0f ? past : (-b.At).normalized; b.Dart = _s.dartTime; }
                }
                else
                {
                    if ((b.To - b.At).magnitude < 0.3f || b.Rest < -6f)
                    {
                        if (b.Rest < -6f || b.Rest == 0f) b.Rest = R(0.6f, 2.5f);
                        if ((b.Rest -= dt) <= 0f) { b.Rest = 0f; b.To = b.Home ? new Vector2(R(-1f, 1f) * (_s.penHalf - 1f), R(_s.penFrom + 1.5f, edge)) : new Vector2(Mathf.Clamp(b.At.x + R(-4f, 4f), -edge, edge), Mathf.Clamp(b.At.y + R(-4f, 4f), -edge, _s.penFrom - 1f)); b.Rest = -0.01f; }
                        want = Vector2.zero;
                    }
                    else { b.Rest -= dt; want = (b.To - b.At).normalized * _s.walk; }
                }
                foreach (Bird c in Birds) if (c != b) { Vector2 d = b.At - c.At; float m = d.magnitude; if (m < _s.apart && m > 0.001f) want += d / m * ((_s.apart - m) * 2f); }
                b.Going = Vector2.MoveTowards(b.Going, want, quick * dt); Vector2 p = b.At + b.Going * dt;
                foreach ((Vector2 a, Vector2 c) in _rails) { Vector2 ac = c - a, n = p - (a + ac * Mathf.Clamp01(Vector2.Dot(p - a, ac) / ac.sqrMagnitude)); float m = n.magnitude; if (m < 0.6f && m > 0.0001f) p += n / m * (0.6f - m); }
                b.At = new Vector2(Mathf.Clamp(p.x, -edge, edge), Mathf.Clamp(p.y, -edge, edge));
                if (!b.Home && InPen(b.At, 1f)) { b.Home = true; b.Dart = 0f; b.To = b.At; b.Rest = 0f; Homes++; came++; }
                if (b.Home) b.At.y = Mathf.Max(b.At.y, _s.penFrom + 0.9f);
            }
            return came;
        }
    }
}
