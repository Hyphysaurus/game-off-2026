#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// Outline sums for the grounds makers (D-0280): any shape given as points round it (a pond's water's edge). Inside or
    /// not, how far from the edge (negative inside), points along the edge, a random point inside, and the shape cut into
    /// triangles for a mesh (ear clipping; the outline may be any simple shape, convex or not, either way round).
    /// </summary>
    public static class GroundsShape
    {
        public static bool Inside(Vector2[] poly, Vector2 p)
        {
            bool inside = false;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
                if ((poly[i].y > p.y) != (poly[j].y > p.y) &&
                    p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x) inside = !inside;
            return inside;
        }

        /// <summary>Distance to the outline: negative inside, positive outside.</summary>
        public static float SignedDistance(Vector2[] poly, Vector2 p)
        {
            float best = float.MaxValue;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
            {
                Vector2 a = poly[j], b = poly[i], ab = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-6f));
                best = Mathf.Min(best, Vector2.Distance(p, a + ab * t));
            }
            return Inside(poly, p) ? -best : best;
        }

        public static Rect Bounds(Vector2[] poly)
        {
            Vector2 min = poly[0], max = poly[0];
            foreach (Vector2 v in poly) { min = Vector2.Min(min, v); max = Vector2.Max(max, v); }
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        public static float Perimeter(Vector2[] poly)
        {
            float sum = 0f;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++) sum += Vector2.Distance(poly[j], poly[i]);
            return sum;
        }

        /// <summary>The point <paramref name="along"/> of the way round the outline (0..1), and the outward direction there.</summary>
        public static Vector2 OnEdge(Vector2[] poly, float along, out Vector2 outward)
        {
            float total = Perimeter(poly), want = Mathf.Repeat(along, 1f) * total, walked = 0f;
            bool clockwise = Area(poly) < 0f;
            for (int i = 0; i < poly.Length; i++)
            {
                Vector2 a = poly[i], b = poly[(i + 1) % poly.Length];
                float len = Vector2.Distance(a, b);
                if (walked + len >= want || i == poly.Length - 1)
                {
                    Vector2 d = (b - a).normalized;
                    Vector2 left = new Vector2(-d.y, d.x);
                    outward = clockwise ? left : -left;
                    return Vector2.Lerp(a, b, len > 0f ? (want - walked) / len : 0f);
                }
                walked += len;
            }
            outward = Vector2.up;
            return poly[0];
        }

        public static Vector2 RandomInside(Vector2[] poly, System.Random rng, float awayFromEdge = 0f)
        {
            Rect r = Bounds(poly);
            for (int tries = 0; tries < 200; tries++)
            {
                var p = new Vector2(Mathf.Lerp(r.xMin, r.xMax, (float)rng.NextDouble()), Mathf.Lerp(r.yMin, r.yMax, (float)rng.NextDouble()));
                if (SignedDistance(poly, p) < -awayFromEdge) return p;
            }
            return r.center;
        }

        /// <summary>Signed area: positive when the points go round counter-clockwise (x right, z up).</summary>
        public static float Area(Vector2[] poly)
        {
            float a = 0f;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++) a += poly[j].x * poly[i].y - poly[i].x * poly[j].y;
            return a * 0.5f;
        }

        /// <summary>Triangles (index triples into the outline) covering the shape: ear clipping.</summary>
        public static List<int> Triangulate(Vector2[] poly)
        {
            var tris = new List<int>();
            int n = poly.Length;
            if (n < 3) return tris;
            var idx = new List<int>(n);
            bool ccw = Area(poly) > 0f;
            for (int i = 0; i < n; i++) idx.Add(ccw ? i : n - 1 - i);
            int guard = 0;
            while (idx.Count > 3 && guard++ < 10000)
            {
                bool clipped = false;
                for (int i = 0; i < idx.Count; i++)
                {
                    int ia = idx[(i + idx.Count - 1) % idx.Count], ib = idx[i], ic = idx[(i + 1) % idx.Count];
                    Vector2 a = poly[ia], b = poly[ib], c = poly[ic];
                    if (Cross(b - a, c - b) <= 0f) continue;   // a reflex corner is no ear
                    bool any = false;
                    foreach (int k in idx)
                    {
                        if (k == ia || k == ib || k == ic) continue;
                        if (InTriangle(poly[k], a, b, c)) { any = true; break; }
                    }
                    if (any) continue;
                    tris.Add(ia); tris.Add(ib); tris.Add(ic);
                    idx.RemoveAt(i);
                    clipped = true;
                    break;
                }
                if (!clipped) break;   // a broken outline: what is clipped so far stands
            }
            if (idx.Count == 3) { tris.Add(idx[0]); tris.Add(idx[1]); tris.Add(idx[2]); }
            return tris;
        }

        private static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;

        private static bool InTriangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float d1 = Cross(b - a, p - a), d2 = Cross(c - b, p - b), d3 = Cross(a - c, p - c);
            return d1 >= 0f && d2 >= 0f && d3 >= 0f;
        }
    }
}
#endif
