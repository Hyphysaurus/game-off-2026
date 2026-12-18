using System;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>An oval of track: two long sides, two short ones, four bends to the left (D-0426). Starts at 0, 0 heading down z.</summary>
    [Serializable]
    public struct RailOval
    {
        public float longSide, shortSide, radius;
        public float Bend => Mathf.PI * 0.5f * radius;
        public float Length => 2f * (longSide + shortSide) + 4f * Bend;
        public float Wrap(float s) => Mathf.Repeat(s, Length);

        public void At(float s, out Vector3 at, out Vector3 ahead, out bool bend)
        {
            s = Wrap(s);
            at = Vector3.zero; ahead = Vector3.back; bend = false;
            for (int side = 0; ; side = (side + 1) & 3)
            {
                float straight = (side & 1) == 0 ? longSide : shortSide;
                Vector3 left = new Vector3(-ahead.z, 0f, ahead.x);
                if (s <= straight) { at += ahead * s; return; }
                s -= straight; at += ahead * straight;
                if (s < Bend)
                {
                    float a = s / radius;
                    at += ahead * (Mathf.Sin(a) * radius) + left * ((1f - Mathf.Cos(a)) * radius);
                    ahead = ahead * Mathf.Cos(a) + left * Mathf.Sin(a);
                    bend = true;
                    return;
                }
                s -= Bend; at += (ahead + left) * radius; ahead = left;
            }
        }
    }

    /// <summary>One timed run of the toy train, without any Unity object: how fast, where, what it carries. Both stations take
    /// the load that is aboard and give the next.</summary>
    public sealed class TrainRun
    {
        private readonly TrainSettings _s;
        private readonly RailOval _track;
        private readonly float _first, _second;
        private float _grace, _wait, _tipped;

        public float S { get; private set; }
        public float Speed { get; private set; }
        public float Left { get; private set; }
        public int Delivered { get; private set; }
        public int Tips { get; private set; }
        public bool Aboard { get; private set; }
        /// <summary>The station to stop at next: 0 or 1.</summary>
        public int Next { get; private set; }
        public bool Tipped => _tipped > 0f;
        public bool Over => Left <= 0f;
        /// <summary>0 steady, 1 about to go over.</summary>
        public float Lean => Tipped ? 1f : Mathf.Clamp01(_grace / _s.bendGrace);
        public event Action Loaded, WentOver;

        public TrainRun(TrainSettings s, RailOval track, float first, float second)
        {
            _s = s; _track = track; _first = first; _second = second;
            S = first; Left = s.seconds; Aboard = true; Next = 1;   // it starts loaded at the first station
        }

        public float Mark(int station) => station == 0 ? _first : _second;
        /// <summary>How far ahead the next mark is, along the track (a little behind counts as behind).</summary>
        public float ToMark { get { float d = _track.Wrap(Mark(Next) - S); return d > _track.Length - _s.stopWithin ? d - _track.Length : d; } }

        public void Tick(float dt, float stick)
        {
            dt = Mathf.Min(dt, 0.1f);
            Left = Mathf.Max(0f, Left - dt);
            if (Over) { Speed = 0f; return; }
            if (Tipped) { _tipped -= dt; if (_tipped <= 0f) { _tipped = 0f; _grace = 0f; } return; }
            if (stick > 0.1f) Speed += _s.power * stick * dt;
            else if (stick < -0.1f) Speed += _s.brake * stick * dt;
            Speed = Mathf.Clamp(Speed - _s.drag * dt, 0f, _s.topSpeed);
            S = _track.Wrap(S + Speed * dt);
            _track.At(S, out _, out _, out bool bend);
            _grace = bend && Speed > _s.bendSpeed ? _grace + dt : Mathf.Max(0f, _grace - dt * 2f);
            if (_grace >= _s.bendGrace) { Speed = 0f; _tipped = _s.tippedSeconds; Tips++; WentOver?.Invoke(); return; }
            if (Speed < 0.4f && Mathf.Abs(ToMark) <= _s.stopWithin)
            {
                _wait += dt;
                if (_wait < _s.loadSeconds) return;
                _wait = 0f; Delivered++; Next = 1 - Next;
                Loaded?.Invoke();
            }
            else _wait = 0f;
        }

        /// <summary>A careful driver, for the lander's check: <paramref name="care"/> 1 drives at 80 percent of the bends' limit.</summary>
        public float Robot(float care)
        {
            float bends = _s.bendSpeed * (1f - 0.2f * care), room = ToMark;
            float allowed = room < 0f ? 0f : Mathf.Min(bends, Mathf.Sqrt(2f * _s.brake * (0.75f - 0.2f * care) * Mathf.Max(0f, room)));
            return Speed < allowed - 0.5f ? 1f : Speed > allowed ? -1f : 0f;
        }
    }
}
