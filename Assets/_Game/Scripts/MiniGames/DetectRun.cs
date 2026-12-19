using System.Collections.Generic;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>One hunt with the detector (D-0463), no scene objects. Everything is seen from above.</summary>
    public sealed class DetectRun
    {
        public enum Event { None, Beep, Nothing, Found }
        private readonly DetectSettings _s;
        private float _beep, _calm;
        private Vector2 _stood;
        private bool _dug;
        /// <summary>Which of the places hold a treasure, and which were dug up.</summary>
        public readonly List<int> Places = new List<int>(), Found = new List<int>();
        private readonly IReadOnlyList<Vector2> _spots;
        public float Time { get; private set; }
        public float Left => _s.seconds - Time;
        public bool All => Found.Count == Places.Count;
        public int Last { get; private set; } = -1;

        public DetectRun(DetectSettings s, IReadOnlyList<Vector2> spots, Vector2 toy, int seed)
        {
            _s = s; _spots = spots; _stood = toy; _dug = true; var dice = new System.Random(seed);
            for (int tries = 0; tries < 4000 && Places.Count < s.treasures; tries++)
            {
                int i = dice.Next(spots.Count); float apart = tries < 2000 ? s.apart : s.apart * 0.5f; bool ok = (spots[i] - toy).magnitude > apart;
                foreach (int p in Places) ok &= (spots[p] - spots[i]).magnitude > apart; if (ok) Places.Add(i);
            }
        }

        /// <summary>How far the nearest one is that was not found yet.</summary>
        public float Near(Vector2 toy, out int place) { float near = float.MaxValue; place = -1; foreach (int p in Places) if (!Found.Contains(p)) { float d = (_spots[p] - toy).magnitude; if (d < near) { near = d; place = p; } } return near; }

        public Event Tick(float dt, Vector2 toy)
        {
            if (All || Left <= 0f) return Event.None; Time += dt; float near = Near(toy, out int place);
            if ((toy - _stood).magnitude > _s.still) { _stood = toy; _calm = 0f; _dug = false; }
            else if (!_dug && (_calm += dt) >= _s.digs) { _dug = true; if (near > _s.reach) return Event.Nothing; Found.Add(place); Last = place; return Event.Found; }
            if ((_beep -= dt) > 0f) return Event.None; _beep = Mathf.Lerp(_s.beeps.x, _s.beeps.y, Mathf.Clamp01((near - _s.reach * 0.5f) / _s.hears)); return Event.Beep;
        }
    }
}
