#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace ShiftJam
{
    /// <summary>
    /// Lands the house's outer skin (D-0279) into the open Greybox from Data/House/HouseShellSettings: skirts under the upper
    /// rooms' outer edges (from the ground floor's roof, or from the ground where nothing is below, up to the room's floor)
    /// and a roof on each room at its ceiling's height. One-sided meshes facing outward, no colliders, world-scaled texture
    /// so the brick matches the walls. Made again from nothing each run under the house root's "House Shell (D-0279)".
    /// Menu: Shift Jam > House > Land House Shell (D-0279); marked changed, not saved.
    /// </summary>
    public static class HouseShellBuilder
    {
        private const string Tag = "[HouseShell]";
        private const string RootName = "House Shell (D-0279)";
        private const string MaterialFolder = "Assets/_Game/Data/House";

        private struct Tile { public Rect rect; public float bottom; }

        [MenuItem("Shift Jam/House/Land House Shell (D-0279)")]
        public static void LandMenu() => Debug.Log(Land(SceneManager.GetActiveScene()));

        /// <summary>The skin is read from the house's own tiles, not from whole rooms (a room can hold more than one box:
        /// the playroom holds the wardrobe): a roof over every ceiling tile at that tile's height; a skirt along every edge of
        /// an upper floor tile that has no floor beside it, from the ground floor's roof where its floor lies below, else
        /// from the ground, up to that tile's underside.</summary>
        public static string Land(Scene scene)
        {
            var b = new StringBuilder();
            HouseShellSettings s = Settings();
            var yard = AssetDatabase.LoadAssetAtPath<GaiaYardSettings>(GaiaYardSettings.AssetPath);
            float ground = yard != null ? yard.groundY : 0f;
            Transform house = Objectives.Resolve(scene, s.houseRoot);
            if (house == null) return $"{Tag} NOT landed: no {s.houseRoot}.";
            Transform old = house.Find(RootName);
            if (old != null) Object.DestroyImmediate(old.gameObject);

            var upper = new List<Tile>();
            var groundFloors = new List<Rect>();
            float groundTop = float.MinValue;
            var roofQuads = new List<Vector3[]>();
            foreach (Transform room in house)
            {
                if (System.Array.IndexOf(s.notRooms, room.name) >= 0) continue;
                bool isGround = room.name == s.groundFloor, roofed = System.Array.IndexOf(s.noRoof, room.name) < 0;
                int floors = 0, ceilings = 0;
                foreach (Renderer rd in room.GetComponentsInChildren<Renderer>(false))
                {
                    if (rd is ParticleSystemRenderer) continue;
                    Bounds bb = rd.bounds;
                    var rect = Rect.MinMaxRect(bb.min.x, bb.min.z, bb.max.x, bb.max.z);
                    if (rd.name.StartsWith("Floor"))
                    {
                        floors++;
                        if (isGround) groundFloors.Add(rect); else upper.Add(new Tile { rect = rect, bottom = bb.min.y });
                    }
                    else if (rd.name.StartsWith("Ceiling"))
                    {
                        ceilings++;
                        if (isGround) groundTop = Mathf.Max(groundTop, bb.max.y);
                        if (roofed) roofQuads.Add(Flat(rect, bb.max.y + s.roofLift));
                    }
                }
                b.AppendLine($"{Tag} {room.name}: {floors} floor tiles, {ceilings} ceiling tiles{(roofed ? "" : " (no roof: its own tall parts)")}.");
            }
            if (groundFloors.Count == 0) return b + $"{Tag} NOT landed: no floor tiles in the ground floor room \"{s.groundFloor}\".";

            var skirtQuads = new List<Vector3[]>();
            float step = Mathf.Max(1f, s.skirtStep);
            foreach (Tile t in upper)
                foreach (Edge e in Edges(t.rect))
                {
                    float length = Vector2.Distance(e.a, e.b);
                    int pieces = Mathf.Max(1, Mathf.CeilToInt(length / step));
                    for (int i = 0; i < pieces; i++)
                    {
                        Vector2 p0 = Vector2.Lerp(e.a, e.b, i / (float)pieces), p1 = Vector2.Lerp(e.a, e.b, (i + 1) / (float)pieces);
                        Vector2 mid = (p0 + p1) * 0.5f;
                        if (FloorAt(upper, mid + e.outward * 1f, t.bottom)) continue;   // another floor beside it: inside the house
                        float baseY = Inside(groundFloors, mid - e.outward * 0.5f) ? groundTop : ground;
                        if (baseY >= t.bottom - 0.01f) continue;
                        skirtQuads.Add(Wall(p0, p1, baseY, t.bottom, e.outward));
                    }
                }

            var holder = new GameObject(RootName).transform;
            holder.SetParent(house, false);
            Part(holder, "Skirts", skirtQuads, s.skirt, s.textureTile, true);
            Part(holder, "Roofs", roofQuads, RoofMaterial(s), s.textureTile, false);
            EditorSceneManager.MarkSceneDirty(scene);
            b.AppendLine($"{Tag} {skirtQuads.Count} skirt faces ({(s.skirt != null ? s.skirt.name : "NO MATERIAL")}) under {upper.Count} upper floor tiles; {roofQuads.Count} roof tiles ({RoofMaterial(s).name}); the ground floor's roof at {groundTop:F0}; one-sided, outward, no colliders.");
            return b.ToString();
        }

        /// <summary>An upper floor tile at about that height holds this point.</summary>
        private static bool FloorAt(List<Tile> tiles, Vector2 p, float bottom)
        {
            foreach (Tile u in tiles) if (Mathf.Abs(u.bottom - bottom) < 8f && u.rect.Contains(p)) return true;
            return false;
        }

        private static bool Inside(List<Rect> rects, Vector2 p)
        {
            foreach (Rect r in rects) if (r.Contains(p)) return true;
            return false;
        }

        private struct Edge { public Vector2 a, b, outward; }

        private static IEnumerable<Edge> Edges(Rect r)
        {
            yield return new Edge { a = new Vector2(r.xMin, r.yMax), b = new Vector2(r.xMax, r.yMax), outward = Vector2.up };      // north
            yield return new Edge { a = new Vector2(r.xMax, r.yMin), b = new Vector2(r.xMin, r.yMin), outward = Vector2.down };    // south
            yield return new Edge { a = new Vector2(r.xMax, r.yMax), b = new Vector2(r.xMax, r.yMin), outward = Vector2.right };   // east
            yield return new Edge { a = new Vector2(r.xMin, r.yMin), b = new Vector2(r.xMin, r.yMax), outward = Vector2.left };    // west
        }

        // ------------------------------------------------------------------ faces

        private static Vector3[] Wall(Vector2 p0, Vector2 p1, float y0, float y1, Vector2 outward)
        {
            var a = new Vector3(p0.x, y0, p0.y); var bb = new Vector3(p0.x, y1, p0.y);
            var c = new Vector3(p1.x, y1, p1.y); var d = new Vector3(p1.x, y0, p1.y);
            return Facing(a, bb, c, d, new Vector3(outward.x, 0f, outward.y));
        }

        private static Vector3[] Flat(Rect r, float y)
        {
            var a = new Vector3(r.xMin, y, r.yMin); var bb = new Vector3(r.xMin, y, r.yMax);
            var c = new Vector3(r.xMax, y, r.yMax); var d = new Vector3(r.xMax, y, r.yMin);
            return Facing(a, bb, c, d, Vector3.up);
        }

        /// <summary>The quad's corners in the order that makes its front face look along <paramref name="normal"/>.</summary>
        private static Vector3[] Facing(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal)
        {
            Vector3 n = Vector3.Cross(b - a, c - a);
            return Vector3.Dot(n, normal) >= 0f ? new[] { a, b, c, d } : new[] { a, d, c, b };
        }

        private static void Part(Transform parent, string name, List<Vector3[]> quads, Material material, float tile, bool vertical)
        {
            if (quads.Count == 0) return;
            var verts = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>();
            foreach (Vector3[] q in quads)
            {
                int i = verts.Count;
                // A wall's texture runs along the wall in world units (x or z, whichever the wall runs along), so the
                // brick lines up across neighbouring pieces and is never stretched by a piece's own shape.
                Vector3 span = Mathf.Abs(q[1].y - q[0].y) < 0.001f ? q[1] - q[0] : q[3] - q[0];
                bool alongX = Mathf.Abs(span.x) >= Mathf.Abs(span.z);
                foreach (Vector3 v in q)
                {
                    verts.Add(v);
                    uvs.Add(vertical ? new Vector2((alongX ? v.x : v.z) / tile, v.y / tile) : new Vector2(v.x / tile, v.z / tile));
                }
                tris.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
            }
            var mesh = new UnityEngine.Mesh { name = "HouseShell_" + name, indexFormat = verts.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertices(verts); mesh.SetUVs(0, uvs); mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
            string path = $"{MaterialFolder}/HouseShell_{name}.asset";
            Directory.CreateDirectory(MaterialFolder);
            var saved = AssetDatabase.LoadAssetAtPath<UnityEngine.Mesh>(path);
            if (saved == null) AssetDatabase.CreateAsset(mesh, path);
            else { saved.Clear(); EditorUtility.CopySerialized(mesh, saved); mesh = saved; }
            AssetDatabase.SaveAssets();
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = AssetDatabase.LoadAssetAtPath<UnityEngine.Mesh>(path);
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = material;
            mr.shadowCastingMode = ShadowCastingMode.TwoSided;   // one-sided faces still cast whole shadows
        }

        // ------------------------------------------------------------------ data

        private static Material RoofMaterial(HouseShellSettings s)
        {
            if (s.roof != null) return s.roof;
            Directory.CreateDirectory(MaterialFolder);
            string path = MaterialFolder + "/House_Roof.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "House_Roof" }; AssetDatabase.CreateAsset(m, path); }
            m.SetColor("_BaseColor", s.roofColour); m.SetFloat("_Smoothness", 0.15f);
            EditorUtility.SetDirty(m);
            s.roof = m;
            EditorUtility.SetDirty(s);
            AssetDatabase.SaveAssetIfDirty(s);
            return m;
        }

        private static HouseShellSettings Settings()
        {
            var s = AssetDatabase.LoadAssetAtPath<HouseShellSettings>(HouseShellSettings.AssetPath);
            if (s != null) return s;
            Directory.CreateDirectory(Path.GetDirectoryName(HouseShellSettings.AssetPath));
            s = ScriptableObject.CreateInstance<HouseShellSettings>();
            // The upper rooms' outer brick, read from the material the walls already wear on their outer side.
            foreach (string guid in AssetDatabase.FindAssets("Wall_Side_1 t:Material"))
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                if (m != null && m.name == "Wall_Side_1") { s.skirt = m; break; }
            }
            AssetDatabase.CreateAsset(s, HouseShellSettings.AssetPath);
            return s;
        }
    }
}
#endif
