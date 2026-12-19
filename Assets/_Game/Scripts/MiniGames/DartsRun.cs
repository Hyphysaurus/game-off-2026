using UnityEngine;

namespace ShiftJam
{
    /// <summary>One game of darts (D-0462), no scene objects. The board's middle is zero, its edge 1.</summary>
    public sealed class DartsRun
    {
        private readonly DartsSettings _s;
        private readonly float _a, _b;
        private float _time, _fly;
        private bool _ready;
        public Vector2 Aim { get; private set; }
        public float Held { get; private set; }
        public int Thrown { get; private set; }
        public int Points { get; private set; }
        /// <summary>Where the dart in the air or the last one lands, and what it is worth.</summary>
        public Vector2 Target { get; private set; }
        public int Worth { get; private set; }
        public bool Flying => _fly > 0f;
        public float Way => _fly <= 0f ? 1f : 1f - _fly / _s.flight;
        public bool Over => Thrown >= _s.darts && !Flying;

        public DartsRun(DartsSettings s, int seed) { _s = s; var dice = new System.Random(seed); _a = (float)dice.NextDouble() * 6.28f; _b = (float)dice.NextDouble() * 6.28f; Aim = new Vector2(-0.45f, 0.4f); }

        private float Sway => Held <= 0f ? _s.loose : Held < _s.shakesAfter ? Mathf.Lerp(_s.loose, _s.steady, Held / _s.steadyAfter) : Mathf.Lerp(_s.steady, _s.loose, (Held - _s.shakesAfter) / 0.8f);
        /// <summary>Where a dart would go now.</summary>
        public Vector2 Hand => Aim + new Vector2(Mathf.Sin(_time * 2.3f + _a) + 0.5f * Mathf.Sin(_time * 4.1f + _b), Mathf.Sin(_time * 2.9f + _b) + 0.5f * Mathf.Sin(_time * 3.7f + _a)) * (Sway * 0.67f);

        public int PointsAt(Vector2 p) { float m = p.magnitude; foreach (DartsSettings.Ring r in _s.rings) if (m <= r.edge) return r.points; return 0; }

        /// <returns>1 a dart was thrown, 2 one has landed, 0 neither.</returns>
        public int Tick(float dt, Vector2 stick, bool hold)
        {
            if (Over) return 0; _time += dt;
            if (Flying) { if ((_fly -= dt) > 0f) return 0; _fly = 0f; Points += Worth; _ready = false; return 2; }
            Aim = Vector2.ClampMagnitude(Aim + Vector2.ClampMagnitude(stick, 1f) * (_s.aimSpeed * (hold ? 0.45f : 1f) * dt), 1.1f);
            if (!hold) { bool let = _ready && Held > 0.05f; _ready = true; if (!let) { Held = 0f; return 0; } Target = Hand; Worth = PointsAt(Target); Thrown++; Held = 0f; _fly = _s.flight; return 1; }
            if (_ready) Held += dt;   // the press that began the game, or one held since the last dart, does not count
            return 0;
        }
    }
}
