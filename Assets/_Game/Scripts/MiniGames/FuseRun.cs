using UnityEngine;

namespace ShiftJam
{
    /// <summary>One bomb, the toy (0) and three others; a touch passes it on, whoever has it when the fuse ends is out (D-0522). Places
    /// are seen from the floor's middle.</summary>
    public sealed class FuseRun
    {
        public enum Event { None, Passed, Mine, Tick, Out, Won, Lost }
        public const int All = 4;
        public const float Half = 8f, Touch = 1.35f;
        private readonly FuseSettings _s;
        private readonly System.Random _dice;
        private readonly Vector2[] _pace = new Vector2[All], _go = new Vector2[All];
        private readonly float[] _think = new float[All];
        private float _left, _still, _safe, _pause, _tick;
        private int _from = -1;
        public readonly Vector2[] At = new Vector2[All];
        public readonly bool[] In = new bool[All];
        public int Has { get; private set; }
        public int LastOut { get; private set; } = -1;
        public int Many { get; private set; } = All;
        public bool Won { get; private set; }
        public bool Over { get; private set; }
        /// <summary>The fuse is out and the next one is not lit yet.</summary>
        public bool Rests => _pause > 0f;
        /// <summary>The last seconds: it blinks quicker.</summary>
        public bool Short => _left < 2.5f;
        public Vector2 Looks(int i) => _pace[i];

        public FuseRun(FuseSettings s, int seed) { _s = s; _dice = new System.Random(seed); for (int i = 0; i < All; i++) In[i] = true; At[1] = new Vector2(-5f, 4f); At[2] = new Vector2(0f, 6f); At[3] = new Vector2(5f, 4f); Give(1 + _dice.Next(3)); Light(); _still = 1.2f; }
        private void Light() { _left = Mathf.Lerp(_s.fuse.x, _s.fuse.y, (float)_dice.NextDouble()); _tick = 1f; }
        private void Give(int to) { _from = Has; Has = to; _still = _s.startled; _safe = 0.9f; }
        private float Of(float[] by) => by[Mathf.Clamp(All - Many, 0, by.Length - 1)];

        public Event Tick(float dt, Vector2 toy)
        {
            if (Over) return Event.None; At[0] = toy; _still -= dt; _safe -= dt; for (int i = 1; i < All; i++) if (In[i]) Run(i, dt);
            if (_pause > 0f) { if ((_pause -= dt) > 0f) return Event.None; int to; do to = _dice.Next(All); while (!In[to]); Give(to); _from = -1; Light(); return to == 0 ? Event.Mine : Event.Passed; }
            if ((_left -= dt) <= 0f)
            {
                LastOut = Has; In[Has] = false; Many--; if (Has == 0) { Over = true; return Event.Lost; } if (Many == 1) { Over = Won = true; return Event.Won; } Has = -1; _pause = 1.2f; return Event.Out;
            }
            if (Has != 0 && Mathf.Max(Mathf.Abs(toy.x), Mathf.Abs(toy.y)) > Half + 0.8f) { Give(0); _from = -1; return Event.Mine; }
            if (_still <= 0f) for (int i = 0; i < All; i++) if (i != Has && In[i] && (i != _from || _safe <= 0f) && (At[i] - At[Has]).sqrMagnitude < Touch * Touch) { Give(i); return i == 0 ? Event.Mine : Event.Passed; }
            if ((_tick -= dt) <= 0f) { _tick = Short ? 0.25f : 1f; return Event.Tick; } return Event.None;
        }

        private void Run(int i, float dt)
        {
            bool has = i == Has; float top = has ? Of(_s.chase) : Of(_s.flee); if ((_think[i] -= dt) <= 0f) { _think[i] = 0.12f + (float)_dice.NextDouble() * 0.12f; _go[i] = has ? Chase(i) : Flee(i); }
            Vector2 want = has && _still > 0f ? Vector2.zero : _go[i] * (Has < 0 ? top * 0.4f : top); _pace[i] = Vector2.MoveTowards(_pace[i], want, 38f * dt); At[i] += _pace[i] * dt; for (int k = 1; k < All; k++) { if (k == i || !In[k] || k == Has || has) continue; Vector2 d = At[i] - At[k]; float m = d.magnitude; if (m < 1.1f && m > 0.01f) At[i] += d / m * (1.1f - m) * 0.5f; }
            At[i] = new Vector2(Mathf.Clamp(At[i].x, -Half + 0.5f, Half - 0.5f), Mathf.Clamp(At[i].y, -Half + 0.5f, Half - 0.5f));
        }
        private Vector2 Chase(int i) { int near = -1; float best = float.MaxValue; for (int k = 0; k < All; k++) { if (k == i || !In[k] || (k == _from && _safe > 0f)) continue; float d = (At[k] - At[i]).magnitude; if (d < best) { best = d; near = k; } } return near < 0 ? Vector2.zero : (At[near] - At[i]).normalized; }
        /// <summary>Of twelve ways the one that leads furthest from the bomb and not into a corner.</summary>
        private Vector2 Flee(int i)
        {
            Vector2 from = Has >= 0 ? At[Has] : Vector2.zero; if (Has >= 0 && (from - At[i]).magnitude > 8.5f) return Vector2.zero; float most = float.MinValue; Vector2 best = Vector2.zero;
            for (int a = 0; a < 12; a++) { var w = new Vector2(Mathf.Sin(a * Mathf.PI / 6f), Mathf.Cos(a * Mathf.PI / 6f)); Vector2 p = At[i] + w * 3f; float over = Mathf.Max(0f, Mathf.Abs(p.x) - Half + 1f) + Mathf.Max(0f, Mathf.Abs(p.y) - Half + 1f), good = (p - from).magnitude - over * 2.5f - p.magnitude * 0.15f + (float)_dice.NextDouble() * 0.6f; if (good > most) { most = good; best = w; } } return best;
        }
    }
}
