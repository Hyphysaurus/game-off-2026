#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Finds a place on the garden pond's shore with a straight stretch of open water before it (D-0544). Open: on the pond's
    /// own mesh, and nothing standing or floating there (reeds and lily pads have no colliders, so drawn boxes count).</summary>
    public sealed class PondShore
    {
        public float Level { get; }
        private readonly Vector3[] _edge;
        private readonly Bounds[] _floats;
        private readonly Vector3[] _stops;
        private readonly Dictionary<Vector2Int, bool> _wet = new Dictionary<Vector2Int, bool>();
        private const float Cell = 1.5f;

        public PondShore(MiniGameLanding l)
        {
            Physics.SyncTransforms();
            MeshFilter pond = Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).FirstOrDefault(m => m.name == "Water" && m.transform.parent != null && m.transform.parent.name == "Pond");
            if (pond == null) { l.Fail("no pond"); return; }
            _edge = pond.sharedMesh.vertices.Select(v => pond.transform.TransformPoint(v)).ToArray(); Level = _edge[0].y;
            _floats = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(r => r.name != "Water" && r.transform.root != l.Root && r.bounds.size.x < 20f && r.bounds.size.z < 20f && r.bounds.max.y > Level + 0.1f && r.bounds.min.y < Level + 3f).Select(r => r.bounds).ToArray();
            _stops = GameStops.All().Where(g => g.transform.root != l.Root).Select(g => g.transform.position).ToArray();
        }

        private bool Inside(Vector3 p)
        {
            bool inside = false;
            for (int i = 0, j = _edge.Length - 1; i < _edge.Length; j = i++)
                if (_edge[i].z > p.z != _edge[j].z > p.z && p.x < (_edge[j].x - _edge[i].x) * (p.z - _edge[i].z) / (_edge[j].z - _edge[i].z) + _edge[i].x) inside = !inside;
            return inside;
        }
        private bool Wet(Vector3 p)
        {
            var key = new Vector2Int(Mathf.RoundToInt(p.x / Cell), Mathf.RoundToInt(p.z / Cell)); if (_wet.TryGetValue(key, out bool was)) return was;
            var at = new Vector3(key.x * Cell, Level, key.y * Cell);
            bool wet = Inside(at) && !(Physics.Raycast(at + Vector3.up * 3f, Vector3.down, out RaycastHit bed, 20f, ~0, QueryTriggerInteraction.Ignore) && bed.point.y > Level - 0.5f) && !Physics.CheckSphere(at + Vector3.up * 1.2f, 1f, ~0, QueryTriggerInteraction.Ignore) && !_floats.Any(b => at.x > b.min.x - 0.8f && at.x < b.max.x + 0.8f && at.z > b.min.z - 0.8f && at.z < b.max.z + 0.8f);
            return _wet[key] = wet;
        }

        /// <summary>Nothing solid and no reed between two points.</summary>
        public bool Seen(Vector3 a, Vector3 b)
        {
            if (Physics.CheckSphere(a, 0.8f, ~0, QueryTriggerInteraction.Ignore) || Physics.Linecast(a, b, ~0, QueryTriggerInteraction.Ignore)) return false;
            var ray = new Ray(a, b - a); float far = (b - a).magnitude; return !_floats.Any(f => f.max.y > Level + 1.5f && f.IntersectRay(ray, out float d) && d < far);
        }

        /// <param name="from">Open water from here on, seen from the stand.</param>
        /// <param name="to">And up to here.</param>
        /// <param name="side">So far to both sides.</param>
        /// <param name="apart">Other games' E spots at least so far away.</param>
        /// <param name="near">Of all places that fit, the one nearest to this.</param>
        /// <param name="also">What else must be right there: the stand and the way over the water.</param>
        public bool Find(MiniGameLanding l, float from, float to, float side, float apart, Vector3 near, out Vector3 stand, out Vector3 into, System.Func<Vector3, Vector3, bool> also = null)
        {
            stand = into = Vector3.zero; float best = float.MaxValue; int dry = 0, crowded = 0, shut = 0, open = 0, hidden = 0;
            for (int i = 0; i < _edge.Length; i++)
            {
                Vector3 a = _edge[i], b = _edge[(i + 1) % _edge.Length]; int parts = Mathf.Max(1, Mathf.CeilToInt((b - a).magnitude / 3f));
                for (int k = 0; k < parts; k++)
                {
                    Vector3 p = Vector3.Lerp(a, b, k / (float)parts), n = Vector3.Cross(Vector3.up, (b - a).normalized); if (!Inside(p + n * 2f)) n = -n;
                    for (float back = 2f; back <= from; back += 1f)
                    {
                        Vector3 at = p - n * back; if (Inside(at) || !Physics.Raycast(at + Vector3.up * 40f, Vector3.down, out RaycastHit hit, 60f, ~0, QueryTriggerInteraction.Ignore) || hit.normal.y < 0.9f || hit.point.y < Level + 0.1f || hit.point.y > Level + 5f) { dry++; continue; }
                        at = hit.point; if (_stops.Any(s => new Vector2(s.x - at.x, s.z - at.z).magnitude < apart)) { crowded++; continue; }
                        if (Physics.CheckCapsule(at + Vector3.up * 1.2f, at + Vector3.up * 3f, 0.9f, ~0, QueryTriggerInteraction.Ignore)) { dry++; continue; }
                        for (float turn = -40f; turn <= 40f; turn += 8f)
                        {
                            Vector3 way = Quaternion.Euler(0f, turn, 0f) * n, right = Vector3.Cross(Vector3.up, way); bool good = true;
                            for (float z = from; z <= to && good; z += Cell) for (float x = -side; x <= side && good; x += Mathf.Max(Cell, side / 3f)) good = Wet(at + way * z + right * x);
                            if (!good) { shut++; continue; }
                            if (also != null && !also(at, way)) { hidden++; continue; }
                            open++; float score = new Vector2(at.x - near.x, at.z - near.z).magnitude + Mathf.Abs(turn) * 0.3f; if (score < best) { best = score; stand = at; into = way; }
                        }
                    }
                }
            }
            l.Say($"shore: {open} open, {shut} without open water, {hidden} with something in the view or uneven ground, {crowded} too near another game, {dry} no ground to stand on");
            return best < float.MaxValue;
        }
    }
}
#endif
