using UnityEngine;

namespace ShiftJam
{
    /// <summary>One run through the gates in their order (D-0474).</summary>
    public sealed class GateRun
    {
        private readonly Vector3[] _gates;
        private readonly float _reach;
        public readonly float Star, Longest;
        public int Next { get; private set; }
        public float Time { get; private set; }
        public bool Done => Next >= _gates.Length;
        public bool Over => Done || Time >= Longest;
        public bool InTime => Done && Time <= Star;

        public GateRun(GateSettings s, Vector3[] gates, float length) { _gates = gates; _reach = s.reach; Star = StarTime(s, length); Longest = Star * s.longest; }
        public static float StarTime(GateSettings s, float length) => Mathf.Ceil(length / s.starSpeed);

        /// <summary>True when a gate was passed.</summary>
        public bool Tick(float dt, Vector3 at)
        {
            if (Over) return false; Time += dt; Vector3 off = _gates[Next] - at; if (Mathf.Abs(off.y) > 4f) return false; off.y = 0f;
            if (off.magnitude > _reach) return false; Next++; return true;
        }
    }
}
