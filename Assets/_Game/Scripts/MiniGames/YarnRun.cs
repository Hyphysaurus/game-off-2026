using System.Collections.Generic;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Balls with yarn between them, tangled (D-0534). A round is made from balls whose yarn does not cross, so it can always be
    /// done. Places are seen from the board's middle.</summary>
    public sealed class YarnRun
    {
        public enum Event { None, Take, Put, Clear }
        public const float HalfX = 7.2f, HalfY = 4.3f, Near = 0.5f;
        public const int MostBalls = 13, MostYarn = 24;
        private readonly YarnSettings _s;
        private readonly System.Random _dice;
        public readonly List<Vector2> At = new List<Vector2>(), Answer = new List<Vector2>();
        public readonly List<Vector2Int> Yarn = new List<Vector2Int>();
        /// <summary>Which yarn crosses another or runs over a ball.</summary>
        public readonly List<bool> Bad = new List<bool>();
        public int Crossed { get; private set; }
        public int Round { get; private set; }
        public int Moves { get; private set; }
        public int Held { get; private set; } = -1;
        public bool Clear => Crossed == 0 && Held < 0;
        public bool Won => Round >= _s.balls.Length;

        public YarnRun(YarnSettings s, int seed) { _s = s; _dice = new System.Random(seed); Deal(); }
        private float Between(float a, float b) => Mathf.Lerp(a, b, (float)_dice.NextDouble());

        private void Deal()
        {
            int n = Mathf.Min(_s.balls[Round], MostBalls); Held = -1;
            for (int again = 0; again < 300; again++)
            {
                At.Clear(); Answer.Clear(); Yarn.Clear(); float apart = Mathf.Sqrt(HalfX * HalfY * 4f / n) * 0.62f; for (int i = 0, tries = 0; i < n && tries < 4000; tries++) { var p = new Vector2(Between(-HalfX + 0.6f, HalfX - 0.6f), Between(-HalfY + 0.6f, HalfY - 0.6f)); bool free = true; foreach (Vector2 q in Answer) free &= (p - q).magnitude > apart; if (!free) continue; Answer.Add(p); i++; } if (Answer.Count < n) continue;
                var pairs = new List<Vector2Int>(); for (int a = 0; a < n; a++) for (int b = a + 1; b < n; b++) pairs.Add(new Vector2Int(a, b)); pairs.Sort((x, y) => (Answer[x.x] - Answer[x.y]).sqrMagnitude.CompareTo((Answer[y.x] - Answer[y.y]).sqrMagnitude)); var many = new int[n]; At.AddRange(Answer); int most = Mathf.Min(MostYarn, n * 2 - 3);
                foreach (Vector2Int p in pairs) { if (Yarn.Count >= most) break; if (many[p.x] >= 4 || many[p.y] >= 4) continue; Yarn.Add(p); Count(); if (Crossed > 0) { Yarn.RemoveAt(Yarn.Count - 1); continue; } many[p.x]++; many[p.y]++; }
                bool loose = false; foreach (int m in many) loose |= m < 2; if (loose) continue;
                // the same balls in a ring, in any order
                for (int t = 0; t < 30; t++) { var order = new List<int>(); for (int i = 0; i < n; i++) order.Insert(_dice.Next(order.Count + 1), i); for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2f / n + 0.3f; At[order[i]] = new Vector2(Mathf.Cos(a) * (HalfX - 0.9f), Mathf.Sin(a) * (HalfY - 0.6f)); } Count(); if (Crossed >= n / 2 + 1) return; }
            }
        }

        private static float Side(Vector2 a, Vector2 b, Vector2 p) => (b.x - a.x) * (p.y - a.y) - (b.y - a.y) * (p.x - a.x);
        public static bool Cross(Vector2 a, Vector2 b, Vector2 c, Vector2 d) => Side(a, b, c) * Side(a, b, d) < 0f && Side(c, d, a) * Side(c, d, b) < 0f;
        private static float Off(Vector2 a, Vector2 b, Vector2 p) { Vector2 d = b - a; float t = d.sqrMagnitude < 1e-6f ? 0f : Mathf.Clamp01(Vector2.Dot(p - a, d) / d.sqrMagnitude); return (p - a - d * t).magnitude; }
        private void Count()
        {
            Crossed = 0; Bad.Clear(); foreach (Vector2Int _ in Yarn) Bad.Add(false); for (int i = 0; i < Yarn.Count; i++) { Vector2Int e = Yarn[i]; for (int k = i + 1; k < Yarn.Count; k++) { Vector2Int f = Yarn[k]; if (e.x == f.x || e.x == f.y || e.y == f.x || e.y == f.y || !Cross(At[e.x], At[e.y], At[f.x], At[f.y])) continue; Bad[i] = Bad[k] = true; Crossed++; } for (int b = 0; b < At.Count; b++) if (b != e.x && b != e.y && Off(At[e.x], At[e.y], At[b]) < Near) { Bad[i] = true; Crossed++; } }
        }

        public Event Choose(int ball) { if (Won || Clear) return Event.None; if (Held >= 0) { Held = -1; Moves++; return Crossed == 0 ? Event.Clear : Event.Put; } if (ball < 0) return Event.None; Held = ball; return Event.Take; }
        public void Move(Vector2 to) { if (Held < 0) return; At[Held] = new Vector2(Mathf.Clamp(to.x, -HalfX, HalfX), Mathf.Clamp(to.y, -HalfY, HalfY)); Count(); }
        public void Next() { if (!Clear || Won) return; Round++; if (!Won) Deal(); }
    }
}
