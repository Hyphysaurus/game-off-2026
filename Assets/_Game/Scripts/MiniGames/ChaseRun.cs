using System.Collections.Generic;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>The places the rabbit can run over (D-0471): a net of points a step apart, each knowing the ones beside it.</summary>
    public sealed class ChaseGround
    {
        public readonly Vector3[] Places;
        public readonly int[][] Beside;
        private readonly int[] _room;
        public ChaseGround(Vector3[] places, float step)
        {
            Places = places; Beside = new int[places.Length][]; _room = new int[places.Length]; var at = new Dictionary<Vector2Int, int>(); Vector3 o = places.Length > 0 ? places[0] : Vector3.zero;
            Vector2Int Key(Vector3 p) => new Vector2Int(Mathf.RoundToInt((p.x - o.x) / step), Mathf.RoundToInt((p.z - o.z) / step)); for (int i = 0; i < places.Length; i++) at[Key(places[i])] = i;
            for (int i = 0; i < places.Length; i++)
            {
                Vector2Int k = Key(places[i]); var next = new List<int>();
                for (int dx = -1; dx <= 1; dx++) for (int dy = -1; dy <= 1; dy++) if ((dx != 0 || dy != 0) && at.TryGetValue(k + new Vector2Int(dx, dy), out int n) && (dx == 0 || dy == 0 || (at.ContainsKey(k + new Vector2Int(dx, 0)) && at.ContainsKey(k + new Vector2Int(0, dy))))) next.Add(n);
                Beside[i] = next.ToArray(); for (int dx = -3; dx <= 3; dx++) for (int dy = -3; dy <= 3; dy++) if (at.ContainsKey(k + new Vector2Int(dx, dy))) _room[i]++;
            }
        }
        /// <summary>How open it is there: 49 is nothing in the way, a corner has far less.</summary>
        public int Room(int place) => _room[place];
    }

    /// <summary>One hunt (D-0471), no scene objects.</summary>
    public sealed class ChaseRun
    {
        private readonly ChaseSettings _s;
        private readonly ChaseGround _g;
        private readonly System.Random _dice;
        private int _from, _to, _before = -1;
        private float _way, _breath;
        public Vector3 At => Vector3.Lerp(_g.Places[_from], _g.Places[_to], _way);
        public Vector3 Ahead => _g.Places[_to] - _g.Places[_from];
        public bool Runs => _from != _to;
        public bool Tired { get; private set; }
        public int Place => _to;
        public int Caught { get; private set; }
        public float Time { get; private set; }
        public float Left => _s.seconds - Time;
        public bool Won => Caught >= _s.catches;
        public bool Over => Won || Left <= 0f;

        public ChaseRun(ChaseSettings s, ChaseGround ground, Vector3 toy, int seed) { _s = s; _g = ground; _dice = new System.Random(seed); Hide(toy); }

        private void Hide(Vector3 toy)
        {
            int best = 0; float far = -1f; for (int tries = 0; tries < 60; tries++) { int i = _dice.Next(_g.Places.Length); if (_g.Room(i) < 30) continue; float d = Flat(_g.Places[i] - toy); if (d >= _s.away) { best = i; break; } if (d > far) { far = d; best = i; } }
            _from = _to = best; _way = 0f; _before = -1; _breath = 0f; Tired = false;
        }
        private static float Flat(Vector3 v) { v.y = 0f; return v.magnitude; }

        /// <returns>True when it was caught in this step.</returns>
        public bool Tick(float dt, Vector3 toy)
        {
            if (Over) return false; Time += dt; float near = Flat(At - toy);
            if (near < _s.reach && Mathf.Abs(At.y - toy.y) < 3f) { Caught++; if (!Won) Hide(toy); return true; }
            if (Runs || near < _s.shy) { _breath += dt; if (_breath >= (Tired ? _s.rests : _s.breath)) { _breath = 0f; Tired = !Tired; } } else if (!Tired) _breath = Mathf.Max(0f, _breath - dt);
            float go = (Tired ? _s.tired : _s.runs) * dt;
            for (int guard = 0; go > 0f && guard < 8; guard++)
            {
                if (!Runs) { if (near >= _s.shy) return false; Choose(toy); if (!Runs) return false; }
                float span = Mathf.Max(0.01f, Flat(Ahead)), rest = (1f - _way) * span; if (go < rest) { _way += go / span; return false; }
                go -= rest; _before = _from; _from = _to; _way = 0f; if (near < _s.shy) Choose(toy);
            }
            return false;
        }

        /// <summary>Away from the toy, sooner over open floor than into a corner, and not back where it came from.</summary>
        private void Choose(Vector3 toy)
        {
            int pick = _from; float best = float.MinValue; foreach (int n in _g.Beside[_from]) { Vector3 step = (_g.Places[n] - _g.Places[_from]).normalized; float w = Flat(_g.Places[n] + step * 4f - toy) + _g.Room(n) * 0.12f - (n == _before ? 3f : 0f) + (float)_dice.NextDouble() * 0.8f; if (w > best) { best = w; pick = n; } }
            _to = pick;
        }
    }
}
