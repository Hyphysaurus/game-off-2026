using UnityEngine;

namespace ShiftJam
{
    /// <summary>The ball that must not come down (D-0478). Places are from the middle of the field; y is up from the floor.</summary>
    public sealed class AloftRun
    {
        public const float Head = 1.8f;
        public enum Event { None, Hit, Fell }
        private readonly AloftSettings _s;
        private readonly System.Random _dice;
        private Vector3 _speed;
        private float _fall;
        public Vector3 At { get; private set; }
        /// <summary>Where it comes down to the toy's head.</summary>
        public Vector2 Mark { get; private set; }
        public int Hits { get; private set; }
        public bool Over { get; private set; }

        public AloftRun(AloftSettings s, int seed) { _s = s; _dice = new System.Random(seed); At = Vector3.up * (Head + s.ball); Throw(); }

        private void Throw()
        {
            float time = Mathf.Max(_s.shortest, _s.first - _s.less * Hits), far = Mathf.Min(_s.furthest, _s.near + _s.more * Hits); var from = new Vector2(At.x, At.z); Vector2 to = from;
            for (int i = 0; i < 40; i++) { float a = (float)(_dice.NextDouble() * 2.0 * System.Math.PI); to = from + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * far; if (to.magnitude <= _s.half) break; }
            if (to.magnitude > _s.half) to = from.magnitude > 0.1f ? from - from.normalized * Mathf.Min(far, from.magnitude + _s.half) : from;
            Mark = to; _fall = 8f * _s.high / (time * time); Vector2 flat = (to - from) / time; _speed = new Vector3(flat.x, _fall * time * 0.5f, flat.y);
        }

        public Event Tick(float dt, Vector3 toy)
        {
            if (Over) return Event.None; At += _speed * dt + Vector3.down * (0.5f * _fall * dt * dt); _speed += Vector3.down * (_fall * dt);
            float top = toy.y + Head + _s.ball; var off = new Vector2(At.x - toy.x, At.z - toy.z);
            if (_speed.y < 0f && At.y <= top && At.y > toy.y + 0.5f && off.magnitude <= _s.reach) { At = new Vector3(At.x, Head + _s.ball, At.z); Hits++; Throw(); return Event.Hit; }
            if (At.y > _s.ball) return Event.None; At = new Vector3(At.x, _s.ball, At.z); Over = true; return Event.Fell;
        }
    }
}
