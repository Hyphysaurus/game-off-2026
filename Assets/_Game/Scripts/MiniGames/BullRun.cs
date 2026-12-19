using UnityEngine;

namespace ShiftJam
{
    /// <summary>A bull in a round ring (D-0490): it takes aim, charges, runs into the edge and is dizzy for a moment; each charge is
    /// quicker than the last. Places are seen from the ring's middle.</summary>
    public sealed class BullRun
    {
        public enum Phase { Aim, Charge, Dizzy }
        public enum Event { None, Charge, Crash, Hit, Off, Won, Lost }
        public const float Ring = 9f, Toy = 0.35f;
        private readonly BullSettings _s;
        private float _clock, _spare;
        public Vector2 At { get; private set; } = new Vector2(0f, Ring - 1.2f);
        public Vector2 Way { get; private set; } = Vector2.down;
        public Phase Now { get; private set; }
        public int Dodged { get; private set; }
        public int Lives { get; private set; }
        public bool Won => Dodged >= _s.charges;
        public bool Over => Won || Lives <= 0;
        private float Hard => Mathf.Clamp01(Dodged / Mathf.Max(1f, _s.charges - 1f));

        public BullRun(BullSettings s) { _s = s; Lives = s.lives; _clock = s.aims.x + 0.8f; }

        public Event Tick(float dt, Vector2 toy)
        {
            if (Over) return Event.None; _clock -= dt; _spare -= dt;
            if (toy.magnitude > Ring + 0.3f && _spare <= 0f) return Lose(Event.Off);
            Vector2 to = toy - At; float near = to.magnitude;
            if (Now == Phase.Aim) { if (near > 0.01f) Way = Turn(Way, to / near, 540f * dt); if (_clock > 0f) return Touch(near); Now = Phase.Charge; return Event.Charge; }
            if (Now == Phase.Dizzy) { if (_clock <= 0f) { Now = Phase.Aim; _clock = Mathf.Lerp(_s.aims.x, _s.aims.y, Hard); } return Event.None; }
            // past the toy it does not turn round any more
            if (near > 0.01f && Vector2.Dot(Way, to) > 0f) Way = Turn(Way, to / near, _s.turns * dt); At += Way * (Mathf.Lerp(_s.speed.x, _s.speed.y, Hard) * dt); Event hit = Touch((toy - At).magnitude); if (hit != Event.None) return hit;
            if (At.magnitude < Ring - _s.wide || Vector2.Dot(At, Way) < 0f) return Event.None; At = At.normalized * (Ring - _s.wide); Now = Phase.Dizzy; _clock = _s.dizzy; Dodged++; return Won ? Event.Won : Event.Crash;
        }
        private Event Touch(float near) => near < _s.wide + Toy && _spare <= 0f ? Lose(Event.Hit) : Event.None;
        private Event Lose(Event what) { Lives--; _spare = 1.2f; Now = Phase.Dizzy; _clock = _s.dizzy; return Lives <= 0 ? Event.Lost : what; }
        /// <summary>Where a caught toy is put: across the ring from the bull.</summary>
        public Vector2 Again => -At.normalized * (Ring * 0.55f);
        private static Vector2 Turn(Vector2 from, Vector2 to, float degrees) { float a = Vector2.SignedAngle(from, to); a = Mathf.Clamp(a, -degrees, degrees) * Mathf.Deg2Rad; float c = Mathf.Cos(a), s = Mathf.Sin(a); return new Vector2(from.x * c - from.y * s, from.x * s + from.y * c).normalized; }
    }
}
