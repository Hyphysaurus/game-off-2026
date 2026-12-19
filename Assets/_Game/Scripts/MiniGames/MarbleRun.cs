using UnityEngine;

namespace ShiftJam
{
    /// <summary>A match of marbles in a ring (D-0449), no scene objects: shoot from the ring's edge, marbles knocked out of it
    /// are yours, and whoever knocks one out shoots again. Marble 0 is the shooter. Flat: x and y on the ground.</summary>
    public sealed class MarbleRun
    {
        private const float Dt = 1f / 240f;
        private readonly MarbleSettings _s;
        public readonly Vector2[] At, Speed;
        public readonly bool[] Gone;
        public readonly int[] Score = new int[2];
        private float _rest;
        private int _outs;
        /// <summary>0 the player, 1 the computer.</summary>
        public int Turn { get; private set; }
        public bool Rolling { get; private set; }
        /// <summary>How many the last shot knocked out.</summary>
        public int Outs => _outs;
        /// <summary>The hardest knock of the last <see cref="Tick"/>.</summary>
        public float Knock { get; private set; }
        public int Needed => _s.marbles / 2 + 1;
        public bool Over => Score[0] >= Needed || Score[1] >= Needed;

        public MarbleRun(MarbleSettings s, int first)
        {
            _s = s; Turn = first; int n = s.marbles + 1; At = new Vector2[n]; Speed = new Vector2[n]; Gone = new bool[n];
            float apart = s.small * 2f + s.gap;
            for (int i = 1; i < n; i++)
            {
                // one in the middle, then rings of six
                int k = i - 1, round = k == 0 ? 0 : k < 7 ? 1 : 2, inRound = k == 0 ? 0 : k < 7 ? k - 1 : k - 7, all = round == 2 ? Mathf.Max(1, n - 8) : 6;
                float a = (inRound / (float)all + round * 0.08f) * Mathf.PI * 2f; At[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (apart * round);
            }
            At[0] = Edge(180f);
        }
        private MarbleRun(MarbleRun o) { _s = o._s; Turn = o.Turn; At = (Vector2[])o.At.Clone(); Speed = new Vector2[At.Length]; Gone = (bool[])o.Gone.Clone(); }

        /// <summary>A place on the ring; 0 is the far side, 180 the near one.</summary>
        public Vector2 Edge(float where) => new Vector2(Mathf.Sin(where * Mathf.Deg2Rad), Mathf.Cos(where * Mathf.Deg2Rad)) * _s.ring;
        /// <summary>The way of a shot from there, <paramref name="aim"/> degrees off the middle.</summary>
        public static Vector2 Way(float where, float aim) { float a = (where + 180f + aim) * Mathf.Deg2Rad; return new Vector2(Mathf.Sin(a), Mathf.Cos(a)); }

        public void Shoot(float where, float aim, float strength)
        {
            At[0] = Edge(where); Gone[0] = false; Speed[0] = Way(where, aim) * Mathf.Lerp(_s.speed.x, _s.speed.y, strength); Rolling = true; _outs = 0; _rest = 0f;
        }

        /// <returns>True when everything has come to rest and the turn is over.</returns>
        public bool Tick(float dt)
        {
            Knock = 0f; if (!Rolling) return false;
            for (_rest += Mathf.Min(dt, 0.1f); _rest >= Dt; _rest -= Dt) if (!Step()) { Settle(); return true; }
            return false;
        }

        private bool Step()
        {
            bool any = false; int n = At.Length;
            for (int i = 0; i < n; i++)
            {
                if (Gone[i]) continue; float v = Speed[i].magnitude; if (v <= 0f) continue;
                any = true; Speed[i] *= Mathf.Max(0f, v - _s.friction * Dt) / v; At[i] += Speed[i] * Dt;
                float r = i == 0 ? _s.ring + _s.shooter : _s.ring; if (At[i].sqrMagnitude <= r * r || (i == 0 && Vector2.Dot(At[i], Speed[i]) < 0f)) continue;
                Gone[i] = true; if (i > 0) _outs++;
            }
            if (!any) return false;
            for (int i = 0; i < n; i++)
            {
                if (Gone[i]) continue;
                for (int j = i + 1; j < n; j++)
                {
                    if (Gone[j]) continue;
                    float touch = (i == 0 ? _s.shooter : _s.small) + _s.small; Vector2 d = At[j] - At[i]; float far = d.sqrMagnitude; if (far >= touch * touch || far < 1e-8f) continue;
                    far = Mathf.Sqrt(far); Vector2 way = d / far; float mi = i == 0 ? Mass : 1f, all = mi + 1f, deep = touch - far;
                    At[i] -= way * (deep / all); At[j] += way * (deep * mi / all);
                    float closing = Vector2.Dot(Speed[i] - Speed[j], way); if (closing <= 0f) continue;
                    float push = closing * (1f + _s.bounce) / all; Speed[i] -= way * push; Speed[j] += way * (push * mi); Knock = Mathf.Max(Knock, closing);
                }
            }
            return true;
        }
        private float Mass => Mathf.Pow(_s.shooter / _s.small, 3f);

        private void Settle()
        {
            Rolling = false; Score[Turn] += _outs; Gone[0] = true;
            if (_outs == 0) Turn = 1 - Turn;
        }

        /// <summary>How many a shot from here would knock out, without playing it.</summary>
        public int Would(float where, float aim, float strength)
        {
            var r = new MarbleRun(this); r.Shoot(where, aim, strength); int steps = 0; while (steps++ < 2400 && r.Step()) { }
            return r._outs;
        }

        /// <summary>A likely shot: at one of the marbles still in the ring, from somewhere round it.</summary>
        public void Idea(System.Random dice, out float where, out float aim, out float strength)
        {
            int pick = dice.Next(Mathf.Max(1, Left())), at = 1; for (int i = 1; i < At.Length; i++) if (!Gone[i] && pick-- == 0) at = i;
            where = (float)dice.NextDouble() * 360f; Vector2 to = At[at] - Edge(where); float off = ((float)dice.NextDouble() - 0.5f) * 2f * _s.small;
            aim = Mathf.DeltaAngle(where + 180f, Mathf.Atan2(to.x, to.y) * Mathf.Rad2Deg) + Mathf.Atan2(off, to.magnitude) * Mathf.Rad2Deg;
            aim = Mathf.Clamp(aim, -_s.widest, _s.widest); strength = 0.45f + (float)dice.NextDouble() * 0.55f;
        }
        public int Left() { int n = 0; for (int i = 1; i < At.Length; i++) if (!Gone[i]) n++; return n; }
    }
}
