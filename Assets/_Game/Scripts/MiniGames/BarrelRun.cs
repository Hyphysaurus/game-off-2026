using UnityEngine;

namespace ShiftJam
{
    /// <summary>A road with bends up a hill, and barrels that roll down it (D-0539). Places are seen from the middle of the hill's foot;
    /// the road goes left and right along x, one lane further back (z) and higher after each bend.</summary>
    public sealed class BarrelRun
    {
        public enum Event { None, Bend, Hit, Won, Lost }
        public const int Lanes = 5, Most = 14;
        public const float HalfX = 7f, Lane = 2.6f, Rise = 2.6f, Big = 0.5f;
        private readonly BarrelSettings _s;
        private readonly System.Random _dice;
        private static readonly Vector3[] _road = Road();
        private static readonly float[] _far = Far();
        private float _next, _safe;
        /// <summary>How far up the road each barrel is; less than 0: not there.</summary>
        public readonly float[] At = new float[Most];
        /// <summary>The bends passed, in their order.</summary>
        public int Bends { get; private set; }
        public float Seconds { get; private set; }
        public bool Won { get; private set; }
        public bool Over => Won || Seconds <= 0f;
        public static float Length => _far[_far.Length - 1];

        public BarrelRun(BarrelSettings s, int seed) { _s = s; _dice = new System.Random(seed); Seconds = s.seconds; for (int i = 0; i < Most; i++) At[i] = -1f; for (int i = 0; i * 10f < Length - 14f; i++) At[i] = Length - i * 10f - (float)_dice.NextDouble() * 4f; }

        private static float Z(int lane) => (lane - (Lanes - 1) * 0.5f) * Lane;
        /// <summary>The ends of lane after lane, from the foot to the top.</summary>
        private static Vector3[] Road() { var r = new Vector3[Lanes * 2]; for (int i = 0; i < Lanes; i++) { float side = i % 2 == 0 ? -1f : 1f; r[i * 2] = new Vector3(side * HalfX, i * Rise, Z(i)); r[i * 2 + 1] = new Vector3(-side * HalfX, (i + 1) * Rise, Z(i)); } return r; }
        private static float[] Far() { var f = new float[_road.Length]; for (int i = 1; i < f.Length; i++) f[i] = f[i - 1] + (_road[i] - _road[i - 1]).magnitude; return f; }
        public static Vector3 Point(float far) => Point(far, out _);
        public static Vector3 Point(float far, out Vector3 way) { int i = 1; while (i < _far.Length - 1 && far > _far[i]) i++; way = (_road[i] - _road[i - 1]).normalized; return _road[i - 1] + way * (far - _far[i - 1]); }
        /// <summary>The start, then the far end of every lane; the last one is the flag.</summary>
        public static Vector3 Bend(int i) => i == 0 ? _road[0] : _road[i * 2 - 1];
        /// <summary>Where a toy goes back to: the bend, a little to the side the barrels leave free.</summary>
        public Vector3 Back => Bend(Bends) + new Vector3(Mathf.Sign(Bend(Bends).x) * 1.2f, 0.1f, Bends == 0 ? -0.6f : 0f);

        public Event Tick(float dt, Vector3 toy)
        {
            if (Over) return Event.None; if ((Seconds -= dt) <= 0f) return Event.Lost;
            if ((_next -= dt) <= 0f) { _next = Mathf.Lerp(_s.every.x, _s.every.y, (float)_dice.NextDouble()); int free = System.Array.FindIndex(At, a => a < 0f); if (free >= 0) At[free] = Length - 0.5f; } bool hit = false;
            for (int i = 0; i < Most; i++) { if (At[i] < 0f) continue; At[i] -= _s.speed * dt; if (At[i] < 0f) { At[i] = -1f; continue; } Vector3 off = toy - Point(At[i], out Vector3 way); float along = Mathf.Abs(way.x * off.x + way.y * off.y + way.z * off.z), beside = Mathf.Abs(Mathf.Abs(way.x) > 0.5f ? off.z : off.x); hit |= along < Big + 0.2f && beside < (Mathf.Abs(way.x) > 0.5f ? 1.35f : 1f) && off.y < Big * 2f - 0.15f && off.y > -1.6f; }
            _safe -= dt; if (hit && _safe <= 0f) { _safe = _s.safe; return Event.Hit; } Vector3 to = Bend(Bends + 1) - toy; if (Mathf.Abs(to.x) > 1.4f || Mathf.Abs(to.z) > 1.3f || Mathf.Abs(to.y) > 2.2f) return Event.None; Bends++; if (Bends < Lanes) return Event.Bend; Won = true; return Event.Won;
        }
    }
}
