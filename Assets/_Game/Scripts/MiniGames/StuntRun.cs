using UnityEngine;

namespace ShiftJam
{
    /// <summary>A wind-up car, a ramp, a row of cars and a place to land (D-0527). x runs along from the ramp's edge, y up from the
    /// ground; the car's place is under its wheels.</summary>
    public sealed class StuntRun
    {
        public enum Event { None, Go, Off, Landed, Short, Past, Nose, Won, Lost }
        public enum State { Ready, Winding, Driving, Flying, Rolling, Crashed, Over }
        public const float Start = -11f, Top = 1.5f, Car = 1.9f, Deck = 4.6f;
        private readonly StuntSettings _s;
        private readonly System.Random _dice;
        private float _wound, _wait, _self;
        public State Now { get; private set; } = State.Ready;
        public int Jump { get; private set; }
        public int Crashes { get; private set; }
        public float Power { get; private set; }
        /// <summary>The bar at the last jump, -1 before the first.</summary>
        public float Last { get; private set; } = -1f;
        public Vector2 At { get; private set; }
        public Vector2 Pace { get; private set; }
        /// <summary>Degrees, nose up positive.</summary>
        public float Pitch { get; private set; }
        public bool Won { get; private set; }
        public bool Over => Now == State.Over;
        public float Gap => Cars * Car + 0.9f;
        public int Cars => _s.cars[Mathf.Min(Jump, _s.cars.Length - 1)];
        private float RampLong => Top / Mathf.Tan(_s.ramp * Mathf.Deg2Rad);

        public StuntRun(StuntSettings s, int seed) { _s = s; _dice = new System.Random(seed); Ready(); }
        private void Ready() { Now = State.Ready; At = new Vector2(Start, 0f); Pace = Vector2.zero; Pitch = 0f; Power = 0f; _wound = 0f; }
        private Event Crash(Event how) { Crashes++; Now = State.Crashed; _wait = 1.5f; Pace = new Vector2(Pace.x * 0.25f, 5f); _self = how == Event.Nose ? 300f : 200f; return how; }

        /// <param name="held">The winding key.</param>
        /// <param name="tilt">-1 nose up, 1 nose down.</param>
        public Event Tick(float dt, bool held, float tilt)
        {
            switch (Now)
            {
                case State.Ready: if (held) Now = State.Winding; return Event.None;
                case State.Winding: if (held) { _wound += dt / _s.fill; Power = Mathf.PingPong(_wound, 1f); return Event.None; } if (_wound < 0.04f) { Ready(); return Event.None; } Last = Power; Now = State.Driving; Pace = Vector2.right * Mathf.Lerp(_s.speed.x, _s.speed.y, Power); return Event.Go;
                case State.Driving:
                {
                    float v = Pace.magnitude, long_ = RampLong; bool up = At.x > -long_; float a = up ? _s.ramp * Mathf.Deg2Rad : 0f; Pace = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * v; At += Pace * dt; At = new Vector2(At.x, Mathf.Max(0f, (At.x + long_) / long_ * Top)); Pitch = Mathf.MoveTowards(Pitch, up ? _s.ramp : 0f, 260f * dt); if (At.x < 0f) return Event.None;
                    At = new Vector2(At.x, Top); Pitch = _s.ramp; _self = ((float)_dice.NextDouble() * 2f - 1f) * _s.kick; Now = State.Flying; return Event.Off;
                }
                case State.Flying:
                {
                    Pace += Vector2.down * (_s.gravity * dt); At += Pace * dt; Pitch += (_self - tilt * _s.tilt) * dt; if (Pace.y > 0f) return Event.None;
                    if (At.x < Gap) return At.y < Top - 0.55f ? Crash(Event.Short) : Event.None; if (At.y > Top) return Event.None; if (At.x > Gap + Deck) return At.y < 0.1f ? Crash(Event.Past) : Event.None; if (At.y < Top - 0.75f) return Crash(Event.Short);
                    At = new Vector2(At.x, Top); if (Mathf.Abs(Mathf.DeltaAngle(0f, Pitch)) > _s.level) return Crash(Event.Nose); Pace = new Vector2(Pace.x, 0f); Now = State.Rolling; _wait = 1.1f; return Event.Landed;
                }
                case State.Rolling: Pitch = Mathf.MoveTowards(Mathf.DeltaAngle(0f, Pitch), 0f, 240f * dt); At = new Vector2(Mathf.MoveTowards(At.x, Gap + Deck - 1.3f, Pace.x * 0.6f * dt), Top); if ((_wait -= dt) > 0f) return Event.None; Jump++; if (Jump < _s.cars.Length) { Last = -1f; Ready(); return Event.None; } Now = State.Over; Won = true; return Event.Won;
                case State.Crashed: Pace += Vector2.down * (_s.gravity * dt); At += Pace * dt; if (At.y < 0.5f && Pace.y < 0f) { At = new Vector2(At.x, 0.5f); Pace = new Vector2(Pace.x * 0.5f, -Pace.y * 0.35f); _self *= 0.4f; } Pitch -= _self * dt; if ((_wait -= dt) > 0f) return Event.None; if (Crashes < _s.crashes) { Ready(); return Event.None; } Now = State.Over; return Event.Lost;
            }
            return Event.None;
        }
    }
}
