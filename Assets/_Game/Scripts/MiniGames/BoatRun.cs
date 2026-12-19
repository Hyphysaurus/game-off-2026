using UnityEngine;

namespace ShiftJam
{
    /// <summary>A small yacht on the pond: it turns only while it moves and slides a little (D-0525). Places are world x and z.</summary>
    public sealed class BoatRun
    {
        /// <summary>Where the water is open, as rows of 0 and 1 from the near one to the far one; taken from the pond by the lander.</summary>
        [System.Serializable]
        public sealed class Water
        {
            public Vector2 corner; public float step = 4f; public string[] rows = new string[0];
            private float Cell(int x, int y) => y >= 0 && y < rows.Length && x >= 0 && x < rows[y].Length && rows[y][x] == '1' ? 1f : 0f;
            /// <summary>1 on open water, 0 on land, in between at the edge.</summary>
            public float Open(Vector2 p) { float x = (p.x - corner.x) / step, y = (p.y - corner.y) / step; int a = Mathf.FloorToInt(x), b = Mathf.FloorToInt(y); return Mathf.Lerp(Mathf.Lerp(Cell(a, b), Cell(a + 1, b), x - a), Mathf.Lerp(Cell(a, b + 1), Cell(a + 1, b + 1), x - a), y - b); }
            public Vector2 Away(Vector2 p) { float d = step * 0.75f; var g = new Vector2(Open(p + Vector2.right * d) - Open(p - Vector2.right * d), Open(p + Vector2.up * d) - Open(p - Vector2.up * d)); return g.sqrMagnitude < 1e-6f ? Vector2.zero : g.normalized; }
        }

        private readonly BoatSettings _s;
        private readonly Water _water;
        private readonly Vector2[] _gates;
        public Vector2 At { get; private set; }
        public Vector2 Pace { get; private set; }
        /// <summary>Degrees, 0 along +z, to the right positive.</summary>
        public float Heading { get; private set; }
        public float Turning { get; private set; }
        public int Next { get; private set; }
        public float Seconds { get; private set; }
        /// <summary>How hard it ran on land in this step, world units a second.</summary>
        public float Bump { get; private set; }
        public bool Done => Next >= _gates.Length;
        public Vector2 Ahead => new Vector2(Mathf.Sin(Heading * Mathf.Deg2Rad), Mathf.Cos(Heading * Mathf.Deg2Rad));

        public BoatRun(BoatSettings s, Water water, Vector2[] gates, Vector2 at, float heading) { _s = s; _water = water; _gates = gates; At = at; Heading = heading; }

        /// <param name="stick">x steers, y sails and brakes.</param>
        public void Tick(float dt, Vector2 stick)
        {
            Bump = 0f; if (Done) return; Seconds += dt; float along = Vector2.Dot(Pace, Ahead);
            Turning = Mathf.MoveTowards(Turning, stick.x * _s.turn * Mathf.Clamp(along / (_s.speed * 0.4f), -0.5f, 1f), _s.turn * 4f * dt); Heading += Turning * dt;
            Vector2 ahead = Ahead; along = Vector2.Dot(Pace, ahead); Vector2 side = Pace - ahead * along; float want = stick.y >= 0f ? stick.y * _s.speed : stick.y * _s.speed * 0.3f; along = Mathf.MoveTowards(along, want, (stick.y < -0.1f ? 1.6f : stick.y > 0.1f ? 1f : 0.5f) * _s.push * dt); side *= Mathf.Exp(-_s.grip * dt); Pace = ahead * along + side;
            Vector2 to = At + Pace * dt; if (_water.Open(to) < 0.5f) { Vector2 away = _water.Away(to); float into = -Vector2.Dot(Pace, away); if (into > 0f) { Bump = into; Pace += away * (into * 1.35f); Pace *= 0.8f; } to = At + Pace * dt; if (_water.Open(to) < 0.5f) to = At + away * (3f * dt); } At = to;
            if ((At - _gates[Next]).sqrMagnitude <= _s.gate * _s.gate) Next++;
        }
    }
}
