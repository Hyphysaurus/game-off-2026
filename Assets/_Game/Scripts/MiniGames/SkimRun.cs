using UnityEngine;

namespace ShiftJam
{
    /// <summary>Stones skipped over water (D-0544): one line, distance from the thrower. The press belongs to the touch it is nearest
    /// to; one press counts for each hop, so hammering does not work.</summary>
    public sealed class SkimRun
    {
        public enum Event { None, Toss, Good, Clean, Gold, Sunk, Won, Lost }
        public enum State { Ready, Winding, Flying, Sinking, Over }
        public const float Throw = 0.6f;
        private readonly SkimSettings _s;
        private readonly System.Random _dice;
        private float _wound, _from, _to, _hop, _time, _pressed, _wait, _high;
        private bool _held;
        private readonly float _hand;
        public State Now { get; private set; }
        public float Power { get; private set; }
        public float Pace { get; private set; }
        public int Thrown { get; private set; }
        public int Skips { get; private set; }
        /// <summary>The skips of the stone under way.</summary>
        public int InARow { get; private set; }
        public float Ring { get; private set; }
        public bool RingTaken { get; private set; }
        public float Far { get; private set; }
        public float Up { get; private set; }
        /// <summary>Seconds until the stone touches the water; below 0 just after it.</summary>
        public float Touch => _hop - _time;
        public int Left => _s.stones - Thrown;
        public bool Won => Skips >= _s.skips;

        public SkimRun(SkimSettings s, int seed, float hand = 1.4f) { _s = s; _hand = hand; _dice = new System.Random(seed); Ready(); }
        private void Ready()
        {
            Now = State.Ready; Power = _wound = Far = 0f; Up = _hand; InARow = 0; RingTaken = false;
            Ring = Mathf.Lerp(_s.ringFar.x, _s.ringFar.y, (float)_dice.NextDouble());
        }
        private void Hop(float from, float seconds, float far, float high) { _from = from; _to = from + far; _hop = seconds; _time = 0f; _pressed = float.NaN; _high = high; }

        public Event Tick(float dt, bool held)
        {
            bool down = held && !_held; _held = held;
            switch (Now)
            {
                case State.Ready:
                    if (down) Now = State.Winding;
                    return Event.None;
                case State.Winding:
                    if (held) { _wound += dt / _s.fill; Power = Mathf.PingPong(_wound, 1f); return Event.None; }
                    Pace = Mathf.Lerp(_s.pace.x, _s.pace.y, Power); Now = State.Flying; Hop(0f, Throw, Pace * 0.7f, 0f); return Event.Toss;
                case State.Flying: return Fly(dt, down);
                case State.Sinking:
                    Up -= dt * 2.2f; Far += Pace * 0.12f * dt; if ((_wait -= dt) > 0f) return Event.None;
                    Thrown++; if (Left > 0 && !Won) { Ready(); return Event.None; }
                    Now = State.Over; return Won ? Event.Won : Event.Lost;
            }
            return Event.None;
        }

        private Event Fly(float dt, bool down)
        {
            _time += dt; if (down && float.IsNaN(_pressed)) _pressed = _time;
            float t = Mathf.Clamp01(_time / _hop); Far = Mathf.Lerp(_from, _to, t);
            Up = InARow == 0 ? Mathf.Lerp(_hand, 0f, t * t) : 4f * _high * t * (1f - t);
            if (_time < _hop) return Event.None;
            float off = Mathf.Abs(_pressed - _hop);
            if (float.IsNaN(_pressed)) { if (_time < _hop + _s.good) return Event.None; off = float.MaxValue; }
            if (off > _s.good) return Sink();
            bool clean = off <= _s.clean, gold = !RingTaken && Mathf.Abs(Far - Ring) <= _s.ringNear;
            InARow++; Skips += gold ? _s.ring : 1; RingTaken |= gold; Pace *= clean ? _s.keepClean : _s.keepGood;
            if (Pace < _s.sinks) { Sink(); return gold ? Event.Gold : clean ? Event.Clean : Event.Good; }
            float air = _s.air * Pace; Hop(Far, air, _s.reach * Pace * air, Mathf.Clamp(Pace * 0.12f, 0.5f, 2f));
            return gold ? Event.Gold : clean ? Event.Clean : Event.Good;
        }
        private Event Sink() { Now = State.Sinking; _wait = 0.8f; Up = 0f; return Event.Sunk; }
    }
}
