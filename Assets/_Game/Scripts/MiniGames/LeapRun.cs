using UnityEngine;

namespace ShiftJam
{
    /// <summary>Bounces that go higher each time, balloons over the mat, one spiky ball that goes round (D-0530). Places are seen from
    /// the mat's middle, the toy's is under its feet.</summary>
    public sealed class LeapRun
    {
        public enum Event { None, Pop, Spike, Won, Lost }
        public const int Out = 4;
        public const float Round = 4.4f, Reach = 1.45f, Chest = 0.9f, SpikeReach = 1.25f;
        private readonly LeapSettings _s;
        private readonly System.Random _dice;
        private float _safe, _turn;
        private int _bounces;
        public readonly Vector3[] At = new Vector3[Out];
        public Vector3 Spike { get; private set; }
        public int Popped { get; private set; }
        /// <summary>The balloon the last pop took; it hangs somewhere new already.</summary>
        public int Last { get; private set; }
        public float Seconds { get; private set; }
        public bool Won => Popped >= _s.balloons;
        public bool Over => Won || Seconds <= 0f;

        public LeapRun(LeapSettings s, int seed) { _s = s; _dice = new System.Random(seed); Seconds = s.seconds; _turn = (float)_dice.NextDouble() * 6f; for (int i = 0; i < Out; i++) At[i] = new Vector3(0f, -99f, 0f); for (int i = 0; i < Out; i++) Hang(i); Move(0f); }
        private void Hang(int i)
        {
            Vector3 best = Vector3.zero; float most = -1f; for (int n = 0; n < 12; n++) { float a = (float)_dice.NextDouble() * Mathf.PI * 2f, r = Mathf.Lerp(1.2f, 3.9f, (float)_dice.NextDouble()); var p = new Vector3(Mathf.Cos(a) * r, Mathf.Lerp(_s.between.x, _s.between.y, (float)_dice.NextDouble()), Mathf.Sin(a) * r); float near = float.MaxValue; for (int k = 0; k < Out; k++) if (k != i || At[k].y > 0f) near = Mathf.Min(near, (At[k] - p).magnitude); if (near > most) { most = near; best = p; } }
            At[i] = best;
        }
        private void Move(float dt) { _turn += dt; Spike = new Vector3(Mathf.Cos(_turn * 1.1f) * 2.6f, 5.6f + Mathf.Sin(_turn * 0.7f) * 1.6f, Mathf.Sin(_turn * 1.1f) * 2.6f); }

        /// <summary>It touched the mat: how high it goes now.</summary>
        public float Bounce() => Mathf.Min(_s.highest, _s.first + _s.more * _bounces++);
        /// <summary>It fell off, or the ball hit it: from the start again.</summary>
        public void Low() => _bounces = 0;

        public Event Tick(float dt, Vector3 toy)
        {
            if (Over) return Event.None; Seconds -= dt; _safe -= dt; Move(dt); if (Seconds <= 0f) return Event.Lost; Vector3 c = toy + Vector3.up * Chest;
            if (_safe <= 0f && (c - Spike).sqrMagnitude < SpikeReach * SpikeReach) { _safe = 1.5f; Low(); Seconds -= _s.spikeCosts; return Seconds <= 0f ? Event.Lost : Event.Spike; }
            for (int i = 0; i < Out; i++) if ((c - At[i]).sqrMagnitude < Reach * Reach) { Popped++; Last = i; Hang(i); return Won ? Event.Won : Event.Pop; } return Event.None;
        }
    }
}
