using UnityEngine;

namespace ShiftJam
{
    /// <summary>A balloon seen from the side (D-0489): flame and letting air out move it up and down, the wind of each layer of air
    /// moves it sideways. Land on one pad after the other.</summary>
    public sealed class BalloonRun
    {
        public enum Event { None, Landed, Bumped, Won, Late }
        public const float Half = 18f, Top = 15.5f, Layer = 4f;
        public const int Layers = 4;
        private readonly BalloonSettings _s;
        private readonly System.Random _dice;
        private bool _down = true;
        public readonly float[] Winds = new float[Layers];
        /// <summary>The middle under its basket.</summary>
        public Vector2 At;
        public float Heat = 0.4f, Speed;
        public float Pad { get; private set; }
        public int Landings { get; private set; }
        public float Left { get; private set; }
        public bool Won => Landings >= _s.landings;
        public bool Over => Won || Left <= 0f;

        public BalloonRun(BalloonSettings s, int seed) { _s = s; _dice = new System.Random(seed); Left = s.seconds; Round(); }
        private BalloonRun(BalloonRun from) { _s = from._s; Winds = from.Winds; At = from.At; Heat = from.Heat; Speed = from.Speed; Pad = from.Pad; }

        private float Next(float a, float b) => a + (b - a) * (float)_dice.NextDouble();
        /// <summary>Other winds and another pad, at least a third of the field away.</summary>
        private void Round() { float way = _dice.Next(2) * 2 - 1; for (int i = 0; i < Layers; i++) { Winds[i] = way * Next(_s.weak, _s.strong) * (i == 0 ? 0.5f : 1f); way = -way; } float was = Landings == 0 ? At.x : Pad; do Pad = Next(-Half + 3f, Half - 3f); while (Mathf.Abs(Pad - was) < 11f); }

        /// <summary>The wind at a height; it changes smoothly from layer to layer, and lies still on the ground.</summary>
        public float Wind(float y) { float p = Mathf.Clamp(y / Layer - 0.5f, 0f, Layers - 1f); int i = Mathf.Min(Layers - 2, (int)p); return Mathf.Lerp(Winds[i], Winds[i + 1], Mathf.SmoothStep(0f, 1f, p - i)) * Mathf.Clamp01(y / 1f); }

        /// <param name="will">Above zero flame, below zero lets air out.</param>
        public Event Tick(float dt, int will)
        {
            if (Over) return Event.None; Left -= dt; if (Left <= 0f) return Event.Late; float hit = Move(dt, will); if (hit <= 0f) return Event.None;
            if (hit > _s.soft) { Speed = hit * 0.45f; Heat = Mathf.Max(Heat, 0.42f); _down = false; return Event.Bumped; }
            if (Mathf.Abs(At.x - Pad) > _s.pad) return Event.None; Landings++; if (Won) return Event.Won; Round(); Heat = 0.45f; return Event.Landed;
        }
        /// <summary>How fast it came down if it touched the ground just now, else 0.</summary>
        private float Move(float dt, int will)
        {
            Heat = Mathf.Clamp01(Heat + (will > 0 ? _s.flame : will < 0 ? -_s.let : -_s.cools) * dt); Speed += ((Heat - 0.5f) * _s.lift - Speed) * (1f - Mathf.Exp(-_s.settles * dt)); At.x = Mathf.Clamp(At.x + Wind(At.y) * dt, -Half, Half); At.y += Speed * dt;
            if (At.y >= Top) { At.y = Top; Speed = Mathf.Min(0f, Speed); } if (At.y > 0f) { _down = false; return 0f; } float was = -Speed; At.y = 0f; Speed = 0f; bool first = !_down; _down = true; return first ? Mathf.Max(0.01f, was) : 0f;
        }

        /// <summary>Softly down from here: what to do now, and for the robots where that would end.</summary>
        public int Descend() => At.y < 3f ? Speed < -1.6f ? 1 : Speed > -1.1f ? -1 : 0 : Speed < -3.4f ? 1 : Speed > -2.8f ? -1 : 0;
        public float LandsAt() { var r = new BalloonRun(this) { _down = false }; for (int i = 0; i < 900 && !r._down; i++) r.Move(1f / 30f, r.Descend()); return r.At.x; }
    }
}
