using UnityEngine;

namespace ShiftJam
{
    /// <summary>The turning bar (D-0455), no scene objects. The hub is zero, y is the height of the feet over the mat.</summary>
    public sealed class SkipRun
    {
        public enum Event { None, Hop, Turn, Hit, Left }
        private readonly SkipSettings _s;
        private readonly System.Random _dice;
        private float _way = 1f, _turning;
        private int _next;
        private bool _swapped = true;
        public float Angle { get; private set; }
        public int Hops { get; private set; }
        public bool Over { get; private set; }
        /// <summary>Degrees a second, minus the other way round.</summary>
        public float Speed { get; private set; }

        public SkipRun(SkipSettings s, int seed, Vector3 toy) { _s = s; _dice = new System.Random(seed); _next = s.turnsFrom; Angle = Bearing(toy) + 60f; }
        private static float Bearing(Vector3 p) => Mathf.Atan2(p.x, p.z) * Mathf.Rad2Deg;

        public Event Tick(float dt, Vector3 toy)
        {
            if (Over) return Event.None;
            float far = new Vector2(toy.x, toy.z).magnitude; if (far > _s.length + 1f) { Over = true; return Event.Left; }
            Event what = Event.None; float full = Mathf.Min(_s.fastest, _s.slowest + _s.faster * Hops), part = 1f;
            if (_turning > 0f)
            {
                _turning -= dt; float half = _s.turnTime * 0.5f; part = Mathf.Clamp01(Mathf.Abs(_turning - half) / half);
                if (!_swapped && _turning <= half) { _swapped = true; _way = -_way; }
            }
            Speed = _way * full * part; float before = Mathf.DeltaAngle(Angle, Bearing(toy)); Angle = Mathf.Repeat(Angle + Speed * dt, 360f); float after = Mathf.DeltaAngle(Angle, Bearing(toy));
            bool crossed = before * after <= 0f && Mathf.Abs(before) < 90f && Mathf.Abs(after) < 90f && before != 0f, near = Mathf.Abs(after) < 90f && far * Mathf.Sin(Mathf.Abs(after) * Mathf.Deg2Rad) < _s.thick * 0.5f + 0.3f;
            if ((crossed || near) && toy.y < _s.top) { Over = true; return Event.Hit; }
            if (!crossed) return what;
            Hops++; what = Event.Hop;
            if (Hops >= _next && _turning <= 0f) { _next = Hops + _dice.Next(_s.between.x, _s.between.y + 1); _turning = _s.turnTime; _swapped = false; what = Event.Turn; }
            return what;
        }
    }
}
