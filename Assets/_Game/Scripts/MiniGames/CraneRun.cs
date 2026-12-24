using UnityEngine;

namespace ShiftJam
{
    /// <summary>A trolley on a beam, a rope, a swinging crate and three stands that take two crates each (D-0537). Seen from the front:
    /// x to the right from the middle, y up from the base.</summary>
    public sealed class CraneRun
    {
        public enum Event { None, Hooked, Placed, Broken, Won, Lost, Bumped }
        public const float Beam = 9.4f, HalfX = 8.2f, Half = 0.65f, Fetch = -7.6f, Short = 2.2f, StandHalf = 1.15f;
        /// <summary>The inner faces of the posts: the crate goes no further (his note, 22 Dec: it swung through the frame).</summary>
        public const float PostIn = HalfX + 0.85f;
        public const int OnEach = 2;
        /// <summary>Middle and top of each stand.</summary>
        public static readonly Vector2[] Stands = { new Vector2(-3.2f, 1f), new Vector2(1.6f, 2.6f), new Vector2(6.4f, 1.6f) };
        public static int All => Stands.Length * OnEach;
        private readonly CraneSettings _s;
        public readonly int[] On = new int[Stands.Length];
        private float _way, _turn;
        private Vector2 _fall;
        public float X { get; private set; } = Fetch;
        public float Rope { get; private set; } = 3f;
        /// <summary>The rope's lean, radians.</summary>
        public float Lean { get; private set; }
        public float Turning => _turn;
        public bool Holds { get; private set; } = true;
        public bool Falls { get; private set; }
        /// <summary>The crate's middle, on the hook or falling.</summary>
        public Vector2 Crate { get; private set; }
        public int Done { get; private set; }
        /// <summary>Where the last crate was put: stand, layer.</summary>
        public Vector2Int Last { get; private set; }
        public float Seconds { get; private set; }
        public bool Won => Done >= All;
        public bool Over => Won || Seconds <= 0f;

        public CraneRun(CraneSettings s) { _s = s; Seconds = s.seconds; Crate = Hook; }
        public Vector2 Hook => new Vector2(X + Mathf.Sin(Lean) * Rope, Beam - Mathf.Cos(Lean) * Rope);
        public float Top(int stand) => Stands[stand].y + On[stand] * Half * 2f;

        public Event Tick(float dt, Vector2 stick, bool let)
        {
            if (Over) return Event.None; if ((Seconds -= dt) <= 0f) return Event.Lost;
            float was = _way; _way = Mathf.MoveTowards(_way, stick.x * _s.trolley, _s.pull * dt); float x = X + _way * dt; if (Mathf.Abs(x) > HalfX) { x = Mathf.Clamp(x, -HalfX, HalfX); _way = 0f; } X = x; float longest = Beam - Half - 0.1f, rope = Mathf.Clamp(Rope - stick.y * _s.rope * dt, Short, longest), outward = (rope - Rope) / dt; Rope = rope;
            _turn += (-_s.gravity * Mathf.Sin(Lean) - (_way - was) / dt * Mathf.Cos(Lean) - 2f * outward * _turn) / Rope * dt; _turn *= Mathf.Exp(-_s.calms * dt); Lean += _turn * dt; if (Mathf.Abs(Lean) > 1.2f) { Lean = Mathf.Clamp(Lean, -1.2f, 1.2f); _turn = 0f; }
            bool bumped = false; float most = PostIn - Half, swung = X + Mathf.Sin(Lean) * Rope;
            if (Holds && Mathf.Abs(swung) > most) { float side = Mathf.Sign(swung); Lean = Mathf.Asin(Mathf.Clamp((side * most - X) / Rope, -1f, 1f)); if (_turn * side > 0f) { bumped = _turn * side * Rope > 1.2f; _turn *= -0.35f; } }
            if (Falls)
            {
                _fall += Vector2.down * (_s.gravity * 2f * dt); Crate += _fall * dt; if (Mathf.Abs(Crate.x) > most) { Crate = new Vector2(Mathf.Sign(Crate.x) * most, Crate.y); _fall.x *= -0.35f; } for (int i = 0; i < Stands.Length; i++) { if (Crate.y - Half > Top(i) || Mathf.Abs(Crate.x - Stands[i].x) >= StandHalf + Half) continue; Falls = false; if (On[i] >= OnEach || Mathf.Abs(Crate.x - Stands[i].x) > _s.beside || Crate.y - Half < Top(i) - 0.6f) return Event.Broken; Last = new Vector2Int(i, On[i]++); Done++; return Won ? Event.Won : Event.Placed; } if (Crate.y > Half) return Event.None; Falls = false; return Event.Broken;
            }
            if (!Holds) { if (X > Fetch + 0.5f) return Event.None; Holds = true; Crate = Hook; return Event.Hooked; }
            Crate = Hook;
            for (int i = 0; i < Stands.Length; i++)
            {
                float into = Top(i) - (Crate.y - Half), side = StandHalf + Half - Mathf.Abs(Crate.x - Stands[i].x); if (into <= 0f || side <= 0f) continue;
                // it comes down on the top: the rope goes no further; it runs into the side: lost
                if (into < 0.45f) { Rope = Mathf.Max(Short, Rope - into / Mathf.Max(0.3f, Mathf.Cos(Lean))); _turn *= Mathf.Exp(-6f * dt); Crate = Hook; } else { Holds = false; return Event.Broken; }
            }
            if (!let) return bumped ? Event.Bumped : Event.None; Holds = false; Falls = true; _fall = new Vector2(_way + Mathf.Cos(Lean) * _turn * Rope, Mathf.Min(0f, Mathf.Sin(Lean) * _turn * Rope));
            // from too high it breaks, wherever it lands
            float under = 0f; for (int i = 0; i < Stands.Length; i++) if (Mathf.Abs(Crate.x - Stands[i].x) < StandHalf) under = Top(i); if (Crate.y - Half - under <= _s.drop) return Event.None; Falls = false; return Event.Broken;
        }
    }
}
