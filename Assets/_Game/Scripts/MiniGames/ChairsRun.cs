using UnityEngine;

namespace ShiftJam
{
    /// <summary>Musical chairs (D-0496): always one chair too few. Places are seen from the middle of the ring.</summary>
    public sealed class ChairsRun
    {
        public enum Phase { Music, Rush, Rest, Won, Lost }
        public const int Others = 4;
        /// <summary>The line nobody may be over while the music plays, and where the others walk.</summary>
        public const float Line = 4.6f, Walk = 5.9f;
        private readonly ChairsSettings _s;
        private readonly System.Random _dice;
        private readonly float[] _angle = new float[Others], _wait = new float[Others];
        private float _clock;
        public readonly Vector2[] At = new Vector2[Others];
        /// <summary>The chair each of the others sits on, or -1.</summary>
        public readonly int[] Sits = new int[Others];
        public readonly bool[] In = new bool[Others];
        public int Mine { get; private set; }
        public int Chairs { get; private set; } = Others;
        public int Round => Others - Chairs;
        public bool Early { get; private set; }
        public Phase Now { get; private set; }
        public bool Over => Now == Phase.Won || Now == Phase.Lost;
        /// <summary>Somebody sat down in the last tick.</summary>
        public bool Sat { get; private set; }

        public ChairsRun(ChairsSettings s, int seed) { _s = s; _dice = new System.Random(seed); for (int i = 0; i < Others; i++) { In[i] = true; _angle[i] = i * 2f * Mathf.PI / Others; } Music(); }
        private float Roll(Vector2 r) => Mathf.Lerp(r.x, r.y, (float)_dice.NextDouble());
        private void Music() { Now = Phase.Music; _clock = Roll(_s.plays); Mine = -1; for (int i = 0; i < Others; i++) { Sits[i] = -1; _wait[i] = Roll(_s.notices); } }

        public static Vector2 Chair(int i, int of) { if (of < 2) return Vector2.zero; float a = i * 2f * Mathf.PI / of, r = 1.2f + 0.35f * of; return new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * r; }
        public bool Taken(int chair) { if (Mine == chair) return true; foreach (int c in Sits) if (c == chair) return true; return false; }
        private int Nearest(Vector2 p) { int best = -1; float near = float.MaxValue; for (int c = 0; c < Chairs; c++) { float d = (Chair(c, Chairs) - p).sqrMagnitude; if (d < near && !Taken(c)) { near = d; best = c; } } return best; }

        public void Tick(float dt, Vector2 player)
        {
            Sat = false; if (Over) return; _clock -= dt;
            switch (Now)
            {
                case Phase.Music:
                    for (int i = 0; i < Others; i++) { if (!In[i]) continue; _angle[i] += _s.strolls / Walk * dt; Vector2 to = new Vector2(Mathf.Sin(_angle[i]), Mathf.Cos(_angle[i])) * Walk; At[i] = At[i] == Vector2.zero ? to : Vector2.MoveTowards(At[i], to, _s.strolls * 2.5f * dt); }
                    if (_clock > 0f) return; Early = player.magnitude < Line; Now = Early ? Phase.Lost : Phase.Rush; return;
                case Phase.Rush:
                    if (Mine < 0) { int c = Nearest(player); if (c >= 0 && (Chair(c, Chairs) - player).magnitude < _s.reach) { Mine = c; Sat = true; } }
                    float speed = Mathf.Lerp(_s.runs.x, _s.runs.y, Round / (Others - 1f));
                    for (int i = 0; i < Others; i++) { if (!In[i] || Sits[i] >= 0 || (_wait[i] -= dt) > 0f) continue; int c = Nearest(At[i]); if (c < 0) break; Vector2 to = Chair(c, Chairs); At[i] = Vector2.MoveTowards(At[i], to, speed * dt); if ((At[i] - to).magnitude < 0.3f) { Sits[i] = c; Sat = true; } }
                    if (Nearest(Vector2.zero) >= 0) return; Now = Mine < 0 ? Phase.Lost : Phase.Rest; _clock = _s.rests; return;
                default:
                    if (_clock > 0f) return; for (int i = 0; i < Others; i++) if (In[i] && Sits[i] < 0) In[i] = false; Chairs--; if (Chairs == 0) { Now = Phase.Won; return; } Music(); return;
            }
        }
    }
}
