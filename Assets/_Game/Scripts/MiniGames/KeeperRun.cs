using UnityEngine;

namespace ShiftJam
{
    /// <summary>Shots at a goal with the toy in it (D-0498). The goal line is z 0, the spot is out in front of it along +z; places
    /// are seen from the middle of the line on the ground.</summary>
    public sealed class KeeperRun
    {
        public enum Event { None, Kick, Save, Goal, Done }
        public const float Half = 4.8f, Tall = 4f, Spot = 14f, Ball = 0.55f, Near = 4f;
        private const float Body = 0.45f, Low = 0.45f, Top = 1.4f;
        private readonly KeeperSettings _s;
        private readonly System.Random _dice;
        private Vector3 _way;
        private float _clock;
        public Vector3 At { get; private set; }
        public bool Flies { get; private set; }
        public int Shot { get; private set; }
        public int Saved { get; private set; }
        public int LetIn => Shot - Saved - (Flies ? 1 : 0);
        public bool Waits { get; private set; }
        /// <summary>One just before the kick, for the run-up.</summary>
        public float Ready => Flies ? 0f : Mathf.Clamp01(1f - _clock / _s.pause);
        public bool Over => !Flies && Shot >= _s.shots;

        public KeeperRun(KeeperSettings s, int seed) { _s = s; _dice = new System.Random(seed); _clock = s.pause + 1f; Place(); }
        private void Place() => At = new Vector3(0f, Ball, Spot);
        private float Roll(float a, float b) => Mathf.Lerp(a, b, (float)_dice.NextDouble());

        public Event Tick(float dt, Vector3 toy)
        {
            if (Over) return Event.None;
            if (!Flies)
            {
                // nobody in the goal, nobody to shoot at
                Waits = toy.z > Near || Mathf.Abs(toy.x) > Half + 1.5f; if (Waits) { _clock = Mathf.Max(_clock, 0.6f); return Event.None; } if ((_clock -= dt) > 0f) return Event.None;
                var to = new Vector3(Roll(-Half + 0.7f, Half - 0.7f), _dice.NextDouble() < _s.high ? Roll(2.5f, 3.1f) : Roll(Ball, 1.2f), 0f); Place(); _way = (to - At).normalized * Mathf.Lerp(_s.speed.x, _s.speed.y, Shot / Mathf.Max(1f, _s.shots - 1f)); Flies = true; Shot++; return Event.Kick;
            }
            At += _way * dt; var body = new Vector3(toy.x, Mathf.Clamp(At.y, toy.y + Low, toy.y + Top), toy.z); if ((At - body).magnitude < Ball + Body) { Saved++; return End(Event.Save); }
            return At.z < -Ball ? End(Event.Goal) : Event.None;
        }
        private Event End(Event what) { Flies = false; _clock = _s.pause; return Over ? Event.Done : what; }
        /// <summary>The last ball went into the goal (true) or was stopped.</summary>
        public bool WentIn => At.z < 0f;
        public void PutBack() { if (!Flies) Place(); }
        public Vector3 Way => _way;
    }
}
