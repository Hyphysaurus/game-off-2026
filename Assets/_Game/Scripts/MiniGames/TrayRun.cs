using UnityEngine;

namespace ShiftJam
{
    /// <summary>Loads to carry from table to table through gates; a stack leans against every change of speed and swings on (D-0517).
    /// Places are seen from the yard's middle, z from the first table to the second.</summary>
    public sealed class TrayRun
    {
        public enum Event { None, Take, Gate, Drop, Load, Won, Lost }
        public const float Table = 13.5f, Reach = 2.4f, GateHalf = 1.7f;
        public static readonly Vector2[] Gates = { new Vector2(-3f, -6.5f), new Vector2(3f, 0f), new Vector2(-3f, 6.5f) };
        private readonly TraySettings _s;
        private Vector2 _was, _pace, _turning;
        private bool _known;
        public Vector2 Lean { get; private set; }
        public bool Carries { get; private set; }
        public int Load { get; private set; }
        public int Passed { get; private set; }
        public int Dropped { get; private set; }
        public float Left { get; private set; }
        public bool Won => Load >= _s.sway.Length;
        public bool Over => Won || Left <= 0f;

        public TrayRun(TraySettings s) { _s = s; Left = s.seconds; }
        /// <summary>The first load goes away from the near table, the next one comes back.</summary>
        public bool Back => Load % 2 == 1;
        public Vector2 From => new Vector2(0f, Back ? Table : -Table);
        /// <summary>Where to go now: the table with the load, the next gate, or the other table.</summary>
        public Vector2 Goal => !Carries ? From : Passed < Gates.Length ? Gates[GateNow] : -From;
        public int GateNow => Back ? Gates.Length - 1 - Passed : Passed;
        /// <summary>The toy was put somewhere else.</summary>
        public void Jumped() => _known = false;

        public Event Tick(float dt, Vector2 toy)
        {
            if (Over || dt <= 0f) return Event.None; Left -= dt; if (Left <= 0f) return Event.Lost;
            Vector2 pace = _known ? (toy - _was) / dt : Vector2.zero; if (!_known) _pace = Vector2.zero; float z0 = _was.y; _was = toy; bool known = _known; _known = true; pace = Vector2.Lerp(_pace, pace, 1f - Mathf.Exp(-25f * dt)); Vector2 change = pace - _pace; _pace = pace;
            if (!Carries) { if ((toy - From).magnitude > Reach) return Event.None; Carries = true; Passed = 0; Lean = _turning = Vector2.zero; return Event.Take; }
            // small steps, so that it swings the same at any frame rate
            float w = _s.swing, push = _s.sway[Load] * w; _turning -= change * push; int steps = Mathf.Max(1, Mathf.CeilToInt(dt / 0.01f)); float h = dt / steps; Vector2 lean = Lean; for (int i = 0; i < steps; i++) { _turning += (-w * w * lean - 2f * _s.calm * w * _turning) * h; lean += _turning * h; } Lean = lean;
            if (Lean.sqrMagnitude > 1f) { Carries = false; Dropped++; return Event.Drop; }
            if (Passed < Gates.Length) { Vector2 g = Gates[GateNow]; if (known && (z0 - g.y) * (toy.y - g.y) <= 0f && z0 != toy.y && Mathf.Abs(toy.x - g.x) <= GateHalf) { Passed++; return Event.Gate; } return Event.None; }
            if ((toy + From).magnitude > Reach) return Event.None; Carries = false; Load++; return Won ? Event.Won : Event.Load;
        }
    }
}
