#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Where a body gets to on its own feet (D-0561): a flood over the ground from one place at its own size, one step at a time,
    /// up no higher than it jumps and through nothing solid. Says whether a place is within reach of that.</summary>
    internal sealed class YardReach
    {
        private const float Radius = 0.3f, Tall = 1.8f, Jump = 1.9f;
        private readonly Dictionary<Vector2Int, float> _at = new Dictionary<Vector2Int, float>();
        private readonly float _step;
        public int Count => _at.Count;

        public YardReach(Vector3 from, float scale, float step, Rect within, float drop)
        {
            _step = step; float r = Radius * scale, tall = Tall * scale, jump = Jump * scale; int mask = Physics.DefaultRaycastLayers; Physics.SyncTransforms();
            if (!Physics.Raycast(from + Vector3.up * jump, Vector3.down, out RaycastHit first, jump + 40f, mask, QueryTriggerInteraction.Ignore)) return;
            Vector2Int start = Cell(from); _at[start] = first.point.y; var open = new Queue<Vector2Int>(); open.Enqueue(start);
            var ways = new[] { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };
            while (open.Count > 0)
            {
                Vector2Int was = open.Dequeue(); float y = _at[was];
                foreach (Vector2Int way in ways)
                {
                    Vector2Int to = was + way; if (_at.ContainsKey(to)) continue; var p = new Vector3(to.x * step, 0f, to.y * step); if (!within.Contains(new Vector2(p.x, p.z))) continue;
                    if (!Physics.Raycast(new Vector3(p.x, y + jump, p.z), Vector3.down, out RaycastHit hit, jump + drop, mask, QueryTriggerInteraction.Ignore) || hit.normal.y < 0.6f) continue;
                    Vector3 feet = hit.point, low = feet + Vector3.up * (r * 1.15f), high = feet + Vector3.up * (tall - r);
                    if (Physics.CheckCapsule(low, high, r * 0.95f, mask, QueryTriggerInteraction.Ignore)) continue;
                    // over at the higher of the two places: a hop, not a walk through a wall
                    float at = Mathf.Max(y, feet.y) + r * 1.15f; Vector3 a = new Vector3(was.x * step, at, was.y * step), b = a + Vector3.up * (tall - r * 2.15f), go = new Vector3(way.x, 0f, way.y);
                    if (Physics.CapsuleCast(a, b, r * 0.9f, go, step, mask, QueryTriggerInteraction.Ignore)) continue;
                    _at[to] = feet.y; open.Enqueue(to);
                }
            }
        }

        private Vector2Int Cell(Vector3 p) => new Vector2Int(Mathf.RoundToInt(p.x / _step), Mathf.RoundToInt(p.z / _step));

        /// <summary>Did the flood come within <paramref name="reach"/> of a place, and no more than <paramref name="under"/> over or under it?</summary>
        public bool Near(Vector3 p, float reach, float under)
        {
            Vector2Int c = Cell(p); int n = Mathf.CeilToInt(reach / _step);
            for (int x = -n; x <= n; x++) for (int z = -n; z <= n; z++) if (_at.TryGetValue(c + new Vector2Int(x, z), out float y) && Mathf.Abs(y - p.y) <= under && new Vector2((c.x + x) * _step - p.x, (c.y + z) * _step - p.z).magnitude <= reach + _step * 0.5f) return true;
            return false;
        }
    }
}
#endif
