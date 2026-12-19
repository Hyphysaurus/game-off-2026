using System.Collections.Generic;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>One round of catching (D-0454), no scene objects. Flat: the middle of the cloth is zero.</summary>
    public sealed class FruitRun
    {
        public struct Thing { public Vector2 At; public int Kind; public float Left, Whole; public int Id; }
        public enum Event { None, Caught, Bomb, Dropped }
        private readonly FruitSettings _s;
        private readonly System.Random _dice;
        private float _next = 0.6f;
        private int _ids;
        public readonly List<Thing> Falling = new List<Thing>();
        public int Points { get; private set; }
        public float Time { get; private set; }
        public float Left => Mathf.Max(0f, _s.seconds - Time);
        public bool Over => Time >= _s.seconds;

        public FruitRun(FruitSettings s, int seed) { _s = s; _dice = new System.Random(seed); }
        private float R(float a, float b) => a + (float)_dice.NextDouble() * (b - a);

        /// <returns>The most important thing that happened.</returns>
        public Event Tick(float dt, Vector2 toy)
        {
            if (Over) return Event.None;
            Time += dt; float late = Mathf.Clamp01(Time / _s.seconds); Event what = Event.None;
            if ((_next -= dt) <= 0f && Left > _s.fall.y)
            {
                _next += Mathf.Lerp(_s.every.x, _s.every.y, late); float all = 0f; foreach (FruitSettings.Kind k in _s.kinds) all += k.often;
                float pick = R(0f, all); int kind = 0; while (kind < _s.kinds.Length - 1 && (pick -= _s.kinds[kind].often) > 0f) kind++;
                float whole = Mathf.Lerp(_s.fall.x, _s.fall.y, late); bool bad = _s.kinds[kind].points < 0;
                // every other bomb comes down where the toy stands, so standing still is no answer
                Vector2 at = bad && R(0f, 1f) < 0.5f ? new Vector2(Mathf.Clamp(toy.x, -_s.half, _s.half), Mathf.Clamp(toy.y, -_s.half, _s.half)) : new Vector2(R(-_s.half, _s.half), R(-_s.half, _s.half));
                Falling.Add(new Thing { At = at, Kind = kind, Left = whole, Whole = whole, Id = _ids++ });
            }
            for (int i = Falling.Count - 1; i >= 0; i--)
            {
                Thing t = Falling[i]; t.Left -= dt; Falling[i] = t; bool bad = _s.kinds[t.Kind].points < 0; float near = (t.At - toy).magnitude;
                // fruit can be caught a moment before it lands, a bomb goes off when it lands
                if (!bad && t.Left < 0.14f && near <= _s.reach) { Points += _s.kinds[t.Kind].points; Falling.RemoveAt(i); if (what != Event.Bomb) what = Event.Caught; continue; }
                if (t.Left > 0f) continue;
                Falling.RemoveAt(i);
                if (bad && near <= _s.blast) { Points = Mathf.Max(0, Points + _s.kinds[t.Kind].points); what = Event.Bomb; } else if (what == Event.None) what = Event.Dropped;
            }
            return what;
        }
    }
}
