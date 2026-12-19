using UnityEngine;

namespace ShiftJam
{
    /// <summary>The other team pulls all the time; a pull at the right moment brings the rope back (D-0524). Rope: over 0 is the
    /// player's side.</summary>
    public sealed class TugRun
    {
        public enum Event { None, Pull, Slip, Beaten, Won, Lost }
        private readonly TugSettings _s;
        private float _phase;
        private int _swing = -1;   // one pull for each way of the marker
        public int Team { get; private set; }
        public float Rope { get; private set; }
        /// <summary>A team is beaten and the next one waits.</summary>
        public bool Rests { get; private set; }
        public bool Won { get; private set; }
        public bool Over { get; private set; }
        private float Along => Team / (float)Mathf.Max(1, _s.teams.Length - 1);
        public float Green => Mathf.Lerp(_s.green.x, _s.green.y, Along);
        /// <summary>Where the marker is, from -1 to 1; the green is round 0.</summary>
        public float Marker => Mathf.Sin(_phase * Mathf.PI * 2f);
        public bool Used => _swing == Way;
        private int Way => Mathf.FloorToInt((_phase - 0.25f) * 2f);

        public TugRun(TugSettings s) { _s = s; Begin(); }
        private void Begin() { Rope = 0f; _phase = 0.25f; _swing = -1; Rests = false; }
        public void Next() { if (!Rests) return; Team++; Begin(); }

        public Event Tick(float dt, bool pull)
        {
            if (Over || Rests) return Event.None; _phase += dt * Mathf.Lerp(_s.swing.x, _s.swing.y, Along); Rope -= _s.teams[Team] * dt; Event what = Event.None;
            if (pull && !Used) { _swing = Way; float off = Mathf.Abs(Marker) / Green; if (off <= 1f) { Rope += Mathf.Lerp(_s.best, _s.edge, off); what = Event.Pull; } else { Rope -= _s.miss; what = Event.Slip; } }
            if (Rope <= -_s.far) { Over = true; return Event.Lost; } if (Rope < _s.far) return what; if (Team + 1 >= _s.teams.Length) { Over = Won = true; return Event.Won; } Rests = true; return Event.Beaten;
        }
    }
}
