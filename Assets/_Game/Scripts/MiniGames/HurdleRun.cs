using UnityEngine;

namespace ShiftJam
{
    /// <summary>Heats against three others over hurdles (D-0514). Places are seen from the start of the toy's own lane, z along it.</summary>
    public sealed class HurdleRun
    {
        public enum Event { None, Early, Go, Hit, Around, Heat, Won, Lost }
        public const int Others = 3, Hurdles = 5;
        public const float Length = 60f, Lane = 2.8f, First = 12f, Apart = 10f, Pause = 1.6f;
        private readonly HurdleSettings _s;
        private readonly System.Random _dice;
        private readonly float[] _pace = new float[Others], _down = new float[Others];
        private readonly int[] _next = new int[Others];
        public readonly float[] At = new float[Others];
        public readonly bool[] Fallen = new bool[Hurdles];
        public int Heat { get; private set; }
        /// <summary>Over 0: the start is still to come.</summary>
        public float Wait { get; private set; }
        public int Passed { get; private set; }
        public int Place { get; private set; }
        /// <summary>Over 0: a heat is won and the next one follows.</summary>
        public float Rest { get; private set; }
        public bool Over { get; private set; }

        public HurdleRun(HurdleSettings s, int seed) { _s = s; _dice = new System.Random(seed); Line(); }
        public static float Hurdle(int i) => First + i * Apart;
        private void Line() { Wait = _s.countdown + (float)_dice.NextDouble() * 1.2f; Passed = 0; Place = 1; System.Array.Clear(Fallen, 0, Hurdles); for (int i = 0; i < Others; i++) { At[i] = 0f; _next[i] = 0; _down[i] = 0f; _pace[i] = _s.paces[Heat] + ((float)_dice.NextDouble() * 2f - 1f) * _s.paceSpread; } }

        /// <summary>True: the next heat begins, the toy belongs on the line.</summary>
        public bool Again(float dt) { if (Over || Rest <= 0f || (Rest -= dt) > 0f) return false; Rest = 0f; Heat++; Line(); return true; }

        public Event Tick(float dt, Vector3 toy)
        {
            if (Over || Rest > 0f) return Event.None;
            if (Wait > 0f) { if (toy.z > 0.5f) { Wait = _s.countdown; return Event.Early; } return (Wait -= dt) <= 0f ? Event.Go : Event.None; }
            for (int i = 0; i < Others; i++) { bool was = At[i] >= Length; if (was) { At[i] = Mathf.Min(Length + 5f, At[i] + _pace[i] * dt * 0.6f); continue; } if (_down[i] > 0f) _down[i] -= dt; At[i] += _pace[i] * dt * (_down[i] > 0f ? 0.3f : 1f); if (_next[i] < Hurdles && At[i] >= Hurdle(_next[i])) { _next[i]++; if (_dice.NextDouble() < _s.trips) _down[i] = 0.5f; } if (At[i] >= Length) Place++; }
            if (Passed < Hurdles && toy.z >= Hurdle(Passed)) { if (Mathf.Abs(toy.x) > Lane * 0.5f) return Event.Around; int h = Passed++; if (toy.y < _s.clear) { Fallen[h] = true; return Event.Hit; } return Event.None; }
            if (toy.z < Length) return Place > Others ? Lose() : Event.None; if (Place > 1) return Lose(); if (Heat + 1 >= _s.paces.Length) { Over = true; return Event.Won; } Rest = Pause; return Event.Heat;
        }
        private Event Lose() { Over = true; return Event.Lost; }

        /// <summary>How high one of the others is over the ground.</summary>
        public float High(int i) { if (_down[i] > 0f) return 0f; float near = float.MaxValue; for (int h = 0; h < Hurdles; h++) near = Mathf.Min(near, Mathf.Abs(At[i] - Hurdle(h))); near /= 4f; return near >= 1f ? 0f : 1.9f * (1f - near * near); }
        public bool Down(int i) => _down[i] > 0f;
    }
}
