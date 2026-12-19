using System.Collections.Generic;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>A line that follows the toy's own way (D-0512). Places are seen from the yard's middle.</summary>
    public sealed class DuckRun
    {
        public enum Event { None, Join, Broke, Won, Lost }
        public const float Half = 8f, Reach = 1.2f, First = 1.6f;
        private const float Bit = 0.12f;
        private readonly DuckSettings _s;
        private readonly System.Random _dice;
        /// <summary>The way behind the toy, the newest first.</summary>
        private readonly LinkedList<Vector2> _way = new LinkedList<Vector2>();
        private float _safe;
        public readonly List<Vector2> Line = new List<Vector2>(), Looks = new List<Vector2>();
        public Vector2 Waits { get; private set; }
        public int Best { get; private set; }
        public int Ran { get; private set; }
        public float Left { get; private set; }
        public bool Won => Line.Count >= _s.goal;
        public bool Over => Won || Left <= 0f;

        public DuckRun(DuckSettings s, int seed, Vector2 toy) { _s = s; _dice = new System.Random(seed); Left = s.seconds; _way.AddFirst(toy); Put(toy); }

        private void Put(Vector2 toy)
        {
            Vector2 best = Vector2.zero; float most = float.MinValue; for (int i = 0; i < 14; i++) { var at = new Vector2((float)_dice.NextDouble() * 2f - 1f, (float)_dice.NextDouble() * 2f - 1f) * (Half - 0.9f); float free = 2.2f, far = (at - toy).magnitude; foreach (Vector2 d in Line) free = Mathf.Min(free, (d - at).magnitude); float good = free * 2f + Mathf.Min(far, 4f) + (float)_dice.NextDouble() * 2f; if (good > most) { most = good; best = at; } } Waits = best;
        }

        public Event Tick(float dt, Vector2 toy, bool high)
        {
            if (Over) return Event.None; Left -= dt; _safe -= dt; if (Left <= 0f) return Event.Lost; toy = new Vector2(Mathf.Clamp(toy.x, -Half - 6f, Half + 6f), Mathf.Clamp(toy.y, -Half - 6f, Half + 6f));
            Vector2 head = _way.First.Value; float gone = (toy - head).magnitude; while (gone >= Bit) { head = Vector2.MoveTowards(head, toy, Bit); _way.AddFirst(head); gone -= Bit; }
            Follow(toy); int keep = Mathf.CeilToInt((First + _s.apart * (Line.Count + 2)) / Bit) + 4; while (_way.Count > keep) _way.RemoveLast();
            if (!high && _safe <= 0f) for (int i = 2; i < Line.Count; i++) if ((Line[i] - toy).sqrMagnitude < _s.touch * _s.touch) { Ran = Line.Count - i; Line.RemoveRange(i, Ran); Looks.RemoveRange(i, Ran); _safe = 0.8f; return Event.Broke; }
            if ((Waits - toy).sqrMagnitude > Reach * Reach) return Event.None; Vector2 end = Line.Count > 0 ? Line[Line.Count - 1] : Waits; Line.Add(end); Looks.Add(Vector2.up); if (Line.Count > Best) Best = Line.Count; if (Won) return Event.Won; Follow(toy); Put(toy); return Event.Join;
        }

        /// <summary>Each stands so far back along the way.</summary>
        private void Follow(Vector2 toy)
        {
            int n = 0; float want = First, sum = 0f; Vector2 a = toy; foreach (Vector2 b in _way) { if (n >= Line.Count) break; float d = (b - a).magnitude; while (n < Line.Count && sum + d >= want && d > 0f) { Line[n] = Vector2.Lerp(a, b, (want - sum) / d); Looks[n] = a - b; n++; want += _s.apart; } sum += d; a = b; }
            for (; n < Line.Count; n++) { Line[n] = a; if (Looks[n] == Vector2.zero) Looks[n] = Vector2.up; }
        }
    }
}
