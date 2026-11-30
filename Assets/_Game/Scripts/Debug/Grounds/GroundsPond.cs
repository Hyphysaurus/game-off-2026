#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace ShiftJam
{
    /// <summary>
    /// A pond of the layout (D-0280): water over its own outline (any shape: the outline is cut into triangles), lily pads
    /// on the water, reeds and rocks round its real edge, a log lying out from its far end. The bowl itself is the
    /// terrain's (GroundsTerrain digs it); the water stands Water Below Lawn under the lawn, a hair under the bank's lip, so
    /// its edge tucks in. The water has no collider: a toy that walks in wades on the pond's floor.
    /// </summary>
    public static class GroundsPond
    {
        private const string MeshFolder = "Assets/_Game/Art/Garden/Terrain";
        private const string PondMaterial = "Assets/_Game/Art/Garden/Materials/Garden_Pond.mat";

        public static void Build(GroundsKit k, GroundsLayout.Pond pond, int index)
        {
            if (pond.outline == null || pond.outline.Length < 3) { k.log.AppendLine($"[Grounds] POND {pond.name}: fewer than 3 outline points, skipped."); return; }
            Transform area = k.Group(string.IsNullOrEmpty(pond.name) ? "Pond" : pond.name);
            float water = k.G - GroundsTerrain.WaterBelowLawn;
            Water(k, pond, area, water, index);
            float perimeter = GroundsShape.Perimeter(pond.outline);
            for (int i = 0; i < pond.lilies; i++)
            {
                Vector2 p = GroundsShape.RandomInside(pond.outline, k.rng, 8f);
                k.Put(k.kit.lilies, area, p.x, p.y, 0f, k.Range(0f, 360f), fixedY: water + 0.15f);
            }
            for (int i = 0; i < pond.reeds; i++)
            {
                Vector2 p = GroundsShape.OnEdge(pond.outline, (i + k.Range(0f, 0.8f)) / pond.reeds, out Vector2 outward);
                p += outward * k.Range(-3f, 6f);
                k.Put(k.kit.reeds, area, p.x, p.y, -2f, k.Range(0f, 360f));
            }
            for (int i = 0; i < pond.rocks; i++)
            {
                Vector2 p = GroundsShape.OnEdge(pond.outline, (i + k.Range(0f, 0.6f)) / pond.rocks, out Vector2 outward);
                p += outward * k.Range(4f, 9f);
                k.Put(k.kit.rocks, area, p.x, p.y, -3f, k.Range(0f, 360f));
            }
            if (pond.log)
            {
                // From the outline point furthest from the pond's middle, lying out over the water.
                Vector2 mid = GroundsShape.Bounds(pond.outline).center, far = pond.outline[0];
                foreach (Vector2 v in pond.outline) if (Vector2.Distance(v, mid) > Vector2.Distance(far, mid)) far = v;
                Vector2 into = (mid - far).normalized;
                Vector2 at = far + into * 14f;
                k.Put(k.kit.pondLog, area, at.x, at.y, -2f, Mathf.Atan2(into.x, into.y) * Mathf.Rad2Deg + 90f);
            }
            k.KeepOut(pond.outline, pond.bank + 12f);
            k.log.AppendLine($"[Grounds] POND {pond.name}: {pond.outline.Length}-point outline, {perimeter:F0} round, {pond.depth} deep; {pond.lilies} lilies, {pond.reeds} reeds, {pond.rocks} rocks{(pond.log ? ", a log" : "")}.");
        }

        private static void Water(GroundsKit k, GroundsLayout.Pond pond, Transform parent, float y, int index)
        {
            Vector2[] o = pond.outline;
            var verts = new List<Vector3>(o.Length);
            foreach (Vector2 v in o) verts.Add(new Vector3(v.x, y, v.y));
            List<int> tris = GroundsShape.Triangulate(o);
            for (int i = 0; i + 2 < tris.Count; i += 3)
            {
                // every triangle faces up (a triangle's front is its clockwise side seen from above)
                Vector3 a = verts[tris[i]], b = verts[tris[i + 1]], c = verts[tris[i + 2]];
                if (Vector3.Cross(b - a, c - a).y < 0f) { int t = tris[i + 1]; tris[i + 1] = tris[i + 2]; tris[i + 2] = t; }
            }
            var uvs = new List<Vector2>(o.Length);
            foreach (Vector2 v in o) uvs.Add(v / 60f);
            var mesh = new UnityEngine.Mesh { name = $"Grounds_Pond_{index}" };
            mesh.SetVertices(verts); mesh.SetUVs(0, uvs); mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            Directory.CreateDirectory(MeshFolder);
            string path = $"{MeshFolder}/Grounds_Pond_{index}.asset";
            var saved = AssetDatabase.LoadAssetAtPath<UnityEngine.Mesh>(path);
            if (saved == null) AssetDatabase.CreateAsset(mesh, path);
            else { saved.Clear(); EditorUtility.CopySerialized(mesh, saved); }
            var go = new GameObject("Water");
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = AssetDatabase.LoadAssetAtPath<UnityEngine.Mesh>(path);
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = k.kit.pondWater != null ? k.kit.pondWater : AssetDatabase.LoadAssetAtPath<Material>(PondMaterial);
            mr.shadowCastingMode = ShadowCastingMode.Off;   // a water surface throws no shadow on its own bed
            if (mr.sharedMaterial == null) k.log.AppendLine($"[Grounds] POND: no water material (kit > Pond Water, or {PondMaterial}): the water is unlit default.");
            else k.log.AppendLine($"[Grounds] POND {pond.name}: water {mr.sharedMaterial.name}.");
            if (tris.Count / 3 < o.Length - 2) k.log.AppendLine($"[Grounds] POND {pond.name}: its outline crosses itself; only {tris.Count / 3} of {o.Length - 2} water triangles made.");
        }
    }
}
#endif
