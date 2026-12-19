using System;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Pushing each other off a round ring (D-0508). The toy moves by itself; this moves the others and says how hard the toy
    /// is knocked. Places are seen from the ring's middle.</summary>
    public sealed class SumoRun
    {
        [Flags] public enum Event { None = 0, Bump = 1, Gone = 2, Round = 4, Off = 8, Won = 16, Lost = 32 }
        public enum Mood { Walks, Leans, Charges, Rests, Out }
        public const float Ring = 7.5f, Touch = 1.55f, Body = 1.05f, Apart = 2f;
        public static readonly Vector2 Start = new Vector2(0f, -4f);
        public struct Foe { public Vector2 At, Go, Way; public Mood Now; public float Time, Deaf; public bool Brakes; }
        private readonly SumoSettings _s;
        private readonly System.Random _dice;
        private float _pause;
        private Vector2 _was, _goes;
        private bool _knows;
        public readonly Foe[] Foes;
        public int Round { get; private set; }
        public int Lives { get; private set; }
        public bool Won => Round >= _s.rounds.Length;
        public bool Over => Won || Lives <= 0;
        /// <summary>Between two rounds, and for a moment at the start of each, nobody moves.</summary>
        public bool Waits => _pause > 0f;

        public SumoRun(SumoSettings s, int seed) { _s = s; _dice = new System.Random(seed); Lives = s.lives; int most = 0; foreach (int n in s.rounds) most = Mathf.Max(most, n); Foes = new Foe[most]; Line(); }
        private float Roll(float a, float b) => Mathf.Lerp(a, b, (float)_dice.NextDouble());
        private void Line() { _pause = 1f; _knows = false; _goes = Vector2.zero; int n = Won ? 0 : _s.rounds[Round]; for (int i = 0; i < Foes.Length; i++) { float a = n < 2 ? 0f : Mathf.Lerp(-60f, 60f, i / (float)(n - 1)) * Mathf.Deg2Rad; Foes[i] = new Foe { At = new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * 4f, Way = Vector2.down, Now = i < n ? Mood.Walks : Mood.Out, Time = Roll(0.6f, 1.6f) + i * 0.7f }; } }

        public Event Tick(float dt, Vector2 toy, out Vector2 knock)
        {
            knock = Vector2.zero; if (Over || dt <= 0f) return Event.None; if (_pause > 0f) { _pause -= dt; return Event.None; }
            // how fast it really moves, a moment ago: pressing against one of them is no run-up
            if (_knows) _goes = Vector2.Lerp(_goes, Vector2.ClampMagnitude((toy - _was) / dt, 16f), 1f - Mathf.Exp(-22f * dt)); _was = toy; _knows = true; Event what = Event.None; int left = 0;
            if (toy.magnitude > Ring + 0.3f) { Lives--; if (Lives <= 0) return Event.Off | Event.Lost; Line(); return Event.Off; }
            for (int i = 0; i < Foes.Length; i++)
            {
                Foe f = Foes[i]; if (f.Now == Mood.Out) continue; left++; f.Time -= dt; f.Deaf -= dt; Vector2 to = toy - f.At; float far = to.magnitude; Vector2 want = Vector2.zero, way = far > 0.01f ? to / far : Vector2.up;
                switch (f.Now)
                {
                    case Mood.Walks: f.Way = way; want = way * _s.walks; if (f.At.magnitude > Ring - 1.6f && Vector2.Dot(want, f.At) > 0f) want = -f.At.normalized * _s.walks; if (f.Time <= 0f && far < 8f) { f.Now = Mood.Leans; f.Time = _s.leans; } break;
                    case Mood.Leans: if (f.Time > _s.leans * 0.35f) f.Way = way; if (f.Time <= 0f) { f.Now = Mood.Charges; f.Time = _s.runs; f.Go = f.Way * _s.charges; } break;
                    case Mood.Charges: want = f.Go; if (f.Time <= 0f || (f.At.magnitude > Ring - 2f && Vector2.Dot(f.Go, f.At) > 0f)) { f.Now = Mood.Rests; f.Time = _s.rests; f.Brakes = true; } break;
                    case Mood.Rests: if (f.Time <= 0f) { f.Now = Mood.Walks; f.Time = Roll(0.5f, 1.8f); } break;
                }
                if (f.Now != Mood.Charges) f.Go = Vector2.MoveTowards(f.Go, want, (f.Brakes ? _s.brakes : _s.stops) * dt); if (f.Now != Mood.Rests) f.Brakes = false; f.At += f.Go * dt;
                to = toy - f.At; far = to.magnitude; way = far > 0.01f ? to / far : Vector2.up;
                if (far < Touch)
                {
                    float mine = Mathf.Max(0f, Vector2.Dot(_goes, -way)), its = Mathf.Max(0f, Vector2.Dot(f.Go, way));
                    if (far < Touch - 0.35f) f.At = toy - way * (Touch - 0.35f); if (f.Deaf <= 0f && mine + its > 2f) { f.Deaf = 0.3f; knock += way * (its * _s.toToy + mine * 0.25f); f.Brakes = false; f.Go = -way * (mine * _s.toThem + its * 0.2f); if (f.Now == Mood.Charges || f.Now == Mood.Leans) { f.Now = Mood.Rests; f.Time = _s.rests * 0.6f; } what |= Event.Bump; }
                }
                for (int j = 0; j < i; j++) { if (Foes[j].Now == Mood.Out) continue; Vector2 d = f.At - Foes[j].At; float m = d.magnitude; if (m >= Apart || m < 0.01f) continue; d /= m; f.At += d * ((Apart - m) * 0.5f); Foes[j].At -= d * ((Apart - m) * 0.5f); float v = Vector2.Dot(Foes[j].Go - f.Go, d); if (v > 0f) { f.Go += d * (v * 0.8f); Foes[j].Go -= d * (v * 0.8f); } }
                if (f.At.magnitude > Ring + 0.2f) { f.Now = Mood.Out; f.Time = 0f; what |= Event.Gone; left--; } Foes[i] = f;
            }
            if (left > 0) return what; Round++; if (Won) return what | Event.Won; Line(); _pause = 1.6f; return what | Event.Round;
        }
    }
}
