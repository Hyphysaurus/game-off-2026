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
    /// The house is read through HouseTiles, the same reader the nets under the overhangs (D-0282) use. Since D-0281 it
    /// also skins the walls built to be seen from inside only (the hallway's tall end) and lays the covers over what pokes
    /// out of the house (the Stairway Run's tunnel), from HouseShellSettings > Bare Parts And Covers. Since D-0284 no
    /// face is laid across what runs through the house (HouseShellSettings > Kept Clear: the Stairway Run's track).
    /// Menu: Shift Jam > House > Land House Shell (D-0279); marked changed, not saved.
    /// </summary>
    public static class HouseShellBuilder
    {
        private const string Tag = "[HouseShell]";
        private const string RootName = "House Shell (D-0279)";
        private const string MaterialFolder = "Assets/_Game/Data/House";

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

            HouseTiles tiles = HouseTiles.Read(house, s);
            var clear = new Clearing(scene, s);
            var roofQuads = new List<Vector3[]>();
            foreach (HouseTiles.Tile c in tiles.ceilings) if (tiles.Roofed(c.room)) clear.Flats(roofQuads, c.rect, c.top + s.roofLift);
            foreach (HouseTiles.RoomCount c in tiles.rooms)
                b.AppendLine($"{Tag} {c.name}: {c.floors} floor tiles, {c.ceilings} ceiling tiles{(c.roofed ? "" : " (no roof: its own tall parts)")}.");
            if (tiles.groundFloors.Count == 0) return b + $"{Tag} NOT landed: no floor tiles in the ground floor room \"{s.groundFloor}\".";
            float groundTop = tiles.groundTop;

            var skirtQuads = new List<Vector3[]>();
            float step = Mathf.Max(1f, s.skirtStep);
            foreach (HouseTiles.Tile t in tiles.upper)
                foreach (Edge e in Edges(t.rect))
                {
                    float length = Vector2.Distance(e.a, e.b);
                    int pieces = Mathf.Max(1, Mathf.CeilToInt(length / step));
                    for (int i = 0; i < pieces; i++)
                    {
                        Vector2 p0 = Vector2.Lerp(e.a, e.b, i / (float)pieces), p1 = Vector2.Lerp(e.a, e.b, (i + 1) / (float)pieces);
                        Vector2 mid = (p0 + p1) * 0.5f;
                        if (tiles.UpperFloorAt(mid + e.outward * 1f, t.bottom)) continue;   // another floor beside it: inside the house
                        float baseY = tiles.OverGround(mid - e.outward * 0.5f) ? groundTop : ground;
                        if (baseY >= t.bottom - 0.01f) continue;
                        clear.Walls(skirtQuads, p0, p1, baseY, t.bottom, e.outward);
                    }
                }

            int bare = Bare(house, s, clear, skirtQuads, roofQuads, out int bareRoofs);
            int coverFaces = Covers(s, clear, skirtQuads, roofQuads);

            var holder = new GameObject(RootName).transform;
            holder.SetParent(house, false);
            Part(holder, "Skirts", skirtQuads, s.skirt, s.textureTile, true);
            Part(holder, "Roofs", roofQuads, RoofMaterial(s), s.textureTile, false, s.roofsSolid);
            EditorSceneManager.MarkSceneDirty(scene);
            b.AppendLine($"{Tag} {skirtQuads.Count} skirt faces ({(s.skirt != null ? s.skirt.name : "NO MATERIAL")}) under {tiles.upper.Count} upper floor tiles; {roofQuads.Count} roof tiles ({RoofMaterial(s).name}); the ground floor's roof at {groundTop:F0}; one-sided, outward, no colliders.");
            b.AppendLine($"{Tag} kept clear (D-0284): {clear.Boxes} piece(s) under {string.Join(", ", s.keepClear)}; {clear.Cut} face(s) cut round them{(clear.Missing.Length > 0 ? "; NOT found: " + clear.Missing : "")}.");
            b.AppendLine($"{Tag} bare parts (D-0281): {bare} wall face(s) in brick ({string.Join(", ", s.bareWalls)}...), {bareRoofs} roof(s) ({string.Join(", ", s.bareRoofs)}...); {s.covers.Length} cover(s), {coverFaces} brick face(s) and their roofs.");
            return b.ToString();
        }

        private const float FaceLift = 0.05f;   // a skin stands this far off the wall it covers

        /// <summary>Brick on the outer face of every wall made to be seen from inside only (Bare Walls: the hallway's tall
        /// end), the face away from the middle of all of them; a roof over every Bare Roofs ceiling.</summary>
        private static int Bare(Transform house, HouseShellSettings s, Clearing clear, List<Vector3[]> skirts, List<Vector3[]> roofs, out int roofCount)
        {
            roofCount = 0;
            var walls = new List<Bounds>();
            foreach (Transform room in house)
            {
                if (!HouseTiles.IsRoom(room, s)) continue;
                foreach (Renderer rd in room.GetComponentsInChildren<Renderer>(false))
                {
                    if (rd is ParticleSystemRenderer) continue;
                    Bounds bb = rd.bounds;
                    if (Named(rd.name, s.bareWalls)) walls.Add(bb);
                    else if (Named(rd.name, s.bareRoofs)) { clear.Flats(roofs, Rect.MinMaxRect(bb.min.x, bb.min.z, bb.max.x, bb.max.z), bb.max.y + s.roofLift); roofCount++; }
                }
            }
            if (walls.Count == 0) return 0;
            Bounds all = walls[0];
            foreach (Bounds w in walls) all.Encapsulate(w);
            foreach (Bounds w in walls)
            {
                if (w.size.x <= w.size.z)
                {
                    float sign = w.center.x >= all.center.x ? 1f : -1f, x = (sign > 0f ? w.max.x : w.min.x) + sign * FaceLift;
                    clear.Walls(skirts, new Vector2(x, w.min.z), new Vector2(x, w.max.z), w.min.y, w.max.y, new Vector2(sign, 0f));
                }
                else
                {
                    float sign = w.center.z >= all.center.z ? 1f : -1f, z = (sign > 0f ? w.max.z : w.min.z) + sign * FaceLift;
                    clear.Walls(skirts, new Vector2(w.min.x, z), new Vector2(w.max.x, z), w.min.y, w.max.y, new Vector2(0f, sign));
                }
            }
            return walls.Count;
        }

        /// <summary>The covers: brick on each side that is not open, a roof on top. No bottom: they stand on a roof or
        /// the ground.</summary>
        private static int Covers(HouseShellSettings s, Clearing clear, List<Vector3[]> skirts, List<Vector3[]> roofs)
        {
            int faces = 0;
            foreach (HouseShellSettings.Cover c in s.covers)
            {
                Vector2 a = Vector2.Min(c.min, c.max), d = Vector2.Max(c.min, c.max);
                if ((c.open & GroundsLayout.Sides.North) == 0) { clear.Walls(skirts, new Vector2(a.x, d.y), new Vector2(d.x, d.y), c.bottom, c.top, Vector2.up); faces++; }
                if ((c.open & GroundsLayout.Sides.South) == 0) { clear.Walls(skirts, new Vector2(a.x, a.y), new Vector2(d.x, a.y), c.bottom, c.top, Vector2.down); faces++; }
                if ((c.open & GroundsLayout.Sides.East) == 0) { clear.Walls(skirts, new Vector2(d.x, a.y), new Vector2(d.x, d.y), c.bottom, c.top, Vector2.right); faces++; }
                if ((c.open & GroundsLayout.Sides.West) == 0) { clear.Walls(skirts, new Vector2(a.x, a.y), new Vector2(a.x, d.y), c.bottom, c.top, Vector2.left); faces++; }
                clear.Flats(roofs, Rect.MinMaxRect(a.x, a.y, d.x, d.y), c.top);
            }
            return faces;
        }

        /// <summary>What must stay clear of the shell (D-0284): a box round each piece under HouseShellSettings > Keep Clear
        /// (Clear Side wider, Clear Height taller). A wall or a flat that would cross a box is laid in the pieces left round
        /// it, so the tunnel's inside never shows a face of the shell.</summary>
        private sealed class Clearing
        {
            private readonly List<Bounds> _boxes = new List<Bounds>();
            private readonly List<string> _missing = new List<string>();
            private const float Sliver = 0.05f;
            public int Cut { get; private set; }
            public int Boxes => _boxes.Count;
            public string Missing => string.Join(", ", _missing);

            public Clearing(Scene scene, HouseShellSettings s)
            {
                if (s.keepClear == null) return;
                foreach (string path in s.keepClear)
                {
                    Transform root = string.IsNullOrEmpty(path) ? null : Objectives.Resolve(scene, path);
                    if (root == null) { _missing.Add(path); continue; }
                    foreach (Transform piece in root)
                    {
                        if (!piece.gameObject.activeInHierarchy) continue;
                        bool any = false; Bounds all = default;
                        foreach (Renderer r in piece.GetComponentsInChildren<Renderer>(false))
                        {
                            if (r is ParticleSystemRenderer) continue;
                            if (!any) { all = r.bounds; any = true; } else all.Encapsulate(r.bounds);
                        }
                        if (!any) continue;
                        all.SetMinMax(new Vector3(all.min.x - s.clearSide, all.min.y, all.min.z - s.clearSide), new Vector3(all.max.x + s.clearSide, all.max.y + s.clearHeight, all.max.z + s.clearSide));
                        _boxes.Add(all);
                    }
                }
            }

            /// <summary>A wall from p0 to p1 (x, z), y0 to y1, less whatever of it would cross a box.</summary>
            public void Walls(List<Vector3[]> into, Vector2 p0, Vector2 p1, float y0, float y1, Vector2 outward)
            {
                bool alongX = Mathf.Abs(p1.x - p0.x) >= Mathf.Abs(p1.y - p0.y);
                float line = alongX ? p0.y : p0.x;   // the wall's plane: its z when it runs along x, else its x
                float s0 = alongX ? Mathf.Min(p0.x, p1.x) : Mathf.Min(p0.y, p1.y), s1 = alongX ? Mathf.Max(p0.x, p1.x) : Mathf.Max(p0.y, p1.y);
                var parts = new List<Rect> { Rect.MinMaxRect(s0, Mathf.Min(y0, y1), s1, Mathf.Max(y0, y1)) };   // x = along the wall, y = height
                bool cut = false;
                foreach (Bounds box in _boxes)
                {
                    float n0 = alongX ? box.min.z : box.min.x, n1 = alongX ? box.max.z : box.max.x;
                    if (line < n0 || line > n1) continue;
                    Rect hole = alongX ? Rect.MinMaxRect(box.min.x, box.min.y, box.max.x, box.max.y) : Rect.MinMaxRect(box.min.z, box.min.y, box.max.z, box.max.y);
                    var next = new List<Rect>();
                    foreach (Rect part in parts) { if (part.Overlaps(hole)) cut = true; next.AddRange(HouseTiles.Subtract(part, hole)); }
                    parts = next;
                }
                if (cut) Cut++;
                foreach (Rect part in parts)
                {
                    if (part.width < Sliver || part.height < Sliver) continue;
                    Vector2 a = alongX ? new Vector2(part.xMin, line) : new Vector2(line, part.xMin), d = alongX ? new Vector2(part.xMax, line) : new Vector2(line, part.xMax);
                    into.Add(Wall(a, d, part.yMin, part.yMax, outward));
                }
            }

            /// <summary>A flat (a roof) over <paramref name="r"/> at height y, less whatever of it lies inside a box.</summary>
            public void Flats(List<Vector3[]> into, Rect r, float y)
            {
                var parts = new List<Rect> { r };
                bool cut = false;
                foreach (Bounds box in _boxes)
                {
                    if (y < box.min.y || y > box.max.y) continue;
                    Rect hole = Rect.MinMaxRect(box.min.x, box.min.z, box.max.x, box.max.z);
                    var next = new List<Rect>();
                    foreach (Rect part in parts) { if (part.Overlaps(hole)) cut = true; next.AddRange(HouseTiles.Subtract(part, hole)); }
                    parts = next;
                }
                if (cut) Cut++;
                foreach (Rect part in parts) if (part.width >= Sliver && part.height >= Sliver) into.Add(Flat(part, y));
            }
        }

        private static bool Named(string name, string[] starts)
        {
            if (starts == null) return false;
            foreach (string st in starts) if (!string.IsNullOrEmpty(st) && name.StartsWith(st)) return true;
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

        private static void Part(Transform parent, string name, List<Vector3[]> quads, Material material, float tile, bool vertical, bool solid = false)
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
            if (solid) go.AddComponent<MeshCollider>().sharedMesh = go.GetComponent<MeshFilter>().sharedMesh;   // D-0389: the roofs can be stood on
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
