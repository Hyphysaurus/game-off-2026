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
    /// Since D-0389 the roofs are solid, and since D-0390 not under a way down through an upper floor (HouseShellSettings
    /// > Ways Down Through The Roofs: the hallway's trapdoor): SolidRoofs gives the Roofs part its collider, the drawn
    /// roofs less those openings. Since D-0419 the brick walls are solid too (HouseShellSettings > Walls Solid): SolidWalls
    /// puts a box behind every face of the Skirts part, under "Walls Solid (D-0419)".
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

            int opened = Open(s, skirtQuads);
            var holder = new GameObject(RootName).transform;
            holder.SetParent(house, false);
            Part(holder, "Skirts", skirtQuads, s.skirt, s.textureTile, true);
            Part(holder, "Roofs", roofQuads, RoofMaterial(s), s.textureTile, false);
            string solid = SolidRoofs(scene, s, house, tiles) + SolidWalls(scene, s, house, tiles, clear);
            EditorSceneManager.MarkSceneDirty(scene);
            b.AppendLine($"{Tag} {skirtQuads.Count} skirt faces ({(s.skirt != null ? s.skirt.name : "NO MATERIAL")}) under {tiles.upper.Count} upper floor tiles; {roofQuads.Count} roof tiles ({RoofMaterial(s).name}); the ground floor's roof at {groundTop:F0}; one-sided, outward.");
            b.AppendLine($"{Tag} kept clear (D-0284): {clear.Boxes} piece(s) under {string.Join(", ", s.keepClear)}; {clear.Cut} face(s) cut round them{(clear.Missing.Length > 0 ? "; NOT found: " + clear.Missing : "")}.");
            b.AppendLine($"{Tag} bare parts (D-0281): {bare} wall face(s) in brick ({string.Join(", ", s.bareWalls)}...), {bareRoofs} roof(s) ({string.Join(", ", s.bareRoofs)}...); {s.covers.Length} cover(s), {coverFaces} brick face(s) and their roofs.");
            if (s.openings.Length > 0) b.AppendLine($"{Tag} openings (D-0555): {opened} brick face(s) cut round {s.openings.Length} way(s) in.");
            b.Append(solid);
            return b.ToString();
        }

        /// <summary>D-0555: ways in through the brick (the garage's door): every upright face that crosses an opening is cut round it, so
        /// neither the picture nor the boxes behind it (made from the picture) are left there.</summary>
        private static int Open(HouseShellSettings s, List<Vector3[]> quads)
        {
            int cut = 0;
            foreach (Bounds way in s.openings)
                foreach (Vector3[] q in quads.ToArray())
                {
                    Vector3 lo = Vector3.Min(Vector3.Min(q[0], q[1]), Vector3.Min(q[2], q[3])), hi = Vector3.Max(Vector3.Max(q[0], q[1]), Vector3.Max(q[2], q[3]));
                    if (hi.y - lo.y < 0.05f || lo.x > way.max.x || hi.x < way.min.x || lo.y >= way.max.y || hi.y <= way.min.y || lo.z > way.max.z || hi.z < way.min.z) continue;
                    int k = hi.x - lo.x < 0.05f ? 2 : hi.z - lo.z < 0.05f ? 0 : -1; if (k < 0 || lo[k] >= way.max[k] - 0.01f || hi[k] <= way.min[k] + 0.01f) continue;
                    quads.Remove(q); cut++; float a = Mathf.Max(lo[k], way.min[k]), z = Mathf.Min(hi[k], way.max[k]);
                    void Keep(float u0, float u1, float y0, float y1)
                    {
                        if (u1 - u0 < 0.05f || y1 - y0 < 0.05f) return; var n = new Vector3[4];
                        for (int i = 0; i < 4; i++) { n[i] = q[i]; n[i][k] = q[i][k] - lo[k] < hi[k] - q[i][k] ? u0 : u1; n[i].y = q[i].y - lo.y < hi.y - q[i].y ? y0 : y1; }
                        quads.Add(n);
                    }
                    Keep(lo[k], a, lo.y, hi.y); Keep(z, hi[k], lo.y, hi.y); Keep(a, z, lo.y, way.min.y); Keep(a, z, way.max.y, hi.y);
                }
            return cut;
        }

        // ------------------------------------------------------------------ what of the roofs is solid

        /// <summary>D-0389, D-0390: gives the shell's Roofs part, as it stands in the scene, its collider again (the shell
        /// itself is not rebuilt). Marked changed, not saved.</summary>
        public static string LandSolidRoofs(Scene scene)
        {
            HouseShellSettings s = Settings();
            Transform house = Objectives.Resolve(scene, s.houseRoot);
            if (house == null) return $"{Tag} roofs NOT made solid: no {s.houseRoot}.";
            string report = SolidRoofs(scene, s, house, HouseTiles.Read(house, s));
            EditorSceneManager.MarkSceneDirty(scene);
            return report;
        }

        /// <summary>The Roofs part's collider: the drawn roofs (D-0389), less an opening round every way down through an
        /// upper floor (D-0390). The picture is not cut, only what is solid: a roof under an upper floor is seen by nobody
        /// but who drops through that floor, and they must land in the room below. Roofs Solid off: no collider.</summary>
        private static string SolidRoofs(Scene scene, HouseShellSettings s, Transform house, HouseTiles tiles)
        {
            Transform shell = house.Find(RootName);
            Transform roofs = shell != null ? shell.Find("Roofs") : null;
            MeshFilter mf = roofs != null ? roofs.GetComponent<MeshFilter>() : null;
            if (mf == null || mf.sharedMesh == null) return $"{Tag} roofs NOT made solid: no {RootName}/Roofs mesh.\n";
            MeshCollider mc = roofs.GetComponent<MeshCollider>();
            if (!s.roofsSolid)
            {
                if (mc != null) Object.DestroyImmediate(mc);
                return $"{Tag} roofs: drawn only (Roofs Solid is off).\n";
            }
            if (mc == null) mc = roofs.gameObject.AddComponent<MeshCollider>();
            mc.enabled = true;

            var b = new StringBuilder();
            List<Bounds> holes = DropHoles(scene, s, tiles, b);
            UnityEngine.Mesh drawn = mf.sharedMesh;
            Vector3[] v = drawn.vertices;
            if (holes.Count == 0 || v.Length % 4 != 0 || drawn.triangles.Length != v.Length / 4 * 6)
            {
                mc.sharedMesh = drawn;
                EditorUtility.SetDirty(mc);
                if (holes.Count > 0) b.AppendLine($"{Tag} ways down NOT opened: the Roofs mesh is not this builder's four-corner tiles ({v.Length} corners). Run Land House Shell first.");
                return b + $"{Tag} roofs: solid, all of them ({v.Length / 4} tiles).\n";
            }

            // every roof tile, in the world, less the openings at its height
            var quads = new List<Vector3[]>();
            int cut = 0;
            for (int i = 0; i < v.Length; i += 4)
            {
                var q = new[] { roofs.TransformPoint(v[i]), roofs.TransformPoint(v[i + 1]), roofs.TransformPoint(v[i + 2]), roofs.TransformPoint(v[i + 3]) };
                float y = q[0].y;
                bool flat = Mathf.Abs(q[1].y - y) < 0.001f && Mathf.Abs(q[2].y - y) < 0.001f && Mathf.Abs(q[3].y - y) < 0.001f;
                var parts = new List<Rect> { Rect.MinMaxRect(Mathf.Min(q[0].x, q[1].x, q[2].x, q[3].x), Mathf.Min(q[0].z, q[1].z, q[2].z, q[3].z), Mathf.Max(q[0].x, q[1].x, q[2].x, q[3].x), Mathf.Max(q[0].z, q[1].z, q[2].z, q[3].z)) };
                bool hit = false;
                if (flat)
                    foreach (Bounds hole in holes)
                    {
                        if (y < hole.min.y || y > hole.max.y) continue;
                        Rect open = Rect.MinMaxRect(hole.min.x, hole.min.z, hole.max.x, hole.max.z);
                        var next = new List<Rect>();
                        foreach (Rect part in parts) { if (part.Overlaps(open)) hit = true; next.AddRange(HouseTiles.Subtract(part, open)); }
                        parts = next;
                    }
                if (!hit) { quads.Add(q); continue; }
                cut++;
                foreach (Rect part in parts) if (part.width >= 0.05f && part.height >= 0.05f) quads.Add(Flat(part, y));
            }

            var verts = new List<Vector3>(); var tris = new List<int>();
            foreach (Vector3[] q in quads)
            {
                int i = verts.Count;
                foreach (Vector3 p in q) verts.Add(roofs.InverseTransformPoint(p));
                tris.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
            }
            var mesh = new UnityEngine.Mesh { name = "HouseShell_RoofsSolid", indexFormat = verts.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertices(verts); mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            mc.sharedMesh = Saved(mesh, "RoofsSolid");
            EditorUtility.SetDirty(mc);
            b.AppendLine($"{Tag} roofs: solid ({quads.Count} tiles; drawn {v.Length / 4}), {cut} of them cut round the way(s) down; the picture is not cut.");
            return b.ToString();
        }

        /// <summary>The openings (D-0390): round each Ways Down box, Drop Reach wide, but only under the floor of the room
        /// it is cut in (that room's floor tiles at the drop's height, the box round them: a gap between two pieces is part
        /// of the floor), from the box's top down Drop Depth under it. Never under the open sky: no floor of that room
        /// round it, no opening.</summary>
        private static List<Bounds> DropHoles(Scene scene, HouseShellSettings s, HouseTiles tiles, StringBuilder b, List<Bounds> unders = null)
        {
            var holes = new List<Bounds>();
            if (s.waysDown == null) return holes;
            foreach (HouseShellSettings.WayDown way in s.waysDown)
            {
                if (way == null || string.IsNullOrEmpty(way.box)) continue;
                string path = way.box, room = way.room;
                Transform t = Objectives.Resolve(scene, path);
                BoxCollider box = t != null ? t.GetComponent<BoxCollider>() : null;
                if (box == null) { b.AppendLine($"{Tag} way down NOT opened: no box collider on \"{path}\"."); continue; }
                Bounds drop = WorldBox(box);
                Rect foot = Rect.MinMaxRect(drop.min.x, drop.min.z, drop.max.x, drop.max.z);
                bool any = false; Rect floor = default;
                foreach (HouseTiles.Tile u in tiles.upper)
                {
                    if (u.room != room || u.top < drop.center.y || u.bottom > drop.max.y + 8f) continue;   // that room's floor at the drop's height
                    floor = any ? Rect.MinMaxRect(Mathf.Min(floor.xMin, u.rect.xMin), Mathf.Min(floor.yMin, u.rect.yMin), Mathf.Max(floor.xMax, u.rect.xMax), Mathf.Max(floor.yMax, u.rect.yMax)) : u.rect;
                    any = true;
                }
                if (!any || !floor.Overlaps(foot)) { b.AppendLine($"{Tag} way down NOT opened: \"{path}\" is not cut in the floor of \"{room}\" (its box: {drop.min} to {drop.max}{(any ? $"; that floor: x {floor.xMin:F1}..{floor.xMax:F1}, z {floor.yMin:F1}..{floor.yMax:F1}" : "; no floor tile of that room at its height")})."); continue; }
                float reach = Mathf.Max(0f, s.dropReach);
                float x0 = Mathf.Max(drop.min.x - reach, floor.xMin), x1 = Mathf.Min(drop.max.x + reach, floor.xMax);
                float z0 = Mathf.Max(drop.min.z - reach, floor.yMin), z1 = Mathf.Min(drop.max.z + reach, floor.yMax);
                if (x1 <= x0 || z1 <= z0) { b.AppendLine($"{Tag} way down NOT opened: \"{path}\" lies outside {room}'s floor."); continue; }
                float low = drop.min.y - Mathf.Max(0f, s.dropDepth);
                var hole = new Bounds();
                hole.SetMinMax(new Vector3(x0, low, z0), new Vector3(x1, drop.max.y, z1));
                holes.Add(hole);
                // and under the whole of the drop's own box, a body's width round it: where it reaches past the room's floor (the hallway's doors run on under its north wall) it is still the way down
                var under = new Bounds();
                under.SetMinMax(new Vector3(drop.min.x - 1f, low, drop.min.z - 1f), new Vector3(drop.max.x + 1f, drop.max.y, drop.max.z + 1f));
                holes.Add(under);
                unders?.Add(under);
                b.AppendLine($"{Tag} way down (D-0390): under \"{path}\" ({room}'s floor) no roof is solid over x {x0:F1}..{x1:F1}, z {z0:F1}..{z1:F1}, nor under its own box (x {under.min.x:F1}..{under.max.x:F1}, z {under.min.z:F1}..{under.max.z:F1}), from y {hole.max.y:F1} down to {low:F1}.");
            }
            return holes;
        }

        /// <summary>A box collider's box in the world (the box round its eight corners).</summary>
        private static Bounds WorldBox(BoxCollider box)
        {
            Vector3 h = box.size * 0.5f;
            var all = new Bounds(box.transform.TransformPoint(box.center), Vector3.zero);
            for (int i = 0; i < 8; i++)
                all.Encapsulate(box.transform.TransformPoint(box.center + new Vector3((i & 1) == 0 ? -h.x : h.x, (i & 2) == 0 ? -h.y : h.y, (i & 4) == 0 ? -h.z : h.z)));
            return all;
        }

        // ------------------------------------------------------------------ what of the walls is solid

        private const string WallsSolidName = "Walls Solid (D-0419)";
        private const float Seam = 0.05f;

        /// <summary>D-0419: gives the shell's brick walls, as they stand in the scene, their boxes again (the shell itself is
        /// not rebuilt). Marked changed, not saved.</summary>
        public static string LandSolidWalls(Scene scene)
        {
            HouseShellSettings s = Settings();
            Transform house = Objectives.Resolve(scene, s.houseRoot);
            if (house == null) return $"{Tag} walls NOT made solid: no {s.houseRoot}.";
            string report = SolidWalls(scene, s, house, HouseTiles.Read(house, s), new Clearing(scene, s));
            EditorSceneManager.MarkSceneDirty(scene);
            return report;
        }

        /// <summary>A box behind every face of the Skirts part (the skirts, the bare walls' brick and the covers' sides):
        /// its front on the brick, Wall Thickness deep into the house, less whatever would reach into a Kept Clear box (the
        /// Stairway Run's tunnel runs inside the covers), and none across a way down (D-0390's drop box, a body's width
        /// round it: the hallway trapdoor's drop runs under the edge of the hallway's floor, where a skirt stands; the brick
        /// is still drawn there, as the roofs are). One-sided faces are paper to a fast body; a box is not. Walls Solid
        /// off: no boxes.</summary>
        private static string SolidWalls(Scene scene, HouseShellSettings s, Transform house, HouseTiles tiles, Clearing clear)
        {
            Transform shell = house.Find(RootName);
            if (shell == null) return $"{Tag} walls NOT made solid: no {RootName}.\n";
            Transform old = shell.Find(WallsSolidName);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            if (!s.wallsSolid) return $"{Tag} walls: drawn only (Walls Solid is off).\n";
            Transform skirts = shell.Find("Skirts");
            MeshFilter mf = skirts != null ? skirts.GetComponent<MeshFilter>() : null;
            if (mf == null || mf.sharedMesh == null) return $"{Tag} walls NOT made solid: no {RootName}/Skirts mesh.\n";
            Vector3[] v = mf.sharedMesh.vertices;
            if (v.Length % 4 != 0) return $"{Tag} walls NOT made solid: the Skirts mesh is not this builder's four-corner faces ({v.Length} corners). Run Land House Shell first.\n";

            var holder = new GameObject(WallsSolidName);
            holder.transform.SetParent(shell, false);
            holder.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);   // boxes are laid in world numbers
            Vector3 ls = shell.lossyScale;
            holder.transform.localScale = new Vector3(1f / ls.x, 1f / ls.y, 1f / ls.z);
            holder.isStatic = true;
            float deep = Mathf.Max(0.1f, s.wallThickness);
            int made = 0, thinned = 0, skipped = 0, opened = 0;
            var notes = new StringBuilder();
            var drops = new List<Bounds>();
            DropHoles(scene, s, tiles, notes, drops);
            for (int i = 0; i < v.Length; i += 4)
            {
                Vector3 a = skirts.TransformPoint(v[i]), b1 = skirts.TransformPoint(v[i + 1]), c = skirts.TransformPoint(v[i + 2]), d = skirts.TransformPoint(v[i + 3]);
                Vector3 n = Vector3.Cross(b1 - a, c - a).normalized;   // the face's front: outward (Facing laid it so)
                if (Mathf.Abs(n.y) > 0.1f) { skipped++; continue; }
                bool acrossX = Mathf.Abs(n.x) >= Mathf.Abs(n.z);       // the wall's plane is an x (else a z)
                float sign = acrossX ? Mathf.Sign(n.x) : Mathf.Sign(n.z);
                Vector3 lo = Vector3.Min(Vector3.Min(a, b1), Vector3.Min(c, d)), hi = Vector3.Max(Vector3.Max(a, b1), Vector3.Max(c, d));
                float plane = acrossX ? a.x : a.z;
                float t = deep;
                foreach (Bounds keep in clear.All)
                {
                    // only a box the slab would reach into: overlapping the face along the wall and in height
                    bool along = acrossX ? (hi.z > keep.min.z && lo.z < keep.max.z) : (hi.x > keep.min.x && lo.x < keep.max.x);
                    if (!along || hi.y <= keep.min.y || lo.y >= keep.max.y) continue;
                    float near = sign > 0f ? plane - (acrossX ? keep.max.x : keep.max.z) : (acrossX ? keep.min.x : keep.min.z) - plane;
                    if (near < -0.01f) continue;   // the box stands outside the face, not behind it
                    if (near < t) { t = Mathf.Max(0.05f, near); thinned++; }
                }
                float back = plane - sign * t;
                Vector3 min = lo, max = hi;
                // neighbouring pieces meet edge to edge: run each a hair on along the wall so no seam lies open
                if (acrossX) { min.z -= Seam; max.z += Seam; } else { min.x -= Seam; max.x += Seam; }
                if (acrossX) { min.x = Mathf.Min(plane, back); max.x = Mathf.Max(plane, back); }
                else { min.z = Mathf.Min(plane, back); max.z = Mathf.Max(plane, back); }
                // less every way down it crosses, along the wall (the drop runs the wall's whole height between the floors)
                var spans = new List<Vector2> { acrossX ? new Vector2(min.z, max.z) : new Vector2(min.x, max.x) };
                foreach (Bounds drop in drops)
                {
                    var whole = new Bounds(); whole.SetMinMax(min, max);
                    if (!whole.Intersects(drop)) continue;
                    float d0 = acrossX ? drop.min.z : drop.min.x, d1 = acrossX ? drop.max.z : drop.max.x;
                    var next = new List<Vector2>();
                    foreach (Vector2 sp in spans)
                    {
                        if (sp.y <= d0 || sp.x >= d1) { next.Add(sp); continue; }
                        if (sp.x < d0) next.Add(new Vector2(sp.x, d0));
                        if (sp.y > d1) next.Add(new Vector2(d1, sp.y));
                    }
                    spans = next;
                    opened++;
                }
                foreach (Vector2 sp in spans)
                {
                    if (sp.y - sp.x < 0.05f) continue;
                    Vector3 bmin = min, bmax = max;
                    if (acrossX) { bmin.z = sp.x; bmax.z = sp.y; } else { bmin.x = sp.x; bmax.x = sp.y; }
                    var box = holder.AddComponent<BoxCollider>();
                    box.center = (bmin + bmax) * 0.5f;
                    box.size = bmax - bmin;
                    made++;
                }
            }
            EditorUtility.SetDirty(holder);
            return $"{Tag} walls (D-0419): solid, {made} box(es) {deep:F1} deep behind the brick ({v.Length / 4} faces){(thinned > 0 ? $", {thinned} thinned to stay out of what is kept clear" : "")}{(skipped > 0 ? $", {skipped} not upright (skipped)" : "")}{(opened > 0 ? $", {opened} opened across a way down (D-0390's drop)" : "")}.\n";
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
            public IReadOnlyList<Bounds> All => _boxes;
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
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = Saved(mesh, name);
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = material;
            mr.shadowCastingMode = ShadowCastingMode.TwoSided;   // one-sided faces still cast whole shadows
        }

        /// <summary>The mesh as the asset Data/House/HouseShell_(name): made the first time, written over after (the
        /// scene keeps pointing at the same file).</summary>
        private static UnityEngine.Mesh Saved(UnityEngine.Mesh mesh, string name)
        {
            string path = $"{MaterialFolder}/HouseShell_{name}.asset";
            Directory.CreateDirectory(MaterialFolder);
            var saved = AssetDatabase.LoadAssetAtPath<UnityEngine.Mesh>(path);
            if (saved == null) AssetDatabase.CreateAsset(mesh, path);
            else { saved.Clear(); EditorUtility.CopySerialized(mesh, saved); }
            AssetDatabase.SaveAssets();
            return AssetDatabase.LoadAssetAtPath<UnityEngine.Mesh>(path);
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
