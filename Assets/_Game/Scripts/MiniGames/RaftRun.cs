using UnityEngine;

namespace ShiftJam
{
    /// <summary>A raft paddled down a lane against others (D-0545). x to the side, y down the lane; a stroke on the left turns the raft
    /// to the right.</summary>
    public sealed class RaftRun
    {
        public enum Event { None, Go, Left, Right, Splash, Won, Lost }
        private readonly RaftSettings _s;
        private readonly float[] _phase;
        private float _since = 9f, _windPhase;
        public Vector2 At { get; private set; }
        /// <summary>Degrees, to the right.</summary>
        public float Heading { get; private set; }
        public float Pace { get; private set; }
        /// <summary>Below 0 before the start.</summary>
        public float Seconds { get; private set; }
        public float[] Others { get; }
        public bool Over { get; private set; }
        public int Place { get { int n = 1; foreach (float o in Others) if (o > At.y) n++; return n; } }

        public RaftRun(RaftSettings s, int seed)
        {
            _s = s; Seconds = -s.countdown; Others = new float[s.others.Length]; _phase = new float[s.others.Length]; var dice = new System.Random(seed);
            for (int i = 0; i < _phase.Length; i++) _phase[i] = (float)dice.NextDouble() * 6.28f;
            _windPhase = (float)dice.NextDouble() * 6.28f;
        }

        /// <param name="side">-1 a stroke on the left this frame, 1 on the right, 0 none.</param>
        public Event Tick(float dt, int side)
        {
            if (Over) return Event.None;
            bool waits = Seconds < 0f; Seconds += dt; if (waits) return Seconds >= 0f ? Event.Go : Event.None;
            Event what = Event.None; _since += dt;
            if (side != 0)
            {
                if (_since < _s.rest) { Pace *= 1f - _s.splash; what = Event.Splash; }
                else { Pace = Mathf.Min(_s.most, Pace + _s.stroke); Heading -= side * _s.turn; what = side < 0 ? Event.Left : Event.Right; }
                _since = 0f;
            }
            Pace *= Mathf.Exp(-_s.drag * dt); Heading = Mathf.Clamp(Heading * Mathf.Exp(-_s.straighten * dt) + Mathf.Sin(Seconds * 0.6f + _windPhase) * _s.wind * dt, -70f, 70f);
            float a = Heading * Mathf.Deg2Rad; Vector2 at = At + new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * (Pace * dt);
            if (Mathf.Abs(at.x) > _s.half) { at.x = Mathf.Sign(at.x) * _s.half; Pace *= Mathf.Exp(-2.5f * dt); Heading *= Mathf.Exp(-2f * dt); }
            At = at; for (int i = 0; i < Others.Length; i++) Others[i] += _s.others[i] * (1f + 0.25f * Mathf.Sin(Seconds * 0.9f + _phase[i])) * Mathf.Clamp01(Seconds) * dt;
            if (At.y >= _s.far) { Over = true; return Place == 1 ? Event.Won : Event.Lost; }
            foreach (float o in Others) if (o < _s.far) return what;
            if (Others.Length == 0) return what;
            Over = true; return Event.Lost;
        }
    }
}
