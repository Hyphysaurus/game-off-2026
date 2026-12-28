#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace ShiftJam
{
    /// <summary>
    /// Many pieces of the packs put together as one thing that is drawn at once (D-0581): the boards of the treehouse, a neighbour's house made
    /// of a hundred parts. One mesh with a part for each material. The meshes are cut out of licensed models, so they are saved under
    /// Assets/_Imports/Generated, which stays out of the public repo.
    /// </summary>
    internal sealed class MeshPile
    {
        public const string Folder = "Assets/_Imports/Generated/";
        private readonly Dictionary<Material, List<CombineInstance>> _by = new Dictionary<Material, List<CombineInstance>>();
        private readonly Func<Material, Material> _wear;
        private static readonly Dictionary<string, (Mesh mesh, Matrix4x4 at, Material[] wears)[]> _known = new Dictionary<string, (Mesh, Matrix4x4, Material[])[]>();

        public MeshPile(Func<Material, Material> wear) { _wear = wear; }
        public int Pieces { get; private set; }

        public void Add(Mesh mesh, Matrix4x4 at, params Material[] wears)
        {
            for (int s = 0; s < mesh.subMeshCount; s++)
            {
                Material m = wears[Mathf.Min(s, wears.Length - 1)]; if (_wear != null) m = _wear(m); if (m == null) continue;
                if (!_by.TryGetValue(m, out List<CombineInstance> list)) _by[m] = list = new List<CombineInstance>();
                list.Add(new CombineInstance { mesh = mesh, subMeshIndex = s, transform = at });
            }
            Pieces++;
        }

        /// <summary>What a prefab draws from near (its LOD 0 and whatever has no LODs), in the prefab's own space.</summary>
        internal static (Mesh mesh, Matrix4x4 at, Material[] wears)[] Of(GameObject prefab)
        {
            string path = AssetDatabase.GetAssetPath(prefab); if (_known.TryGetValue(path, out var have) && have.All(h => h.mesh != null)) return have;
            var far = new HashSet<Renderer>();
            foreach (LODGroup g in prefab.GetComponentsInChildren<LODGroup>(true)) { LOD[] all = g.GetLODs(); for (int i = 1; i < all.Length; i++) foreach (Renderer r in all[i].renderers) if (r != null && !all[0].renderers.Contains(r)) far.Add(r); }
            Matrix4x4 back = prefab.transform.worldToLocalMatrix;
            return _known[path] = prefab.GetComponentsInChildren<MeshRenderer>(false).Where(r => r.enabled && !far.Contains(r) && r.TryGetComponent(out MeshFilter f) && f.sharedMesh != null)
                .Select(r => (r.GetComponent<MeshFilter>().sharedMesh, back * r.transform.localToWorldMatrix, r.sharedMaterials)).ToArray();
        }

        public void Add(GameObject prefab, Matrix4x4 at, Func<string, bool> skip = null) { foreach (var (mesh, own, wears) in Of(prefab)) if (skip == null || !skip(mesh.name)) Add(mesh, at * own, wears); }

        /// <summary>A model stretched so that its box lies exactly there: middle, turn, size along its own x, y, z.</summary>
        public void Fit(GameObject prefab, Vector3 middle, Quaternion turn, Vector3 size)
        {
            Bounds b = BoxOf(prefab); var s = new Vector3(size.x / b.size.x, size.y / b.size.y, size.z / b.size.z);
            Add(prefab, Matrix4x4.TRS(middle, turn, s) * Matrix4x4.Translate(-b.center));
        }

        internal static Bounds BoxOf(GameObject prefab)
        {
            bool any = false; var b = new Bounds();
            foreach (var (mesh, at, _) in Of(prefab)) foreach (Vector3 v in new[] { mesh.bounds.min, mesh.bounds.max }.SelectMany(p => new[] { p }).Concat(Corners(mesh.bounds))) { Vector3 p = at.MultiplyPoint3x4(v); if (any) b.Encapsulate(p); else { b = new Bounds(p, Vector3.zero); any = true; } }
            return b;
        }

        private static IEnumerable<Vector3> Corners(Bounds b) { for (int i = 0; i < 8; i++) yield return b.center + Vector3.Scale(b.extents, new Vector3((i & 1) * 2 - 1, (i >> 1 & 1) * 2 - 1, (i >> 2 & 1) * 2 - 1)); }

        /// <summary>One object that draws it all; what was added in world space, its pivot at <paramref name="pivot"/>.</summary>
        public GameObject Make(Transform on, string name, string file, Vector3 pivot, bool solid = false)
        {
            Matrix4x4 back = Matrix4x4.Translate(-pivot); var parts = new List<Mesh>(); var wears = new List<Material>();
            foreach (KeyValuePair<Material, List<CombineInstance>> k in _by.OrderBy(k => k.Key.name))
            {
                var part = new Mesh { indexFormat = IndexFormat.UInt32 }; part.CombineMeshes(k.Value.Select(c => { c.transform = back * c.transform; return c; }).ToArray(), true, true); parts.Add(part); wears.Add(k.Key);
            }
            var whole = new Mesh { name = file, indexFormat = parts.Sum(p => p.vertexCount) > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            whole.CombineMeshes(parts.Select(p => new CombineInstance { mesh = p, transform = Matrix4x4.identity }).ToArray(), false, false); whole.RecalculateBounds();
            foreach (Mesh p in parts) Object.DestroyImmediate(p);
            Mesh saved = Save(whole, file);
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer)); go.transform.SetParent(on, true); go.transform.SetPositionAndRotation(pivot, Quaternion.identity); HookPlacesLander.Unscale(go.transform);
            go.GetComponent<MeshFilter>().sharedMesh = saved; go.GetComponent<MeshRenderer>().sharedMaterials = wears.ToArray(); if (solid) { Physics.BakeMesh(saved.GetInstanceID(), false); go.AddComponent<MeshCollider>().sharedMesh = saved; }   // baked at once: what the landers put on top of it looks for it by a ray
            return go;
        }

        /// <summary>Kept in the same asset when it is made again, so whatever points at it goes on doing so.</summary>
        internal static Mesh Save(Mesh made, string file)
        {
            string path = Folder + file + ".asset"; Directory.CreateDirectory(Path.GetDirectoryName(path)); var have = AssetDatabase.LoadAssetAtPath<Mesh>(path); made.name = Path.GetFileName(file);
            if (have == null) { AssetDatabase.CreateAsset(made, path); made.UploadMeshData(false); return made; }
            have.Clear(); have.indexFormat = made.indexFormat; have.vertices = made.vertices; have.normals = made.normals; have.tangents = made.tangents; have.colors32 = made.colors32; have.uv = made.uv; have.uv2 = made.uv2;
            have.subMeshCount = made.subMeshCount; for (int i = 0; i < made.subMeshCount; i++) have.SetIndices(made.GetIndices(i), made.GetTopology(i), i, false);
            have.RecalculateBounds(); have.UploadMeshData(false); EditorUtility.SetDirty(have); Object.DestroyImmediate(made); return have;
        }

        /// <summary>What stands still under here and has nothing of its own to do (boards, rods, nails, boxes) becomes one drawn thing; what was solid
        /// stays solid. Not what a script of its own or above it may move, nor what is seen through, nor whatever stands under something to keep.</summary>
        internal static int Merge(Transform on, string file, Func<Transform, bool> keep = null)
        {
            bool Kept(Transform t) { if (keep != null) for (; t != null && t != on; t = t.parent) if (keep(t)) return true; return false; }
            bool Moves(Transform t) { for (; t != null && t != on.parent; t = t.parent) if (t.GetComponent<MonoBehaviour>() != null) return true; return false; }   // not what stands over it: the place's own MiniGameFar is there when one part is built again (D-0633)
            var pile = new MeshPile(null); var done = new List<MeshRenderer>();
            foreach (MeshRenderer r in on.GetComponentsInChildren<MeshRenderer>(false))
            {
                if (!r.enabled || PrefabUtility.IsPartOfPrefabInstance(r) || !r.TryGetComponent(out MeshFilter f) || f.sharedMesh == null || AssetDatabase.GetAssetPath(f.sharedMesh).StartsWith(Folder) || r.sharedMaterials.Any(m => m == null || m.renderQueue >= 2900)) continue;
                if (Moves(r.transform) || r.GetComponentInParent<Rigidbody>() != null || r.GetComponentInParent<LODGroup>() != null || Kept(r.transform)) continue;
                pile.Add(f.sharedMesh.name == "Sphere" ? LowBall() : f.sharedMesh, r.transform.localToWorldMatrix, r.sharedMaterials); done.Add(r);
            }
            if (done.Count < 2) return 0; pile.Make(on, "Small things (one mesh)", file, on.position);
            foreach (MeshRenderer r in done) { GameObject g = r.gameObject; Object.DestroyImmediate(r.GetComponent<MeshFilter>()); Object.DestroyImmediate(r); if (g.transform.childCount == 0 && g.GetComponents<Component>().Length == 1) Object.DestroyImmediate(g); }
            return done.Count;
        }

        /// <summary>A ball of 80 faces (Unity's has 768), one wide like Unity's.</summary>
        internal static Mesh LowBall()
        {
            const string path = "Assets/_Game/Art/Dangers/LowBall.asset"; var m = AssetDatabase.LoadAssetAtPath<Mesh>(path); if (m != null) return m; Directory.CreateDirectory(Path.GetDirectoryName(path));
            float g = (1f + Mathf.Sqrt(5f)) * 0.5f; var v = new List<Vector3> { new Vector3(-1, g, 0), new Vector3(1, g, 0), new Vector3(-1, -g, 0), new Vector3(1, -g, 0), new Vector3(0, -1, g), new Vector3(0, 1, g), new Vector3(0, -1, -g), new Vector3(0, 1, -g), new Vector3(g, 0, -1), new Vector3(g, 0, 1), new Vector3(-g, 0, -1), new Vector3(-g, 0, 1) }.Select(q => q.normalized).ToList();
            int[] t = { 0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8, 3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1 };
            var half = new Dictionary<(int, int), int>(); int Half(int a, int b) { var k = a < b ? (a, b) : (b, a); if (!half.TryGetValue(k, out int i)) { half[k] = i = v.Count; v.Add((v[a] + v[b]).normalized); } return i; } var fine = new List<int>();
            for (int i = 0; i < t.Length; i += 3) { int a = Half(t[i], t[i + 1]), b = Half(t[i + 1], t[i + 2]), c = Half(t[i + 2], t[i]); fine.AddRange(new[] { t[i], a, c, t[i + 1], b, a, t[i + 2], c, b, a, b, c }); }
            m = new Mesh { name = "LowBall" }; m.SetVertices(v.Select(q => q * 0.52f).ToList()); m.SetNormals(v); m.SetUVs(0, v.Select(q => new Vector2(q.x, q.z) * 0.5f + Vector2.one * 0.5f).ToList()); m.SetTriangles(fine, 0); m.RecalculateBounds(); AssetDatabase.CreateAsset(m, path); return m;
        }

        /// <summary>A swarm is 55 balls: with these a tenth of the faces, and nobody can tell on a bee.</summary>
        internal static string LightBees()
        {
            const string path = "Assets/_Game/Prefabs/Dangers/Bees.prefab"; GameObject root = PrefabUtility.LoadPrefabContents(path); int n = 0; Mesh low = LowBall(); foreach (MeshFilter f in root.GetComponentsInChildren<MeshFilter>(true)) if (f.sharedMesh != null && f.sharedMesh.name == "Sphere") { f.sharedMesh = low; n++; }
            if (n > 0) PrefabUtility.SaveAsPrefabAsset(root, path); PrefabUtility.UnloadPrefabContents(root); return n > 0 ? n + " balls of the bees are lighter now" : "the bees are light";
        }

        internal static GameObject Prefab(string name)
        {
            string path = AssetDatabase.FindAssets(name + " t:Prefab").Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault(p => Path.GetFileNameWithoutExtension(p) == name && !p.Contains("_Game/Prefabs"));
            return path != null ? AssetDatabase.LoadAssetAtPath<GameObject>(path) : throw new Exception("no model " + name);
        }
    }
}
#endif
