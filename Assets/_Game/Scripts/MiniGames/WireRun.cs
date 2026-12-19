using System.Collections.Generic;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>A ring round a bent wire (D-0509): it may move as it likes, but not touch. A touch puts it back on the wire, a little
    /// before.</summary>
    public sealed class WireRun
    {
        public enum Event { None, Touch, Won, Lost }
        private const float Bit = 0.05f;
        private readonly WireSettings _s;
        private float _still;
        public readonly Vector2[] Line;
        public Vector2 At { get; private set; }
        /// <summary>Which point of the line is nearest.</summary>
        public int Near { get; private set; }
        public int Touches { get; private set; }
        public float Time { get; private set; }
        public bool Won => Near >= Line.Length - 2;
        public bool Over => Won || Touches >= _s.touches;
        /// <summary>For a moment after a touch it does not move.</summary>
        public bool Held => _still > 0f;
        public float Done => Near / (float)(Line.Length - 1);
        public Vector2 Along { get { int i = Mathf.Clamp(Near, 1, Line.Length - 2); return (Line[i + 1] - Line[i - 1]).normalized; } }

        public WireRun(WireSettings s) { _s = s; Line = Smooth(s.bends); Near = 6; At = Line[Near]; }

        /// <summary>Points at equal steps on a smooth curve through the bends.</summary>
        public static Vector2[] Smooth(Vector2[] b)
        {
            var all = new List<Vector2> { b[0] }; float over = 0f; Vector2 was = b[0];
            for (int i = 0; i + 1 < b.Length; i++) { Vector2 p = b[Mathf.Max(0, i - 1)], q = b[i], r = b[i + 1], t = b[Mathf.Min(b.Length - 1, i + 2)]; for (int k = 1; k <= 200; k++) { float u = k / 200f; Vector2 at = 0.5f * (2f * q + (r - p) * u + (2f * p - 5f * q + 4f * r - t) * (u * u) + (3f * q - p - 3f * r + t) * (u * u * u)); over += (at - was).magnitude; was = at; if (over >= Bit) { all.Add(at); over -= Bit; } } }
            return all.ToArray();
        }

        public Event Tick(float dt, Vector2 go)
        {
            if (Over) return Event.None; Time += dt; if (_still > 0f) { _still -= dt; return Event.None; }
            // in short steps, so that a quick hand cannot jump across a bend
            float left = go.magnitude * dt; Vector2 way = left > 0f ? go.normalized : Vector2.zero;
            while (left > 0f)
            {
                float bit = Mathf.Min(left, Bit); left -= bit; At += way * bit; float best = float.MaxValue; int at = Near; for (int i = Mathf.Max(0, Near - 8); i <= Mathf.Min(Line.Length - 1, Near + 8); i++) { float d = (Line[i] - At).sqrMagnitude; if (d < best) { best = d; at = i; } } Near = at; if (Won) return Event.Won;
                if (best <= _s.free * _s.free) continue; Touches++; _still = 0.7f; Near = Mathf.Max(6, Near - 12); At = Line[Near]; return Over ? Event.Lost : Event.Touch;
            }
            return Event.None;
        }

        /// <summary>A round bar along points, for the wire and, closed, for the ring.</summary>
        public static Mesh Tube(string name, IList<Vector3> points, float radius, int sides, bool closed)
        {
            int n = points.Count; var at = new List<Vector3>(n * sides); var up = new List<Vector3>(n * sides); var tris = new List<int>(n * sides * 6);
            for (int i = 0; i < n; i++) { Vector3 a = points[closed ? (i - 1 + n) % n : Mathf.Max(0, i - 1)], b = points[closed ? (i + 1) % n : Mathf.Min(n - 1, i + 1)]; Vector3 along = (b - a).normalized, side = Vector3.forward, other = Vector3.Cross(along, side).normalized; for (int k = 0; k < sides; k++) { float t = k * Mathf.PI * 2f / sides; Vector3 d = side * Mathf.Cos(t) + other * Mathf.Sin(t); at.Add(points[i] + d * radius); up.Add(d); } }
            for (int i = 0; i < (closed ? n : n - 1); i++) for (int k = 0; k < sides; k++) { int a = i * sides + k, b = i * sides + (k + 1) % sides, c = (i + 1) % n * sides + k, d = (i + 1) % n * sides + (k + 1) % sides; tris.Add(a); tris.Add(b); tris.Add(c); tris.Add(b); tris.Add(d); tris.Add(c); }
            var m = new Mesh { name = name }; m.SetVertices(at); m.SetNormals(up); m.SetTriangles(tris, 0); m.RecalculateBounds(); return m;
        }
        public static Mesh WireMesh(WireSettings s) { Vector2[] line = Smooth(s.bends); var p = new List<Vector3>(); for (int i = 0; i < line.Length; i += 3) p.Add(line[i]); p.Add(line[line.Length - 1]); return Tube("Wire", p, 0.09f, 8, false); }
        public static Mesh RingMesh(float radius) { var p = new List<Vector3>(); for (int i = 0; i < 28; i++) { float a = i * Mathf.PI * 2f / 28f; p.Add(new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * radius); } return Tube("Ring", p, 0.07f, 8, true); }
    }
}
