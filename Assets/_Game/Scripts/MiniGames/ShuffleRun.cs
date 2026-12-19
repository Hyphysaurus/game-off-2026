using System;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>One game of shuffleboard (D-0475). x is across the lane, y along it from the near end. Discs with an even number are the
    /// player's. Everything moves in steps of one length, so the frame rate changes nothing.</summary>
    public sealed class ShuffleRun
    {
        public const float Tiny = 1f / 120f;
        [Flags] public enum Event { None = 0, Slid = 1, Knock = 2, Rest = 4 }
        public readonly Vector2[] At;
        public readonly bool[] On;
        private readonly Vector2[] _speed;
        private readonly ShuffleSettings _s;
        private readonly System.Random _dice;
        private float _rest, _held, _think;
        private bool _pressed;

        public int Thrown { get; private set; }
        public float Aim { get; private set; }
        public float Strength { get; private set; }
        public bool Moving { get; private set; }
        public bool Over => Thrown >= At.Length && !Moving;
        public bool Yours => !Moving && !Over && Thrown % 2 == 0;

        public ShuffleRun(ShuffleSettings s, int seed) { _s = s; _dice = new System.Random(seed); At = new Vector2[s.each * 2]; On = new bool[At.Length]; _speed = new Vector2[At.Length]; _think = s.thinks; }

        public int Worth(int disc) { if (!On[disc]) return 0; float far = (At[disc] - new Vector2(0f, _s.rings)).magnitude; for (int i = 0; i < _s.ringRadius.Length; i++) if (far <= _s.ringRadius[i]) return _s.ringPoints[i]; return 0; }
        public int Points(int side) { int all = 0; for (int i = side; i < Thrown; i += 2) all += Worth(i); return all; }

        public Event Tick(float dt, float stick, bool held)
        {
            Event what = Event.None; if (Over) return what; _rest += dt;
            while (_rest >= Tiny)
            {
                _rest -= Tiny; if (Moving) { what |= Move(); continue; } if (Over) break;
                if (Thrown % 2 == 1) { if ((_think -= Tiny) <= 0f) { Computer(); what |= Event.Slid; } continue; }
                if (held) { _pressed = true; _held += Tiny; Strength = Mathf.PingPong(_held / _s.fills, 1f); continue; }
                if (_pressed && _held < 0.06f) { _pressed = false; _held = Strength = 0f; }   // a tap is no slide
                if (_pressed) { Slide(Aim, Mathf.Lerp(_s.slowest, _s.fastest, Strength)); what |= Event.Slid; continue; }
                Aim = Mathf.Clamp(Aim + stick * _s.turns * Tiny, -_s.widest, _s.widest);
            }
            return what;
        }

        private void Slide(float degrees, float speed)
        {
            float a = degrees * Mathf.Deg2Rad; At[Thrown] = Vector2.zero; On[Thrown] = true; _speed[Thrown] = new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * speed; Thrown++; Moving = true; _pressed = false; _held = 0f; Strength = 0f; _think = _s.thinks;
        }

        private Event Move()
        {
            Event what = Event.None; bool any = false;
            for (int i = 0; i < Thrown; i++)
            {
                if (!On[i]) continue; float v = _speed[i].magnitude; if (v <= 0f) continue; float slower = Mathf.Max(0f, v - _s.drag * Tiny); At[i] += _speed[i] * ((v + slower) * 0.5f / v * Tiny); _speed[i] *= slower / v; any |= slower > 0f;
                if (Mathf.Abs(At[i].x) > _s.wide * 0.5f || At[i].y > _s.lane || At[i].y < -_s.disc * 2f) { On[i] = false; _speed[i] = Vector2.zero; }
            }
            for (int i = 0; i < Thrown; i++) for (int j = i + 1; j < Thrown; j++)
            {
                if (!On[i] || !On[j]) continue; Vector2 d = At[j] - At[i]; float far = d.magnitude, over = _s.disc * 2f - far; if (over <= 0f) continue; Vector2 n = far > 0.0001f ? d / far : Vector2.up; At[i] -= n * (over * 0.5f); At[j] += n * (over * 0.5f);
                float into = Vector2.Dot(_speed[i] - _speed[j], n); if (into <= 0f) continue; Vector2 push = n * (into * (1f + _s.bounce) * 0.5f); _speed[i] -= push; _speed[j] += push; any = true; if (into > 0.6f) what |= Event.Knock;
            }
            if (!any) { Moving = false; what |= Event.Rest; } return what;
        }

        /// <summary>The speed at which a disc comes to rest this far on.</summary>
        public static float SpeedFor(ShuffleSettings s, float far) => Mathf.Sqrt(2f * s.drag * Mathf.Max(0f, far));
        private void Computer()
        {
            var to = new Vector2(0f, _s.rings); float more = 1f; int best = -1; for (int i = 0; i < Thrown; i += 2) if (Worth(i) > (best < 0 ? 0 : Worth(best))) best = i;
            if (best >= 0 && _dice.NextDouble() < _s.knocks) { to = At[best]; more = 1.12f; }
            float Off() => (float)(_dice.NextDouble() + _dice.NextDouble() - 1.0); Slide(Mathf.Atan2(to.x, to.y) * Mathf.Rad2Deg + Off() * _s.offAim, SpeedFor(_s, to.magnitude) * more * (1f + Off() * _s.offStrength));
        }
    }
}
