#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace ShiftJam
{
    /// <summary>D-0567: what the new rooms are made of. Many small boards (a railing's balusters, skirting, beams, the slopes of an attic)
    /// go into one mesh per material and part of the house, so a room full of them is a handful of pieces to draw, each small enough to be lit by the
    /// lamps near it (the web's renderer gives one piece four lamps). And the open railing: a body cannot pass it, the camera looks through it.</summary>
    public static partial class CourseBuilder
    {
        internal sealed class Carpentry
        {
            private sealed class Sheet { public readonly List<Vector3> V = new List<Vector3>(); public readonly List<Vector2> Uv = new List<Vector2>(); public readonly List<int> T = new List<int>(); }
            private readonly Dictionary<(Material, Vector3Int), Sheet> _sheets = new Dictionary<(Material, Vector3Int), Sheet>(); private readonly Transform _on; private readonly string _asset;
            private readonly Sheet _solid = new Sheet();   // the railings' own shape for whoever walks into them
            private const float PerTexture = 65f, Longest = 75f, Cell = 140f, Layer = 56f;   // as the floor's tiles: one texture to 65 units; a layer is low, so what lies on a floor and what hangs under its ceiling are two meshes (the map leaves the second off)

            /// <summary>Boards under <paramref name="on"/>; their meshes are kept as Data/House/(asset)_(material).</summary>
            internal Carpentry(Transform on, string asset) { _on = on; _asset = asset; }

            /// <summary>A flat piece with its front to <paramref name="way"/>.</summary>
            internal void Face(Material m, Vector3 way, params Vector3[] p)
            {
                Vector3 middle = Vector3.zero; foreach (Vector3 q in p) middle += q / p.Length; var key = (m, new Vector3Int(Mathf.FloorToInt(middle.x / Cell), Mathf.FloorToInt((middle.y + 25f) / Layer), Mathf.FloorToInt(middle.z / Cell))); if (!_sheets.TryGetValue(key, out Sheet s)) _sheets[key] = s = new Sheet();
                Vector3 n = Vector3.zero; for (int i = 1; i + 1 < p.Length; i++) n += Vector3.Cross(p[i] - p[0], p[i + 1] - p[0]); if (n.sqrMagnitude < 1e-6f) return; if (Vector3.Dot(n, way) < 0f) { System.Array.Reverse(p); n = -n; } n.Normalize();
                int at = s.V.Count; bool flat = Mathf.Abs(n.y) > 0.9f, alongX = Mathf.Abs(n.z) >= Mathf.Abs(n.x);
                foreach (Vector3 q in p) { s.V.Add(q); s.Uv.Add((flat ? new Vector2(q.x, q.z) : new Vector2(alongX ? q.x : q.z, q.y)) / PerTexture); }
                for (int i = 1; i + 1 < p.Length; i++) s.T.AddRange(new[] { at, at + i, at + i + 1 });
            }

            internal void Box(Material m, Vector3 one, Vector3 other)
            {
                Vector3 a = Vector3.Min(one, other), b = Vector3.Max(one, other); Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
                for (int k = 0; k < 3; k += 2) if (b[k] - a[k] > Longest) { Vector3 to = b, from = a; to[k] = from[k] = (a[k] + b[k]) * 0.5f; Box(m, a, to); Box(m, from, b); return; }
                Face(m, Vector3.right, V(b.x, a.y, a.z), V(b.x, b.y, a.z), V(b.x, b.y, b.z), V(b.x, a.y, b.z)); Face(m, Vector3.left, V(a.x, a.y, a.z), V(a.x, b.y, a.z), V(a.x, b.y, b.z), V(a.x, a.y, b.z));
                Face(m, Vector3.up, V(a.x, b.y, a.z), V(b.x, b.y, a.z), V(b.x, b.y, b.z), V(a.x, b.y, b.z)); Face(m, Vector3.down, V(a.x, a.y, a.z), V(b.x, a.y, a.z), V(b.x, a.y, b.z), V(a.x, a.y, b.z));
                Face(m, Vector3.forward, V(a.x, a.y, b.z), V(b.x, a.y, b.z), V(b.x, b.y, b.z), V(a.x, b.y, b.z)); Face(m, Vector3.back, V(a.x, a.y, a.z), V(b.x, a.y, a.z), V(b.x, b.y, a.z), V(a.x, b.y, a.z));
            }

            /// <summary>A board from one point to another: its middle on the line, <paramref name="wide"/> sideways.</summary>
            internal void Beam(Material m, Vector3 from, Vector3 to, float wide, float tall)
            {
                if ((to - from).magnitude > Longest) { Vector3 half = (from + to) * 0.5f; Beam(m, from, half, wide, tall); Beam(m, half, to, wide, tall); return; }
                Vector3 way = (to - from).normalized, side = Vector3.Cross(Vector3.up, way); side = (side.sqrMagnitude < 1e-4f ? Vector3.right : side.normalized) * (wide * 0.5f); Vector3 up = Vector3.Cross(way, side).normalized * (tall * 0.5f); if (up.y < 0f) up = -up;
                Vector3 P(Vector3 end, int x, int y) => end + side * x + up * y;
                Face(m, side, P(from, 1, -1), P(to, 1, -1), P(to, 1, 1), P(from, 1, 1)); Face(m, -side, P(from, -1, -1), P(to, -1, -1), P(to, -1, 1), P(from, -1, 1)); Face(m, up, P(from, -1, 1), P(to, -1, 1), P(to, 1, 1), P(from, 1, 1)); Face(m, -up, P(from, -1, -1), P(to, -1, -1), P(to, 1, -1), P(from, 1, -1));
                Face(m, -way, P(from, -1, -1), P(from, 1, -1), P(from, 1, 1), P(from, -1, 1)); Face(m, way, P(to, -1, -1), P(to, 1, -1), P(to, 1, 1), P(to, -1, 1));
            }

            internal const float RailHigh = 30f;

            /// <summary>An open railing from floor to floor point (its middle line; the two may differ in height, beside a flight of steps):
            /// a low board a toy cannot walk under, balusters, a wooden handrail, a post at either end.</summary>
            internal void Rail(Vector3 a, Vector3 b, bool postA = true, bool postB = true, float high = RailHigh)
            {
                Material white = DownMats.Trim, wood = DownMats.Stair; Vector3 flat = b - a; flat.y = 0f; float length = flat.magnitude; if (length < 1f) return; Vector3 way = flat / length; bool level = Mathf.Abs(a.y - b.y) < 0.01f;
                Beam(wood, a + Vector3.up * (high - 1f), b + Vector3.up * (high - 1f), 2.6f, 2f); if (level) Beam(white, a + Vector3.up * 1.7f, b + Vector3.up * 1.7f, 1.2f, 3.4f); else Beam(white, a + Vector3.down * 3.4f, b + Vector3.down * 3.4f - way * 3f, 1.2f, 10f);   // a closed string: over the inner corner of every step a toy walked out under the board (D-0568)
                int n = Mathf.Max(2, Mathf.RoundToInt(length / 6f)); for (int i = 1; i < n; i++) { Vector3 p = Vector3.Lerp(a, b, i / (float)n); Box(white, p + new Vector3(-0.45f, level ? 3f : 0f, -0.45f), p + new Vector3(0.45f, high - 1.6f, 0.45f)); }
                foreach (var (at, on) in new[] { (a, postA), (b, postB) }) if (on) { Box(white, at + new Vector3(-1.4f, 0f, -1.4f), at + new Vector3(1.4f, high + 2.4f, 1.4f)); Box(wood, at + new Vector3(-2f, high + 2.4f, -2f), at + new Vector3(2f, high + 3.8f, 2f)); }
                // (as wide as the edge it stands on: a toy walked along the 0.6 left outside it, and fell)
                // solid as a slab with upright ends (a box laid along a flight's rail stood out past the first step), on the layer the camera's rays pass
                Vector3 side = Vector3.Cross(Vector3.up, way) * 1.1f, up = Vector3.up * high; Vector3 low = level ? Vector3.zero : Vector3.down * 10.5f; Vector3[] v = { a - side + low, a + side + low, b + side + low, b - side + low, a - side + up, a + side + up, b + side + up, b - side + up }; int at0 = _solid.V.Count; _solid.V.AddRange(v);
                foreach (int i in new[] { 0, 1, 2, 0, 2, 3, 4, 6, 5, 4, 7, 6, 0, 4, 5, 0, 5, 1, 1, 5, 6, 1, 6, 2, 2, 6, 7, 2, 7, 3, 3, 7, 4, 3, 4, 0 }) _solid.T.Add(at0 + i);
            }

            /// <summary>A wall, a ceiling or another plain slab with its box, in pieces no longer than a floor tile or so.</summary>
            internal static void Slab(Transform on, string name, Vector3 one, Vector3 other, Material m)
            {
                Vector3 a = Vector3.Min(one, other), b = Vector3.Max(one, other); if (b.x - a.x < 0.05f || b.y - a.y < 0.05f || b.z - a.z < 0.05f) return;
                int nx = Mathf.Max(1, Mathf.CeilToInt((b.x - a.x) / Longest)), nz = Mathf.Max(1, Mathf.CeilToInt((b.z - a.z) / Longest)); var size = new Vector3((b.x - a.x) / nx, b.y - a.y, (b.z - a.z) / nz);
                for (int i = 0; i < nx; i++) for (int k = 0; k < nz; k++) Cube(name, on, a + Vector3.Scale(size, new Vector3(i + 0.5f, 0.5f, k + 0.5f)), size, m);
            }

            /// <summary>The meshes made and hung up. Call it once, last.</summary>
            internal void Lay(bool castShadows = true)
            {
                if (_solid.V.Count > 0)
                {
                    string path = $"Assets/_Game/Data/House/{_asset}_RailingsSolid.asset"; var solid = AssetDatabase.LoadAssetAtPath<UnityEngine.Mesh>(path); bool fresh = solid == null; if (fresh) solid = new UnityEngine.Mesh { name = _asset + "_RailingsSolid" }; else solid.Clear();
                    solid.SetVertices(_solid.V); solid.SetTriangles(_solid.T, 0); solid.RecalculateNormals(); solid.RecalculateBounds(); if (fresh) AssetDatabase.CreateAsset(solid, path); else EditorUtility.SetDirty(solid); var g = new GameObject("Railings solid") { layer = 2 }; g.transform.SetParent(_on, false); g.AddComponent<MeshCollider>().sharedMesh = solid;
                }
                if (!AssetDatabase.IsValidFolder("Assets/_Game/Data/House/Boards")) AssetDatabase.CreateFolder("Assets/_Game/Data/House", "Boards");
                AssetDatabase.StartAssetEditing(); try { foreach (var pair in _sheets)
                {
                    (Material m, Vector3Int at) = pair.Key; string name = $"{_asset}_{m.name}_{at.x}_{at.y}_{at.z}", path = $"Assets/_Game/Data/House/Boards/{name}.asset"; var mesh = AssetDatabase.LoadAssetAtPath<UnityEngine.Mesh>(path); bool made = mesh == null; if (made) mesh = new UnityEngine.Mesh { name = name }; else mesh.Clear();
                    mesh.indexFormat = IndexFormat.UInt32; mesh.SetVertices(pair.Value.V); mesh.SetUVs(0, pair.Value.Uv); mesh.SetTriangles(pair.Value.T, 0); mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds(); if (made) AssetDatabase.CreateAsset(mesh, path); else EditorUtility.SetDirty(mesh);
                    var g = new GameObject("Boards " + m.name); g.transform.SetParent(_on, false); g.AddComponent<MeshFilter>().sharedMesh = mesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
                } } finally { AssetDatabase.StopAssetEditing(); }
            }
        }
    }
}
#endif
