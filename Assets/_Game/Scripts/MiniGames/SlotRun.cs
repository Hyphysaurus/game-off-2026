using UnityEngine;

namespace ShiftJam
{
    /// <summary>One lane of the slot track (D-0468): where it runs, and how fast each part can be taken.</summary>
    public sealed class SlotLane
    {
        private const int Steps = 24;
        private readonly Vector2[] _at; private readonly float[] _from, _limit;
        public float Length { get; }

        /// <summary>The smooth closed line through the points, moved sideways.</summary>
        public static Vector2[] Line(Vector2[] p, float side)
        {
            int n = p.Length; var mid = new Vector2[n * Steps]; var line = new Vector2[mid.Length];
            for (int i = 0; i < n; i++) for (int j = 0; j < Steps; j++)
            {
                Vector2 a = p[(i + n - 1) % n], b = p[i], c = p[(i + 1) % n], d = p[(i + 2) % n]; float t = j / (float)Steps;
                mid[i * Steps + j] = 0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * (t * t) + (3f * b - a - 3f * c + d) * (t * t * t));
            }
            for (int i = 0; i < mid.Length; i++) { Vector2 w = (mid[(i + 1) % mid.Length] - mid[(i + mid.Length - 1) % mid.Length]).normalized; line[i] = mid[i] + new Vector2(-w.y, w.x) * side; }
            return line;
        }

        public SlotLane(SlotSettings s, float side)
        {
            _at = Line(s.points, side); int n = _at.Length; _from = new float[n]; _limit = new float[n]; float sum = 0f;
            for (int i = 0; i < n; i++) { _from[i] = sum; sum += (_at[(i + 1) % n] - _at[i]).magnitude; } Length = sum;
            for (int i = 0; i < n; i++)
            {
                Vector2 a = _at[(i + n - 8) % n], b = _at[i], c = _at[(i + 8) % n]; float bend = 2f * Mathf.Abs((b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x)) / Mathf.Max(0.001f, (b - a).magnitude * (c - b).magnitude * (c - a).magnitude);
                _limit[i] = Mathf.Sqrt(s.grip / Mathf.Max(0.001f, bend));
            }
        }

        private int Index(float way, out float rest)
        {
            way = Mathf.Repeat(way, Length); int low = 0, high = _from.Length - 1; while (low < high) { int m = (low + high + 1) / 2; if (_from[m] <= way) low = m; else high = m - 1; }
            float end = low + 1 < _from.Length ? _from[low + 1] : Length; rest = Mathf.Clamp01((way - _from[low]) / Mathf.Max(0.0001f, end - _from[low])); return low;
        }
        public float Limit(float way) => _limit[Index(way, out _)];
        public Vector2 At(float way, out Vector2 ahead) { int i = Index(way, out float t); Vector2 a = _at[i], b = _at[(i + 1) % _at.Length]; ahead = (b - a).normalized; return Vector2.Lerp(a, b, t); }
    }

    /// <summary>A race of two slot cars (D-0468), no scene objects. Car 0 is the player's.</summary>
    public sealed class SlotRun
    {
        public struct Car { public float Way, Speed, Slip, Off; public int Falls; }
        private readonly SlotSettings _s;
        private readonly SlotLane[] _lanes;
        public readonly Car[] Cars = new Car[2];
        public float Time { get; private set; }
        /// <summary>-1 while they race, then the car that came in first.</summary>
        public int First { get; private set; } = -1;
        /// <summary>The car that flew off in the last step, or -1.</summary>
        public int Fell { get; private set; } = -1;
        public float Laps(int car) => Cars[car].Way / _lanes[car].Length;

        public SlotRun(SlotSettings s, SlotLane mine, SlotLane theirs) { _s = s; _lanes = new[] { mine, theirs }; }

        /// <summary>Would a driver who keeps under this share of the limit press now? He looks as far ahead as he needs to slow down.</summary>
        public static bool Presses(SlotSettings s, SlotLane lane, Car c, float nerve)
        {
            float v = c.Speed + 0.3f; for (float d = 0f; d <= v * v / (2f * s.slows) + 1f; d += 0.4f) { float top = lane.Limit(c.Way + d) * nerve; if (v * v > top * top + 2f * s.slows * d) return false; } return true;
        }

        public void Tick(float dt, bool press)
        {
            Fell = -1; if (First >= 0) return; Time += dt;
            Move(0, dt, press); Move(1, dt, Presses(_s, _lanes[1], Cars[1], _s.rival));
            float a = Laps(0), b = Laps(1); if (a >= _s.laps || b >= _s.laps) First = a >= b ? 0 : 1;
        }

        private void Move(int i, float dt, bool press)
        {
            Car c = Cars[i];
            if (c.Off > 0f) { c.Off = Mathf.Max(0f, c.Off - dt); Cars[i] = c; return; }
            c.Speed = Mathf.Clamp(c.Speed + (press ? _s.speedsUp : -_s.slows) * dt, 0f, _s.fastest); c.Way += c.Speed * dt;
            float over = c.Speed / _lanes[i].Limit(c.Way) - 1f; c.Slip = over > 0f ? c.Slip + over * _s.slides * dt : Mathf.Max(0f, c.Slip - 1.8f * dt);
            if (c.Slip >= 1f) { c.Slip = 0f; c.Speed = 0f; c.Off = _s.offFor; c.Falls++; Fell = i; }
            Cars[i] = c;
        }
    }
}
