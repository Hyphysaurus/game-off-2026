using UnityEngine;

namespace ShiftJam
{
    /// <summary>Five lanes of toy cars with a safe strip between the third and the fourth (D-0500). z 0 is the near kerb's outer
    /// edge, x 0 the middle of the road.</summary>
    public sealed class TrafficRun
    {
        public enum Event { None, Safe, Over, Bump, Won, Lost }
        public const int Lanes = 5, Before = 3;
        public const float Kerb = 2.2f, Lane = 2.6f, Loop = 20f, Half = 8.3f, CarLong = 3f, CarWide = 1.6f, CarHigh = 1.2f, Body = 0.35f;
        public const float Deep = Kerb * 3f + Lane * Lanes;
        private readonly TrafficSettings _s;
        private readonly float[] _go = new float[Lanes];
        private float _spare;
        public int Crossed { get; private set; }
        public int Lives { get; private set; }
        /// <summary>The strip last stood on: 0 the near kerb, 1 the middle, 2 the far kerb.</summary>
        public int Strip { get; private set; }
        private int _from;
        public float Pace { get; private set; } = 1f;
        public bool Won => Crossed >= _s.crossings;
        public bool Over => Won || Lives <= 0;

        public TrafficRun(TrafficSettings s) { _s = s; Lives = s.lives; }
        public static float LaneAt(int lane) => Kerb + (lane + 0.5f) * Lane + (lane >= Before ? Kerb : 0f);
        public static float StripAt(int strip) => strip == 0 ? Kerb * 0.5f : strip == 1 ? Kerb * 1.5f + Before * Lane : Deep - Kerb * 0.5f;
        private static int StripOf(float z) { for (int i = 0; i < 3; i++) if (Mathf.Abs(z - StripAt(i)) <= Kerb * 0.5f) return i; return -1; }
        public static float CarAt(TrafficSettings s, int lane, int car, float go) => Mathf.Repeat(go + car * Loop / Mathf.Max(1, s.cars[lane]) + lane * 3.7f, Loop) - Loop * 0.5f;
        public float Car(int lane, int car) => CarAt(_s, lane, car, _go[lane]);

        public Event Tick(float dt, Vector3 toy)
        {
            if (Over) return Event.None; _spare -= dt; for (int i = 0; i < Lanes; i++) _go[i] = Mathf.Repeat(_go[i] + _s.lanes[i] * Pace * dt, Loop);
            int strip = toy.y < 1.5f ? StripOf(toy.z) : -1;
            if (strip >= 0 && strip != Strip) { Strip = strip; if (strip == 1 || strip == _from) return Event.Safe; _from = strip; Crossed++; Pace *= _s.faster; return Won ? Event.Won : Event.Over; }
            if (_spare > 0f) return Event.None; bool bump = Mathf.Abs(toy.x) > Half + 0.4f && strip < 0;
            for (int i = 0; i < Lanes && !bump; i++) if (toy.y < CarHigh && Mathf.Abs(toy.z - LaneAt(i)) < CarWide * 0.5f + Body) for (int c = 0; c < _s.cars[i]; c++) bump |= Mathf.Abs(toy.x - Car(i, c)) < CarLong * 0.5f + Body;
            if (!bump) return Event.None; Lives--; _spare = 1f; return Lives <= 0 ? Event.Lost : Event.Bump;
        }
    }
}
