using UnityEngine;

namespace ShiftJam
{
    /// <summary>The sinking blocks (D-0456), no scene objects: a square of them, counted row by row.</summary>
    public sealed class SinkRun
    {
        private readonly SinkSettings _s;
        private readonly System.Random _dice;
        private readonly float[] _until;   // more than 0: sinks in so long; less than 0: comes back in so long; 0: stands
        private float _other;
        public float Time { get; private set; }
        private float Hard => Mathf.Clamp01(Time / _s.hardAfter);

        public SinkRun(SinkSettings s, int blocks, int seed) { _s = s; _dice = new System.Random(seed); _until = new float[blocks]; _other = s.others.x; }
        public bool Shaking(int i) => _until[i] > 0f;
        public bool Down(int i) => _until[i] < 0f;

        /// <param name="on">The block under the feet, or -1.</param>
        /// <returns>True when a fresh block was stepped on.</returns>
        public bool Tick(float dt, int on)
        {
            Time += dt; bool stepped = false;
            for (int i = 0; i < _until.Length; i++)
            {
                if (_until[i] > 0f && (_until[i] -= dt) <= 0f) _until[i] = -Mathf.Lerp(_s.gone.x, _s.gone.y, Hard);
                else if (_until[i] < 0f) _until[i] = Mathf.Min(0f, _until[i] + dt);
            }
            float holds = Mathf.Lerp(_s.holds.x, _s.holds.y, Hard);
            if (on >= 0 && !Down(on)) { if (_until[on] == 0f) { _until[on] = holds; stepped = true; } else if (_until[on] > holds) _until[on] = holds; }
            if ((_other -= dt) <= 0f) { _other = Mathf.Lerp(_s.others.x, _s.others.y, Hard); int i = _dice.Next(_until.Length); if (_until[i] == 0f) _until[i] = _s.shakes; }
            return stepped;
        }
    }
}
