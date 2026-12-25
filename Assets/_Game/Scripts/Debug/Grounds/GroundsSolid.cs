#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ShiftJam
{
    /// <summary>
    /// What stops you in the grounds is what you see (D-0561). The packs' own colliders are boxes and balls: a square post in a round
    /// trunk (he walked into the bark, and was stopped by air beside it), a ball of air in the leaves, a block under a picnic table.
    /// Fit gives each piece the shape that is drawn: a tree its bark and never its leaves, a bush a ball a little inside its leaves,
    /// tables, rocks, the grill, the swing, the log and the barrow their own mesh, the low edges round sand and soil a body a toy can
    /// hop. Trees are also sunk to the widest part of their foot (the oaks' feet curve in again under it and seemed to hover).
    /// GroundsBuilder calls it last; YardSolidLander calls it on the grounds as they stand. Safe to run again.
    /// Open on purpose: grass, flowers, reeds, lilies, laundry.
    /// </summary>
    public static class GroundsSolid
    {
        /// <summary>Bark cut out of the licensed tree meshes: under _Imports, which stays out of the public repo.</summary>
        public const string BarkFolder = "Assets/_Imports/Baked Colliders";
        /// <summary>How high a border stands over the ground: a toy jumps 2.</summary>
        public const float BorderHeight = 1.25f;
        private static readonly string[] AsDrawn = { "TSP_Rock", "TSP_Wood_Table", "TSP_Grill", "TFF_Wooden_Swing", "TFF_Tree_Log" };

        public static void Fit(GroundsKit k)
        {
            int trees = 0, bushes = 0, props = 0, borders = 0; float deepest = 0f;
            foreach (Transform area in k.root.Cast<Transform>().ToList())
                foreach (Transform t in area.Cast<Transform>().ToList())
                {
                    string n = t.name;
                    if (n.Contains("_Bush_")) { Bush(t); bushes++; }
                    else if (n.Contains("_Tree_") && !n.Contains("Log")) { if (Tree(k, t, out float sunk)) { trees++; deepest = Mathf.Max(deepest, sunk); } }
                    else if (n == "Sand Edge" || n == "Bed Edge") { Border(k, t); borders++; }
                    else if (AsDrawn.Any(n.StartsWith)) { Drawn(t); if (n.StartsWith("TSP_Wood_Table")) TableTop(t); props++; }
                    else if (n.StartsWith("TFP_Wheelbarrow")) foreach (Transform part in t.GetComponentsInChildren<Transform>().Where(p => p.name == "TFP_Wheelbarrow_02A").ToList()) { Drawn(part); props++; }
                }
            k.log.AppendLine($"[Grounds] SOLID (D-0561): {trees} trees have their bark (sunk up to {deepest:F1} into the ground), {bushes} bushes a body, {props} tables, rocks and tools their own shape, {borders} low borders.");
        }

        /// <summary>The renderers that are drawn from near: LOD 0, and whatever has no LODs.</summary>
        private static List<MeshRenderer> Near(Transform t)
        {
            var far = new HashSet<Renderer>();
            foreach (LODGroup g in t.GetComponentsInChildren<LODGroup>(true)) { LOD[] all = g.GetLODs(); for (int i = 1; i < all.Length; i++) foreach (Renderer r in all[i].renderers) if (r != null && !all[0].renderers.Contains(r)) far.Add(r); }
            return t.GetComponentsInChildren<MeshRenderer>(true).Where(r => !far.Contains(r) && r.TryGetComponent(out MeshFilter f) && f.sharedMesh != null).ToList();
        }

        private static bool Leaves(Material m) => m == null || m.renderQueue >= 2900 || m.HasProperty("_AlphaClip") && m.GetFloat("_AlphaClip") > 0.5f;

        private static void Bare(Transform t) { foreach (Collider c in t.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c); }

        /// <summary>The meshes that are drawn, as they are drawn, less every part made of leaves.</summary>
        internal static List<MeshCollider> Drawn(Transform t)
        {
            Bare(t); var made = new List<MeshCollider>();
            foreach (MeshRenderer r in Near(t))
            {
                Mesh whole = r.GetComponent<MeshFilter>().sharedMesh; Material[] mats = r.sharedMaterials;
                int[] hard = Enumerable.Range(0, whole.subMeshCount).Where(i => !Leaves(mats[Mathf.Min(i, mats.Length - 1)])).ToArray(); if (hard.Length == 0) continue;
                var c = r.gameObject.AddComponent<MeshCollider>(); c.sharedMesh = hard.Length == whole.subMeshCount ? whole : Bark(whole, hard); made.Add(c);
            }
            return made;
        }

        private static Mesh Bark(Mesh whole, int[] hard)
        {
            string path = BarkFolder + "/" + whole.name + "_Bark.asset"; var have = AssetDatabase.LoadAssetAtPath<Mesh>(path); if (have != null) return have;
            Vector3[] all = whole.vertices; var at = new Dictionary<int, int>(); var points = new List<Vector3>(); var corners = new List<int>();
            foreach (int part in hard) foreach (int i in whole.GetTriangles(part)) { if (!at.TryGetValue(i, out int j)) { j = points.Count; at[i] = j; points.Add(all[i]); } corners.Add(j); }
            var bark = new Mesh { name = whole.name + "_Bark" }; bark.SetVertices(points); bark.SetTriangles(corners, 0); bark.RecalculateBounds();
            Directory.CreateDirectory(BarkFolder); AssetDatabase.CreateAsset(bark, path); return bark;
        }

        /// <summary>A tree: its bark is solid, and it stands with the widest ring of its foot a hair under the lowest ground round it.</summary>
        private static bool Tree(GroundsKit k, Transform t, out float sunk)
        {
            sunk = 0f; MeshCollider bark = Drawn(t).OrderByDescending(c => c.sharedMesh.vertexCount).FirstOrDefault(); if (bark == null) return false;
            Vector3[] v = bark.sharedMesh.vertices.Select(bark.transform.TransformPoint).ToArray(); float foot = v.Min(p => p.y), tall = v.Max(p => p.y) - foot;
            // the rings its foot is made of, each by its own middle: a trunk that leans is not a wide one
            var rings = new List<List<Vector3>>(); foreach (Vector3 p in v.Where(p => p.y < foot + tall * 0.1f).OrderBy(p => p.y)) { if (rings.Count == 0 || p.y - rings[rings.Count - 1][0].y > tall * 0.012f) rings.Add(new List<Vector3>()); rings[rings.Count - 1].Add(p); }
            float at = foot, wide = 0f; var mid = new Vector2(t.position.x, t.position.z);
            foreach (List<Vector3> ring in rings.Where(r => r.Count >= 4)) { var c = new Vector2(ring.Average(p => p.x), ring.Average(p => p.z)); float r = ring.Average(p => Vector2.Distance(new Vector2(p.x, p.z), c)); if (r > wide * 1.04f) { wide = r; at = ring.Average(p => p.y); mid = c; } }
            float ground = k.GroundAt(mid.x, mid.y); for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4f; ground = Mathf.Min(ground, k.GroundAt(mid.x + Mathf.Cos(a) * wide, mid.y + Mathf.Sin(a) * wide)); }
            sunk = at - foot + 1.4f; t.position += Vector3.up * (ground - 1.4f - at); return true;
        }

        /// <summary>A bush: a round body a third of the way in from the leaves' edge, so you brush the leaves and do not walk through the middle.</summary>
        private static void Bush(Transform t)
        {
            Bare(t); Bounds b = GroundsKit.BoundsOf(t.gameObject); float s = Mathf.Max(0.0001f, t.lossyScale.x), wide = Mathf.Min(b.size.x, b.size.z), tall = b.size.y * 0.9f;
            var c = t.gameObject.AddComponent<CapsuleCollider>(); c.direction = 1; c.radius = Mathf.Min(wide * 0.34f, tall * 0.5f) / s; c.height = tall / s; c.center = t.InverseTransformPoint(new Vector3(b.center.x, b.min.y + tall * 0.5f, b.center.z));
        }

        /// <summary>A border of a cube's length: its top Border Height over the highest ground along it, its foot under the lowest, and solid.</summary>
        public static void Border(GroundsKit k, Transform t)
        {
            Vector3 s = t.localScale, along = t.forward * (s.z * 0.5f); float hi = float.MinValue, lo = float.MaxValue;
            for (int i = 0; i <= 8; i++) { Vector3 p = t.position + along * (i / 4f - 1f); float g = k.GroundAt(p.x, p.z); hi = Mathf.Max(hi, g); lo = Mathf.Min(lo, g); }
            float top = hi + BorderHeight, foot = lo - 1f; t.position = new Vector3(t.position.x, (top + foot) * 0.5f, t.position.z); t.localScale = new Vector3(s.x, top - foot, s.z);
            if (!t.TryGetComponent(out BoxCollider box)) box = t.gameObject.AddComponent<BoxCollider>(); box.center = Vector3.zero; box.size = Vector3.one;
        }

        /// <summary>A picnic table's top is planks with gaps a toy falls through: a slab between them. The way under it stays open.</summary>
        private static void TableTop(Transform t)
        {
            MeshRenderer r = Near(t).FirstOrDefault(); if (r == null) return; Mesh m = r.GetComponent<MeshFilter>().sharedMesh; Bounds all = m.bounds;
            Vector3[] top = m.vertices.Where(p => p.y > all.max.y - all.size.y * 0.03f).ToArray(); if (top.Length == 0) return; var b = new Bounds(top[0], Vector3.zero); foreach (Vector3 p in top) b.Encapsulate(p);
            float thick = all.size.y * 0.05f; var c = r.gameObject.AddComponent<BoxCollider>(); c.center = new Vector3(b.center.x, all.max.y - thick * 0.5f, b.center.z); c.size = new Vector3(b.size.x, thick, b.size.z);
        }
    }
}
#endif
