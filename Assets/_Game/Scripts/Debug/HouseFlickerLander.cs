#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ShiftJam
{
    /// <summary>D-0567 (his "suspecting some z fighting here"): two drawn faces that look the same way and lie in one plane flicker against each other.
    /// This finds them in and round the house, triangle by triangle, and draws one of the two back (or out) by a hair: a plain box gets that side moved, a thin
    /// piece (a poster, a painted ring) is laid on top. Every house builder runs it over its own pieces when it lands; this lander runs it over all of them. Re-run safe.</summary>
    public static class HouseFlickerLander
    {
        private const float Same = 0.012f, Hair = 0.05f, Least = 2f, Cell = 24f;
        private struct Face { public Vector3 a, b, c, n, lo, hi; public float d; public int part; }
        private struct Pair { public float area, best; public Vector3 at, n; }

        [MenuItem("Shift Jam/House/No Two Faces in One Plane (D-0567)")]
        public static void Land()
        {
            var l = new MiniGameLanding("HouseFlicker"); if (!l.Open("House Flicker (made and gone)")) return;
            float left = Apart(l, null); l.Check(left < 40f, $"nothing flickers any more in the open ({left:F0} square units left, all in the list)");
            Object.DestroyImmediate(l.Root.gameObject); l.Finish();
        }

        /// <summary>Moves one of every two faces that lie in one plane. Only pieces under <paramref name="only"/> are touched, if it is given. Returns the square units it could not settle.</summary>
        internal static float Apart(MiniGameLanding l, Transform only)
        {
            int moved = 0; float left = 0f; var said = new List<string>();
            for (int round = 0; round < 5; round++)
            {
                Physics.SyncTransforms(); var parts = new List<(Renderer r, Material m)>(); List<(int a, int b, Pair p)> pairs = Pairs(parts, only); var done = new HashSet<(Transform, int)>(); int now = 0; left = 0f; said.Clear();
                foreach (var (a, b, p) in pairs)
                {
                    if (Settle(parts[a], parts[b], p, only, done)) { now++; continue; }
                    left += p.area; said.Add($"{p.area:F0} at {p.at:F1}: {Name(parts[a].r)} [{parts[a].m.name}] and {Name(parts[b].r)} [{parts[b].m.name}]");
                }
                moved += now; if (now == 0) break;
            }
            l.Say($"faces in one plane: {moved} drawn apart, {said.Count} left ({left:F0} square units){(said.Count > 0 ? ": " + string.Join("; ", said.Take(12)) : "")}");
            Physics.SyncTransforms(); return left;
        }

        private static string Name(Renderer r) => (r.transform.parent != null ? r.transform.parent.name + "/" : "") + r.name;

        // paint that is meant to be seen over the rest, and the outside's brick and slate, which are not meant to be seen where something else is
        private static int Rank(Material m) => m.name.Contains("Trim") || m.name.Contains("Fascia") ? 2 : m.name.StartsWith("Wall_Side_1") || m.name.StartsWith("House_Roof") || m.name.StartsWith("Porch_Deck") ? 0 : 1;
        private static bool Still(Renderer r, Transform only) => (only == null || r.transform.IsChildOf(only)) && r.GetComponentInParent<Rigidbody>() == null && r.GetComponentInParent<CharacterController>() == null && r.GetComponentInParent<HouseDoor>() == null;
        private static bool Plain(Renderer r, Transform only) => Still(r, only) && !MiniGameLanding.IsGame(r.transform.root.name) && r.TryGetComponent(out MeshFilter f) && f.sharedMesh != null && f.sharedMesh.name == "Cube" && f.sharedMesh.vertexCount == 24;
        private static float Along(Renderer r, Vector3 n) { Vector3 s = r.bounds.size; return Mathf.Abs(n.x) * s.x + Mathf.Abs(n.y) * s.y + Mathf.Abs(n.z) * s.z; }
        private static float Side(Renderer r, Vector3 n) { Vector3 s = r.bounds.size; return s.x * s.y * Mathf.Abs(n.z) + s.y * s.z * Mathf.Abs(n.x) + s.x * s.z * Mathf.Abs(n.y); }

        private static bool Settle((Renderer r, Material m) a, (Renderer r, Material m) b, Pair p, Transform only, HashSet<(Transform, int)> done)
        {
            int ra = Rank(a.m), rb = Rank(b.m); bool ca = Plain(a.r, only), cb = Plain(b.r, only);
            if (ra != rb)
            {
                (Renderer front, Renderer back, bool cf, bool ck) = ra > rb ? (a.r, b.r, ca, cb) : (b.r, a.r, cb, ca);
                if (cf) return Push(front.transform, p.n, Hair, done); if (ck) return Push(back.transform, p.n, -Hair, done);
            }
            else if (ca || cb) return Push((ca && cb ? Side(a.r, p.n) <= Side(b.r, p.n) ? a.r : b.r : ca ? a.r : b.r).transform, p.n, -Hair, done);
            Renderer thin = Side(a.r, p.n) <= Side(b.r, p.n) ? a.r : b.r; for (int i = 0; i < 2; i++, thin = thin == a.r ? b.r : a.r)
            {
                if (!Still(thin, only) || Along(thin, p.n) > 1.4f || thin.bounds.size.magnitude > 160f || Along(thin, p.n) > 0.5f && thin.TryGetComponent(out Collider solid) && !solid.isTrigger && Mathf.Abs(p.n.y) < 0.5f) continue;
                if (!done.Add((thin.transform, 9))) return true; Record(thin.transform); thin.transform.position += p.n * 0.04f; return true;
            }
            return false;
        }

        private static void Record(Transform t) { Undo.RecordObject(t, "Faces apart"); EditorUtility.SetDirty(t); }

        // a box's side moved along the way it looks: out (more than 0) or back
        private static bool Push(Transform t, Vector3 n, float by, HashSet<(Transform, int)> done)
        {
            Vector3 local = Quaternion.Inverse(t.rotation) * n; int axis = Mathf.Abs(local.x) > 0.99f ? 0 : Mathf.Abs(local.y) > 0.99f ? 1 : Mathf.Abs(local.z) > 0.99f ? 2 : -1; if (axis < 0) return false;
            if (!done.Add((t, axis * 2 + (local[axis] > 0f ? 1 : 0)))) return true; float was = Mathf.Abs(t.lossyScale[axis]), now = was + by; if (now < 0.02f) return false;
            Record(t); Vector3 s = t.localScale; s[axis] *= now / was; t.localScale = s; t.position += n * (by * 0.5f); return true;
        }

        private static List<(int, int, Pair)> Pairs(List<(Renderer r, Material m)> parts, Transform only)
        {
            var house = new Bounds(); house.SetMinMax(new Vector3(-160f, -285f, -345f), new Vector3(700f, 260f, 170f)); var faces = new List<Face>();
            foreach (MeshRenderer r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (!r.enabled || r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly || !r.bounds.Intersects(house) || r.bounds.size.magnitude < 2f || !r.TryGetComponent(out MeshFilter f) || f.sharedMesh == null) continue;
                Material[] paint = r.sharedMaterials; Matrix4x4 world = r.transform.localToWorldMatrix; bool mirrored = world.determinant < 0f; Vector3[] v = f.sharedMesh.vertices; if (v.Length == 0) continue; for (int i = 0; i < v.Length; i++) v[i] = world.MultiplyPoint3x4(v[i]);
                for (int s = 0; s < f.sharedMesh.subMeshCount && s < paint.Length; s++)
                {
                    Material m = paint[s]; if (m == null || m.renderQueue >= 2900 || f.sharedMesh.GetTopology(s) != MeshTopology.Triangles) continue; int part = parts.Count; parts.Add((r, m)); bool both = m.HasProperty("_Cull") && m.GetFloat("_Cull") < 0.5f; int[] ix = f.sharedMesh.GetTriangles(s);
                    for (int i = 0; i + 2 < ix.Length; i += 3)
                    {
                        Vector3 a = v[ix[i]], b = v[ix[i + 1]], c = v[ix[i + 2]]; if (mirrored) (b, c) = (c, b); Vector3 x = Vector3.Cross(b - a, c - a); if (x.magnitude < 1.2f) continue;
                        var t = new Face { a = a, b = b, c = c, n = x.normalized, part = part, lo = Vector3.Min(a, Vector3.Min(b, c)), hi = Vector3.Max(a, Vector3.Max(b, c)) }; if (!house.Contains((t.lo + t.hi) * 0.5f)) continue; t.d = Vector3.Dot(t.n, a); faces.Add(t);
                        if (both) { (t.b, t.c) = (t.c, t.b); t.n = -t.n; t.d = -t.d; faces.Add(t); }
                    }
                }
            }
            var grid = new Dictionary<Vector3Int, List<int>>(); for (int i = 0; i < faces.Count; i++)
            {
                Vector3Int lo = Vector3Int.FloorToInt((faces[i].lo - Vector3.one * 0.02f) / Cell), hi = Vector3Int.FloorToInt((faces[i].hi + Vector3.one * 0.02f) / Cell);
                for (int x = lo.x; x <= hi.x; x++) for (int y = lo.y; y <= hi.y; y++) for (int z = lo.z; z <= hi.z; z++)
                {
                    if (Mathf.Abs(Vector3.Dot(faces[i].n, (new Vector3(x, y, z) + Vector3.one * 0.5f) * Cell) - faces[i].d) > Cell * 0.88f) continue;
                    var k = new Vector3Int(x, y, z); if (!grid.TryGetValue(k, out List<int> g)) grid[k] = g = new List<int>(); g.Add(i);
                }
            }
            var sums = new Dictionary<(int, int), Pair>(); var seen = new HashSet<long>(); const float Slack = 0.02f;
            foreach (List<int> g in grid.Values) for (int i = 0; i < g.Count; i++)
            {
                Face p = faces[g[i]]; for (int j = i + 1; j < g.Count; j++)
                {
                    Face q = faces[g[j]]; if (p.part == q.part || Mathf.Abs(p.d - q.d) > 0.03f || Vector3.Dot(p.n, q.n) < 0.9999f || p.lo.x > q.hi.x + Slack || q.lo.x > p.hi.x + Slack || p.lo.y > q.hi.y + Slack || q.lo.y > p.hi.y + Slack || p.lo.z > q.hi.z + Slack || q.lo.z > p.hi.z + Slack) continue;
                    var (one, m1) = parts[p.part]; var (two, m2) = parts[q.part]; if (one == two || m1 == m2 && m1.mainTexture == null || Mathf.Abs(Vector3.Dot(p.n, q.a) - p.d) > Same || only != null && !one.transform.IsChildOf(only) && !two.transform.IsChildOf(only)) continue;
                    if (!seen.Add((long)Math.Min(g[i], g[j]) * faces.Count + Math.Max(g[i], g[j]))) continue; float area = Common(p, q, out Vector3 at); if (area < 0.5f) continue;
                    var k = p.part < q.part ? (p.part, q.part) : (q.part, p.part); sums.TryGetValue(k, out Pair o); o.area += area; if (area > o.best) { o.best = area; o.at = at; o.n = p.n; } sums[k] = o;
                }
            }
            return sums.Where(s => s.Value.area > Least && Seen(s.Value) && !OneOfAFew(parts[s.Key.Item1].r, parts[s.Key.Item2].r)).OrderByDescending(s => s.Value.area).Select(s => (s.Key.Item1, s.Key.Item2, s.Value)).ToList();
        }

        private static bool OneOfAFew(Renderer a, Renderer b) { LODGroup g = a.GetComponentInParent<LODGroup>(); return g != null && g == b.GetComponentInParent<LODGroup>(); }   // only one of them is drawn at a time
        private static bool Seen(Pair p) => !Physics.CheckSphere(p.at + p.n * 0.5f, 0.2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && !(p.n.y < -0.9f && Physics.Raycast(p.at + p.n * 0.02f, Vector3.down, 4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore));

        // the part two triangles of one plane have in common
        private static float Common(Face p, Face q, out Vector3 middle)
        {
            var shape = new List<Vector3> { p.a, p.b, p.c }; Vector3[] v = { q.a, q.b, q.c }; middle = default;
            for (int e = 0; e < 3 && shape.Count > 2; e++)
            {
                Vector3 from = v[e], inside = Vector3.Cross(q.n, v[(e + 1) % 3] - from).normalized; var next = new List<Vector3>();
                for (int i = 0; i < shape.Count; i++) { Vector3 x = shape[i], y = shape[(i + 1) % shape.Count]; float dx = Vector3.Dot(x - from, inside), dy = Vector3.Dot(y - from, inside); if (dx >= 0f) next.Add(x); if (dx >= 0f != dy >= 0f) next.Add(Vector3.Lerp(x, y, dx / (dx - dy))); }
                shape = next;
            }
            if (shape.Count < 3) return 0f; Vector3 sum = default; for (int i = 1; i + 1 < shape.Count; i++) sum += Vector3.Cross(shape[i] - shape[0], shape[i + 1] - shape[0]); foreach (Vector3 x in shape) middle += x / shape.Count; return sum.magnitude * 0.5f;
        }
    }
}
#endif
