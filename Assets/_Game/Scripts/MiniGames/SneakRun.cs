using System;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Where things are on the field of the night watch, seen from its middle (x along it, y across).</summary>
    [Serializable] public sealed class SneakField
    {
        public Vector2 pad;
        public Vector2[] lamps = new Vector2[0], blocks = new Vector2[0], marbles = new Vector2[0];
        [Tooltip("A block hides what is behind a circle this big.")] public float block = 1.25f;
    }

    /// <summary>One try at the night watch (D-0481): lamps swing over the field, blocks throw shadows, marbles are fetched.</summary>
    public sealed class SneakRun
    {
        public enum Event { None, Took, Seen, Won }
        private readonly SneakSettings _s;
        private readonly SneakField _f;
        private float _lit;
        public readonly bool[] Held;
        public float Time { get; private set; }
        public int Count { get; private set; }
        public int Seens { get; private set; }
        public bool Won { get; private set; }

        public SneakRun(SneakSettings s, SneakField f, float start) { _s = s; _f = f; Time = start; Held = new bool[f.marbles.Length]; }

        /// <summary>Which way a lamp points, in degrees from straight across the field.</summary>
        public static float Aim(SneakSettings s, int lamp, float time) => s.swing * Mathf.Sin((time / s.swings[lamp % s.swings.Length] + lamp * 0.37f) * 2f * Mathf.PI);
        public static Vector2 Way(float degrees) { float a = degrees * Mathf.Deg2Rad; return new Vector2(Mathf.Sin(a), -Mathf.Cos(a)); }
        /// <summary>How far light gets from a place one way, before a block stops it.</summary>
        public static float Reach(SneakSettings s, SneakField f, Vector2 from, Vector2 way)
        {
            float far = s.length; foreach (Vector2 b in f.blocks) { Vector2 d = b - from; float along = Vector2.Dot(d, way); if (along <= 0f) continue; float off2 = d.sqrMagnitude - along * along, r2 = f.block * f.block; if (off2 >= r2) continue; far = Mathf.Min(far, along - Mathf.Sqrt(r2 - off2)); } return Mathf.Max(0f, far);
        }
        public static bool Lit(SneakSettings s, SneakField f, float time, Vector2 at)
        {
            for (int i = 0; i < f.lamps.Length; i++) { Vector2 d = at - f.lamps[i]; float far = d.magnitude; if (far > s.length || far < 0.01f) continue; Vector2 way = d / far; if (Vector2.Angle(way, Way(Aim(s, i, time))) <= s.narrow && Reach(s, f, f.lamps[i], way) >= far) return true; } return false;
        }

        public Event Tick(float dt, Vector2 toy)
        {
            if (Won) return Event.None; Time += dt; _lit = Lit(_s, _f, Time, toy) ? _lit + dt : Mathf.Max(0f, _lit - dt * 0.5f);
            if (_lit > _s.seenAfter) { _lit = -0.8f; Seens++; Count = 0; Array.Clear(Held, 0, Held.Length); return Event.Seen; }   // a moment to get away
            for (int i = 0; i < Held.Length; i++) if (!Held[i] && (_f.marbles[i] - toy).magnitude <= _s.reach) { Held[i] = true; Count++; return Event.Took; }
            if (Count < Held.Length || (_f.pad - toy).magnitude > 2.5f) return Event.None; Won = true; return Event.Won;
        }
    }
}
