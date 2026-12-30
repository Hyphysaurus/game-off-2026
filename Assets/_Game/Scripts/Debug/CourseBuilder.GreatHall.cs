#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Mesh = UnityEngine.Mesh;

namespace ShiftJam
{
    /// <summary>D-0638, step 2 of the house as a city: the great hall. The floor between the front hall and the games room is opened, wide stairs go up from the front
    /// door, a gallery runs round the opening, the toy road crosses it as a bridge, and an opening in the bedroom's wall lets one look (and later walk) from the bed
    /// to the raceway. The games that stood there get new homes. Numbers: GreatHallLayout. Everything new is under the scene's root "House Great Hall", but for the
    /// cut ceiling, which the house shell reads where the ceilings hang. What it replaces is switched off, not deleted. It can be run again, and has to be after
    /// Upstairs, Stairs or the stair road were landed again.</summary>
    public static partial class CourseBuilder
    {
        internal const string GreatHallRoot = "House Great Hall";

        [MenuItem("Shift Jam/House/Great Hall: Land (D-0638)")] public static void LandGreatHallMenu() => Debug.Log(LandGreatHall());

        public static string LandGreatHall()
        {
            var l = new MiniGameLanding("GreatHall"); if (!l.Open(GreatHallRoot)) return l.Log.ToString();
            var s = AssetDatabase.LoadAssetAtPath<GreatHallLayout>(GreatHallLayout.Path);
            if (s == null) { s = ScriptableObject.CreateInstance<GreatHallLayout>(); AssetDatabase.CreateAsset(s, GreatHallLayout.Path); }
            Log.Clear(); DownMats.Load(); var maker = new GreatHallMaker(l, s); maker.Make();
            if (l.Ok) { maker.ThroughTheBrick(); l.Say(HouseShellBuilder.Land(l.Scene)); }   // last: the brick and the roofs are read from the tiles as they stand now
            if (l.Ok) maker.Walk();   // after that: a roof of the shell lies over the ceiling, and until then it is still whole
            foreach (string line in Log.ToString().Split('\n').Where(x => x.Contains("MISSING"))) l.Fail(line.Trim());
            if (l.Ok) { EditorSceneManager.MarkSceneDirty(l.Scene); EditorSceneManager.SaveScene(l.Scene); l.Say(GameHomesLander.KeepAll()); AssetDatabase.SaveAssets(); if (l.Scene.isDirty) EditorSceneManager.SaveScene(l.Scene); }
            return l.Log + (l.Ok ? "[GreatHall] LANDED and saved." : "[GreatHall] FAILED, the scene was not saved.");
        }

        private sealed class GreatHallMaker
        {
            private const string Down = "Environment/Zones/Downstairs", CeilingName = "Ceiling Great Hall", GamesRoom = "Games Room";
            private readonly MiniGameLanding l; private readonly GreatHallLayout s; private readonly Transform root;
            private Transform down, up; private Rect stairs, road; private Material trim, paint, wood; private Carpentry boards;

            internal GreatHallMaker(MiniGameLanding landing, GreatHallLayout layout) { l = landing; s = layout; root = l.Root; }

            private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
            private static Rect R(Vector4 v) => Rect.MinMaxRect(v.x, v.y, v.z, v.w);
            private static bool Within(float a, float min, float max) => a > min && a < max;

            internal void Make()
            {
                down = Objectives.Resolve(l.Scene, Down); up = Objectives.Resolve(l.Scene, UpstairsRoot); stairs = R(s.overStairs); road = R(s.overRoad); trim = DownMats.Trim; paint = DownMats.Paint; wood = DownMats.Stair;
                if (down == null || up == null) { l.Fail("the ground floor or the upstairs is missing"); return; }
                boards = new Carpentry(Child(root, "Boards"), "GreatHall");
                foreach (string path in s.off) { Transform t = Objectives.Resolve(l.Scene, path); if (l.Check(t != null, "out of the way: " + path)) t.gameObject.SetActive(false); }
                if (l.Ok) Openings(); if (l.Ok) Stairs(); if (l.Ok) Gallery(); if (l.Ok) Bridge(); if (l.Ok) LongView(); if (l.Ok) Light(); if (l.Ok) Moves(); if (l.Ok) boards.Lay();
            }

            // ---------- the opening between the floors ----------

            /// <summary>What is left of a flat tile round the holes: its own mesh clipped, so the boards and the plaster run on.</summary>
            private int CutTile(GameObject tile, Transform on, string name, params Rect[] holes)
            {
                Bounds b = B(tile); var xs = new List<float> { b.min.x, b.max.x }; var zs = new List<float> { b.min.z, b.max.z }; foreach (Rect h in holes) { xs.Add(h.xMin); xs.Add(h.xMax); zs.Add(h.yMin); zs.Add(h.yMax); }
                xs = xs.Where(x => x >= b.min.x - 0.01f && x <= b.max.x + 0.01f).Distinct().OrderBy(x => x).ToList(); zs = zs.Where(z => z >= b.min.z - 0.01f && z <= b.max.z + 0.01f).Distinct().OrderBy(z => z).ToList(); int made = 0;
                for (int i = 0; i + 1 < xs.Count; i++) for (int k = 0, m; k + 1 < zs.Count; k = m)
                {
                    m = k + 1; float x = (xs[i] + xs[i + 1]) * 0.5f; bool Hole(int c) => holes.Any(h => h.Contains(new Vector2(x, (zs[c] + zs[c + 1]) * 0.5f))); if (Hole(k)) continue; while (m + 1 < zs.Count && !Hole(m)) m++;   // one piece as long as it goes
                    if (xs[i + 1] - xs[i] < 0.1f || zs[m] - zs[k] < 0.1f) continue;
                    var keep = new Bounds(); keep.SetMinMax(V(xs[i], b.min.y - 1f, zs[k]), V(xs[i + 1], b.max.y + 1f, zs[m]));
                    foreach (MeshFilter f in tile.GetComponentsInChildren<MeshFilter>())
                    {
                        if (f.sharedMesh == null || !f.TryGetComponent(out MeshRenderer look)) continue; Mesh left = Clipped(f.sharedMesh, f.transform.localToWorldMatrix, keep, b, $"GreatHall_{name}_{Mathf.RoundToInt(b.center.x)}_{Mathf.RoundToInt(b.center.z)}_{++made}"); if (left == null) continue;
                        var g = new GameObject(name) { isStatic = tile.isStatic, layer = tile.layer }; g.transform.SetParent(on, false); g.AddComponent<MeshFilter>().sharedMesh = left; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterials = look.sharedMaterials; r.shadowCastingMode = look.shadowCastingMode; g.AddComponent<MeshCollider>().sharedMesh = left;
                    }
                }
                tile.SetActive(false); return made;
            }

            private void Openings()
            {
                Transform shell = down.Find("Shell"); foreach (Transform old in shell.Cast<Transform>().Where(t => t.name == CeilingName).ToList()) Object.DestroyImmediate(old.gameObject);
                Rect cove = Rect.MinMaxRect(s.coveFrom, stairs.yMin, stairs.xMax, stairs.yMax); bool Over(Bounds b, Rect r) => b.max.x > r.xMin + 0.01f && b.min.x < r.xMax - 0.01f && b.max.z > r.yMin + 0.01f && b.min.z < r.yMax - 0.01f;
                List<GameObject> below = shell.Cast<Transform>().Where(t => t.name.StartsWith("Ceiling_")).Select(t => t.name).Distinct().ToList().SelectMany(n => Standing(shell, n, b => Over(b, cove) || Over(b, road))).ToList();
                List<GameObject> above = Standing(up.Find("Floors"), "Floor_01", b => Mathf.Abs(b.center.y) < 1f && (Over(b, stairs) || Over(b, road)));
                if (!l.Check(below.Count == 6 && above.Count == 4, $"{above.Count} floor tiles and {below.Count} ceiling tiles are cut round the opening")) return;
                Transform floors = Child(root, "Floors"); foreach (GameObject g in above) CutTile(g, floors, "Floor", stairs, road); foreach (GameObject g in below) CutTile(g, shell, CeilingName, cove, road);

                // the thickness of the floor, seen all round; where the toy road goes in, a mouth is left
                Transform rim = Child(root, "Rim"); float low = s.ceiling, top = -0.02f; const float T = 1f;
                void Edge(string name, float x0, float x1, float z0, float z1, float y0 = float.NaN, float y1 = float.NaN) => Carpentry.Slab(rim, name, V(x0, float.IsNaN(y0) ? low : y0, z0), V(x1, float.IsNaN(y1) ? top : y1, z1), trim);
                Edge("North", stairs.xMin, stairs.xMax + T, stairs.yMax, stairs.yMax + T); Edge("South", stairs.xMin, road.xMin, stairs.yMin - T, stairs.yMin); Edge("South of the road", road.xMin - T, road.xMax + T, road.yMin - T, road.yMin); Edge("East", stairs.xMax, stairs.xMax + T, stairs.yMin, stairs.yMax);
                foreach (float x in new[] { road.xMin - T, road.xMax }) { Edge("Mouth", x, x + T, road.yMin, s.road.x); Edge("Mouth", x, x + T, s.road.y, road.yMax); Edge("Mouth", x, x + T, s.road.x, s.road.y, s.roadHigh.y); Edge("Mouth", x, x + T, s.road.x, s.road.y, low, s.roadHigh.x); }
                // under the bedroom's floor: the ceiling lifted over the lower steps
                float lid = s.coveTop; Edge("Cove west", cove.xMin - T, cove.xMin, cove.yMin - T, cove.yMax + T, low, lid + T); Edge("Cove north", cove.xMin, stairs.xMin, cove.yMax, cove.yMax + T, low, lid + T); Edge("Cove south", cove.xMin, stairs.xMin, cove.yMin - T, cove.yMin, low, lid + T);
                Carpentry.Slab(rim, "Cove", V(cove.xMin, lid, cove.yMin), V(stairs.xMin, lid + T, cove.yMax), paint); Edge("Under the west wall", stairs.xMin - T, stairs.xMin, stairs.yMin, stairs.yMax, lid, 0f);
                // a moulding round the opening, on the hall's side of the edge
                foreach (var (a, c) in new[] { (V(stairs.xMin, low, stairs.yMax), V(stairs.xMax, low, stairs.yMax)), (V(stairs.xMin, low, stairs.yMin), V(road.xMin, low, stairs.yMin)), (V(road.xMin, low, road.yMin), V(road.xMax, low, road.yMin)) }) boards.Beam(wood, a, c, 2.4f, 2.4f);
            }

            /// <summary>The shell hangs brick under the bedroom's east edge, between the floors: none where the stairs go up under it.</summary>
            internal void ThroughTheBrick()
            {
                var shell = AssetDatabase.LoadAssetAtPath<HouseShellSettings>(HouseShellSettings.AssetPath); if (!l.Check(shell != null, "the house shell's settings")) return;
                var way = new Bounds(); way.SetMinMax(V(s.coveFrom, s.ceiling - 1f, stairs.yMin), V(stairs.xMin, 0.5f, stairs.yMax));
                if (shell.openings.Any(o => (o.center - way.center).sqrMagnitude < 0.01f && (o.size - way.size).sqrMagnitude < 0.01f)) return; shell.openings = shell.openings.Append(way).ToArray(); EditorUtility.SetDirty(shell);
            }

            // ---------- the stairs ----------

            private void Stairs()
            {
                Transform on = Child(root, "Stairs"); float floor = down.Find("Shell") != null ? DownFloor : 0f, z0 = stairs.yMin, z1 = stairs.yMax; Material runner = Coloured("Hall_Runner", s.runnerColour);
                for (int i = 0; i < s.steps; i++)
                {
                    float x0 = s.stairsFrom + i * s.run, x1 = x0 + s.run, top = floor + s.rise * (i + 1), under = top - s.hang; bool solid = under - floor < s.bodyRoom; int first = on.childCount;
                    Carpentry.Slab(on, "Step", V(x0, solid ? floor : under, z0 + 1f), V(x1, top - 1.6f, z1 - 1f), trim); Carpentry.Slab(on, "Tread", V(x0 - 1f, top - 1.6f, z0), V(x1, top, z1), wood);
                    boards.Box(runner, V(x0 - 1.12f, top - 1.7f, s.runner.x), V(x1, top + 0.12f, s.runner.y)); boards.Box(runner, V(x0 - 0.12f, top - s.rise, s.runner.x), V(x0 + 0.1f, top - 1.6f, s.runner.y));
                    for (int c = first; c < on.childCount; c++) on.GetChild(c).gameObject.AddComponent<MapPiece>().Show = MapPiece.Showing.Whole;
                }
                float up0 = floor + s.rise, head = s.stairsFrom + s.run * (s.steps - 1); l.Check(Mathf.Abs(floor + s.rise * s.steps) < 0.01f && Mathf.Abs(head + s.run - stairs.xMax) < 0.01f, $"{s.steps} steps end level with the gallery at x {head + s.run:F0}");
                foreach (float z in new[] { s.railSouth, s.railNorth }) boards.Rail(V(s.stairsFrom + 1.4f, up0, z), V(head + 1.4f, 0f, z)); boards.Rail(V(head + 1.4f, 0f, s.railSouth), V(stairs.xMax + 2f, 0f, s.railSouth), false, true);   // on along the last step, where the road lies below; on the other side the gallery's railing does that
                Clad(floor);
            }

            /// <summary>The flight closed at its sides and from below, as the old stairs are: a straight white string over the ends of the steps, boards
            /// under it down to the floor, a plastered slope underneath, and a wall where a life-size head would no longer fit.</summary>
            private void Clad(float floor)
            {
                float x0 = s.stairsFrom, x1 = stairs.xMax, slope = s.rise / s.run, deep = s.hang + s.rise, end = x0 + (s.bodyRoom - s.rise + deep) / slope; Transform on = Child(root, "Under the stairs");
                float Nose(float x) => floor + s.rise + (x - x0) * slope; float low = x0 + (deep - s.rise) / slope;   // the line over the steps' front edges; where the string's lower edge leaves the floor
                foreach (var (z, face) in new[] { (stairs.yMin, Vector3.back), (stairs.yMax, Vector3.forward) })
                {
                    float at = z - face.z * 0.3f, boardsAt = z - face.z * 0.85f;
                    boards.Face(trim, face, V(x0, floor, at), V(low, floor, at), V(x1, Nose(x1) - deep, at), V(x1, Nose(x1) - s.rise, at)); boards.Face(trim, Vector3.down, V(low, floor, at), V(x1, Nose(x1) - deep, at), V(x1, Nose(x1) - deep, boardsAt), V(low, floor, boardsAt));
                    boards.Face(wood, face, V(low, floor, boardsAt), V(end, floor, boardsAt), V(end, Nose(end) - deep, boardsAt));
                }
                Carpentry.Slab(on, "End", V(end - 1.2f, floor, stairs.yMin + 1f), V(end, Nose(end) - deep, stairs.yMax - 1f), wood);
                boards.Face(paint, Vector3.down, V(end, Nose(end) - deep, stairs.yMin + 0.3f), V(x1, Nose(x1) - deep, stairs.yMin + 0.3f), V(x1, Nose(x1) - deep, stairs.yMax - 0.3f), V(end, Nose(end) - deep, stairs.yMax - 0.3f));
            }

            private static Material Coloured(string name, Color c)
            {
                string at = "Assets/_Game/Data/House/" + name + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(at); if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name }; AssetDatabase.CreateAsset(m, at); }
                m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", 0.1f); EditorUtility.SetDirty(m); return m;
            }

            private void Gallery() { foreach (GreatHallLayout.Side r in s.rails) boards.Rail(V(r.from.x, 0f, r.from.y), V(r.to.x, 0f, r.to.y), r.postFrom, r.postTo); }

            // ---------- the toy road, a bridge now ----------

            private void Bridge()
            {
                Transform shell = down.Find("StairwayRun (D-0265)/TunnelShell"), features = Objectives.Resolve(l.Scene, "World Pass (D-0307)/Stairway (D-0311)/Tunnel features"); if (!l.Check(shell != null && features != null, "the toy road's tunnel")) return;
                bool Here(Bounds b) => b.max.x > road.xMin + 0.5f && b.min.x < road.xMax - 0.5f && b.size.x > 1f && b.min.z > road.yMin && b.max.z < road.yMax; Transform on = Child(root, "Toy bridge"); float from = float.MaxValue, to = float.MinValue; Material dark = null; int off = 0;
                foreach (string name in new[] { "Wall", "Roof" }) foreach (GameObject g in Standing(shell, name, Here)) { Bounds b = B(g); from = Mathf.Min(from, b.min.x); to = Mathf.Max(to, b.max.x); dark = g.GetComponent<Renderer>().sharedMaterial; g.SetActive(false); off++; }
                if (!l.Check(off == 9, $"{off} pieces of the tunnel round the bridge are taken away, x {from:F0}..{to:F0}")) return;
                // what went too far is put back, on both sides
                foreach (var (a, b) in new[] { (from, road.xMin), (road.xMax, to) }) if (b - a > 0.05f)
                { Carpentry.Slab(on, "Wall", V(a, s.roadHigh.x, s.road.x), V(b, s.roadHigh.y, s.road.x + 1f), dark); Carpentry.Slab(on, "Wall", V(a, s.roadHigh.x, s.road.y - 1f), V(b, s.roadHigh.y, s.road.y), dark); Carpentry.Slab(on, "Roof", V(a, s.roadHigh.y - 1f, s.road.x), V(b, s.roadHigh.y, s.road.y), dark); }
                Material red = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Data/House/Road_Red.mat"); if (!l.Check(red != null, "the road's red")) return;
                Carpentry.Slab(on, "Beam", V(road.xMin, s.ceiling, s.road.x), V(road.xMax, s.roadHigh.x, s.road.y), wood); foreach (float z in new[] { s.road.x, s.road.y - 1f }) { Carpentry.Slab(on, "Side", V(road.xMin, s.ceiling + 0.5f, z), V(road.xMax, s.parapet, z + 1f), red); boards.Box(trim, V(road.xMin, s.parapet, z - 0.2f), V(road.xMax, s.parapet + 0.5f, z + 1.2f)); Railing(on, z + 0.5f); }
                int panes = 0; foreach (GameObject g in Standing(features, "Window", b => Within(b.center.x, road.xMin, road.xMax))) { g.SetActive(false); panes++; } l.Say($"{panes} painted windows of the tunnel hung in the air on the bridge and are off");
            }

            /// <summary>A toy's railing along the bridge: thin, so the hall is seen from the road; solid, and passed by the camera's rays.</summary>
            private void Railing(Transform on, float z)
            {
                const float Post = 0.3f; int n = Mathf.RoundToInt((road.xMax - road.xMin) / 6f); for (int i = 0; i <= n; i++) { float x = Mathf.Lerp(road.xMin + Post, road.xMax - Post, i / (float)n); boards.Box(trim, V(x - Post, s.parapet + 0.5f, z - Post), V(x + Post, s.guard, z + Post)); }
                foreach (float y in new[] { Mathf.Lerp(s.parapet, s.guard, 0.55f), s.guard }) boards.Box(wood, V(road.xMin, y - 0.25f, z - 0.35f), V(road.xMax, y + 0.25f, z + 0.35f));
                var block = new GameObject("Railing solid") { layer = 2 }; block.transform.SetParent(on, false); block.transform.position = V((road.xMin + road.xMax) * 0.5f, (s.parapet + s.guard) * 0.5f, z); block.AddComponent<BoxCollider>().size = V(road.xMax - road.xMin, s.guard - s.parapet + 0.5f, 1f);
            }

            // ---------- the long view ----------

            private void LongView()
            {
                Transform room = Objectives.Resolve(l.Scene, "Environment/Zones/R1_Bedroom/Furniture"), shell = up.Find("Shell"), dress = up.Find("Dressing"); Vector2 gap = s.view; float high = s.viewHigh; bool Cross(Bounds b) => b.min.z < gap.x && b.max.z >= gap.y - 0.01f || Within(b.center.z, gap.x - 12f, gap.y + 12f);
                List<GameObject> inner = room.Cast<Transform>().Where(t => t.name.StartsWith("Wall_East_")).Select(t => t.name).Distinct().ToList().SelectMany(n => Standing(room, n, Cross)).ToList(), outer = Standing(shell, "Games W", Cross);
                if (!l.Check(inner.Count == 1 && outer.Count == 1, $"the opening goes through {inner.Count} wall piece of the bedroom and {outer.Count} of the hall")) return;
                float a = B(inner[0]).min.x, b2 = B(outer[0]).max.x; CutWall(root, inner[0], gap, high, false); CutWall(root, outer[0], gap, high, false);
                Transform on = Child(root, "Long view"); void Solid(string name, float x0, float x1, float y0, float y1, float z0, float z1, Material m) => Carpentry.Slab(on, name, V(x0, y0, z0), V(x1, y1, z1), m);
                Solid("Jamb", a, b2, 0f, high, gap.x - 0.5f, gap.x + 0.4f, paint); Solid("Jamb", a, b2, 0f, high, gap.y - 0.4f, gap.y + 0.5f, paint); Solid("Head", a, b2, high - 0.4f, high + 0.5f, gap.x, gap.y, paint); Solid("Sill", a, b2, -1f, 0.05f, gap.x, gap.y, wood);
                foreach (float x in new[] { a - 0.8f, b2 }) { Solid("Frame", x, x + 0.8f, 0f, high + 4f, gap.x - 4f, gap.x + 0.4f, trim); Solid("Frame", x, x + 0.8f, 0f, high + 4f, gap.y - 0.4f, gap.y + 4f, trim); Solid("Frame", x, x + 0.8f, high - 0.4f, high + 4f, gap.x + 0.4f, gap.y - 0.4f, trim); }
                // the skirting along that wall: none across the opening
                List<GameObject> foot = Standing(dress, "Trim", b => b.max.x < b2 + 3f && b.size.z > 10f && b.max.z < stairs.yMax + 45f); if (!l.Check(foot.Count > 0, "the skirting along the hall's west wall")) return; float z0 = foot.Min(g => B(g).min.z), z1 = foot.Max(g => B(g).max.z); foreach (GameObject g in foot) g.SetActive(false);
                foreach (var (p, q) in new[] { (z0, gap.x - 4f), (gap.y + 4f, stairs.yMin), (stairs.yMax, z1) }) Solid("Skirting", b2, b2 + 0.7f, 0f, 6f, p, q, trim);

                // the lattice: one sees through it at once, and when the time has come it slides into the wall
                float at = (a + b2) * 0.5f, wide = gap.y - gap.x; Transform gate = l.Child("Lattice", on, V((a + b2) * 0.5f, 0f, (gap.x + gap.y) * 0.5f), Quaternion.identity), screen = Child(gate, "Screen"); screen.position = V(at, 0f, gate.position.z);
                var feel = gate.gameObject.AddComponent<BoxCollider>(); feel.isTrigger = true; feel.center = Vector3.up * high * 0.5f; feel.size = V(56f, high, wide - 4f);
                var bars = new Carpentry(screen, "GreatHallLattice"); Vector3 low = screen.position + V(0f, 1f, -wide * 0.5f), end = screen.position + V(0f, high - 0.5f, wide * 0.5f);
                foreach (float z in new[] { low.z, end.z - 3f }) bars.Box(wood, V(at - 0.8f, low.y, z), V(at + 0.8f, end.y, z + 3f)); foreach (float y in new[] { low.y, 38f, end.y - 3f }) bars.Box(wood, V(at - 0.8f, y, low.z + 3f), V(at + 0.8f, y + 3f, end.z - 3f));
                for (float z = low.z + 9f; z < end.z - 5f; z += (wide - 6f) / 6f) bars.Box(trim, V(at - 0.4f, low.y + 3f, z - 0.5f), V(at + 0.4f, end.y - 3f, z + 0.5f)); for (float y = 14f; y < end.y - 5f; y += 12f) bars.Box(trim, V(at - 0.35f, y, low.z + 3f), V(at + 0.35f, y + 1f, end.z - 3f));
                bars.Box(paint, V(at - 0.2f, low.y + 3f, low.z + 3f), V(at + 0.2f, end.y - 3f, end.z - 3f));   // D-0652: a shut door, not a view
                bars.Lay(); foreach (MeshFilter f in screen.GetComponentsInChildren<MeshFilter>()) f.transform.position = Vector3.zero;   // its boards are in world places
                var block = l.Child("Block", gate, gate.position, Quaternion.identity).gameObject.AddComponent<BoxCollider>(); block.center = V((a + b2) * -0.5f + at, high * 0.5f, 0f); block.size = V(1.6f, high, wide);
                var opens = gate.gameObject.AddComponent<RoadGate>(); l.Set(opens, ("unseenRoom", s.viewRoom), ("unseenWords", s.viewWords), ("slide", screen), ("slideBy", Vector3.forward * wide), ("seconds", 1.8f), ("blocks", new Object[] { block }));
            }

            // ---------- light ----------

            private void Light()
            {
                Transform hangs = Child(root, "Chandelier"); GameObject Pack(string prefab, string name, Vector3 at, float yaw, Vector3 scale)
                {
                    string path = AssetDatabase.FindAssets(prefab + " t:Prefab").Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault(p => System.IO.Path.GetFileNameWithoutExtension(p) == prefab); if (!l.Check(path != null, "the pack's " + prefab)) return null;
                    var g = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path), hangs); g.name = name; g.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f)); g.transform.localScale = scale; GameHomesLander.Settle(g, true); return g;
                }
                // the hall's lamp hangs in the middle of the opening now, as a chandelier
                Transform lights = up.Find("Lights"), lamp = lights != null ? lights.Find("Games N") : null; if (!l.Check(lamp != null, "the hall's lamp")) return; Transform globe = lights.Cast<Transform>().Where(t => t.name == "Globe").OrderBy(t => (t.position - V(208f, 107f, 12f)).sqrMagnitude).First();
                GameObject c = Pack("TSP_Chandelier_02A", "Chandelier", s.chandelier, 0f, Vector3.one * s.chandelierScale); if (c == null) return; foreach (Collider k in c.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(k);
                Bounds cb = B(c); boards.Box(wood, V(s.chandelier.x - 0.5f, cb.max.y - 1f, s.chandelier.z - 0.5f), V(s.chandelier.x + 0.5f, 120f, s.chandelier.z + 0.5f)); lamp.position = V(s.chandelier.x, cb.min.y - 4f, s.chandelier.z); globe.gameObject.SetActive(false);
            }

            // ---------- what moves ----------

            private void Moves()
            {
                foreach (GreatHallLayout.Group g in s.groups)
                {
                    Transform anchor = Objectives.Resolve(l.Scene, g.anchor); if (!l.Check(anchor != null, "to move: " + g.anchor)) return; Quaternion turn = Quaternion.Euler(0f, g.turn, 0f); Vector3 from = V(g.from.x, 0f, g.from.y), to = V(g.to.x, 0f, g.to.y);
                    foreach (Transform t in new[] { anchor }.Concat(g.with.Select(p => Objectives.Resolve(l.Scene, p))))
                    {
                        if (!l.Check(t != null, $"what goes with {anchor.name}")) return; Vector3 now = t.GetComponentInChildren<Renderer>() != null ? B(t.gameObject).center : t.position; now.y = 0f; if ((now - to).sqrMagnitude < (now - from).sqrMagnitude) continue;   // it stands there already
                        t.SetPositionAndRotation(to + turn * (t.position - from), turn * t.rotation); EditorUtility.SetDirty(t);
                    }
                    Bounds b = B(anchor.gameObject); l.Check((V(b.center.x, 0f, b.center.z) - to).magnitude < 3f, $"{anchor.name} stands at x {b.min.x:F1}..{b.max.x:F1}, z {b.min.z:F1}..{b.max.z:F1}");
                }
                Transform door = Objectives.Resolve(l.Scene, s.hallDoor); if (!l.Check(door != null && door.TryGetComponent(out HouseDoor _), "the garage's door")) return; { (float angle, float over) = DoorSwing("garage"); l.Set(door.GetComponent<HouseDoor>(), ("openAngle", angle), ("overswing", over)); }
                Transform rug = up.Find("Dressing/Carpet_001"); if (!l.Check(rug != null, "the hall's rug")) return; { Bounds b = B(rug.gameObject); rug.position += V(s.carpet.x - b.center.x, 0f, s.carpet.z - b.center.z); }

                // the furniture of the games room: written down again by Game Homes at the end
                Transform room = Objectives.Resolve(l.Scene, GameHomesLander.RootName + "/" + GamesRoom); if (!l.Check(room != null, "the games' furniture")) return;
                foreach (Transform t in room.Cast<Transform>().Where(t => t.name == "Track").ToList()) Object.DestroyImmediate(t.gameObject);
                foreach (var named in s.furniture.GroupBy(f => f.name)) { List<Transform> have = room.Cast<Transform>().Where(t => t.name == named.Key).ToList(); foreach (GreatHallLayout.Furniture f in named) Put(room, f, f.which < have.Count ? have[f.which] : null); }
                string track = AssetDatabase.FindAssets("RoadLoop_02 t:Prefab").Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault(p => p.EndsWith("/RoadLoop_02.prefab")); if (!l.Check(track != null, "the ramp's track")) return; Vector3 way = Quaternion.Euler(0f, s.rampTurn, 0f) * Vector3.forward;
                for (int i = 1; i < s.ramp.Length; i++)
                {
                    Vector3 P(Vector2 p) => s.rampFrom + way * p.x + Vector3.up * p.y; Vector3 a = P(s.ramp[i - 1]), b = P(s.ramp[i]); var g = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(track), room); g.name = "Track";
                    g.transform.SetPositionAndRotation(b, Quaternion.LookRotation(b - a)); g.transform.localScale = V(s.rampSize.x, s.rampSize.y, ((b - a).magnitude + 0.6f) / 10f); GameHomesLander.Settle(g, true);
                }
                foreach (GreatHallLayout.Game g in s.games) { if (!l.Check(GameHomesLander.Find(g.game, out Transform game, out Component spot), "a new home for " + g.game)) return; GameHomesLander.Pose(game, spot, g.position, g.turn); GameHomesLander.Name(g.game, GamesRoom, g.what, g.player); }

                ThingHomes things = ThingHomes.Load(); foreach (GreatHallLayout.Thing t in s.things)
                {
                    Transform it = Objectives.Resolve(l.Scene, t.path); if (!l.Check(it != null, "moved: " + t.path)) return; it.position = t.position; EditorUtility.SetDirty(it); if (things == null) continue;
                    for (int i = 0; i < things.things.Length; i++) if (things.things[i].path == t.path) things.things[i].position = t.position; for (int i = 0; i < things.pieces.Length; i++) if ("House Things/" + things.pieces[i].room + "/" + things.pieces[i].name == t.path) things.pieces[i].position = t.position;
                }
                if (things != null) EditorUtility.SetDirty(things); Physics.SyncTransforms();
            }

            // ---------- does one get there ----------

            /// <summary>The player's own body, walked at life size over the stairs, round the gallery and through every way in; and a toy that tries to fall.</summary>
            internal void Walk()
            {
                Physics.SyncTransforms(); var walker = new HouseWalker(l); walker.Doors(false); Collider block = root.Find("Long view/Lattice/Block").GetComponent<Collider>(); block.enabled = false; Physics.SyncTransforms();
                float mid = (stairs.yMin + stairs.yMax) * 0.5f, foot = s.stairsFrom - 22f, head = stairs.xMax + 17f; Vector2 P(float x, float z) => new Vector2(x, z); Vector2 top = P(head, mid);
                walker.Life("up the middle of the stairs", V(foot, DownFloor, mid), P(foot + 8f, mid), top); walker.Life("up along the south railing", V(foot, DownFloor, s.railSouth + 13f), P(head, s.railSouth + 13f)); walker.Life("up along the north railing", V(foot, DownFloor, s.railNorth - 13f), P(head, s.railNorth - 13f)); walker.Life("down again", V(head, 0f, mid), P(foot, mid));
                walker.Life("from the stairs to the games along the north side and into the upstairs hall", V(head, 0f, mid), P(262f, 28f), P(208f, 38f), P(172f, 41f), P(208f, 40f), P(208f, 85f)); walker.Life("round the south side to the long view and into the bedroom", V(head, 0f, mid), P(262f, -80f), P(210f, -78f), P(160f, -82f), P(133f, -82f), P(60f, -72f));
                walker.Life("from the stairs into the playroom", V(head, 0f, mid), P(262f, -68f), P(300f, -68f)); walker.Life("through the upstairs hall to the bridge by the playroom's door", V(208f, 0f, 85f), P(300f, 108f), P(308f, 80f), P(330f, 78f)); walker.Life("from the garden stairs past the couch to the bedroom's door", V(312f, 0f, 135f), P(309f, 107f), P(250f, 107f), P(170f, 98f), P(147f, 97.5f));
                walker.Life("from the stairs into the living room", V(foot, DownFloor, mid), P(71f, -38f), P(90f, -47f), P(124f, -62f), P(124f, -115f), P(150f, -118f));
                int over = 0; for (float x = road.xMin + 4f; x < road.xMax; x += 12f) foreach (Vector3 way in new[] { Vector3.forward, Vector3.back }) if (walker.Falls(V(x, -25.9f, -40f), way, true)) over++; foreach (GreatHallLayout.Side r in s.rails) for (float k = 0.1f; k < 1f; k += 0.2f) { Vector2 p = Vector2.Lerp(r.from, r.to, k), c = P(208f, -15f) - p; Vector3 way = Mathf.Abs(r.from.x - r.to.x) < 1f ? V(Mathf.Sign(c.x), 0f, 0f) : V(0f, 0f, Mathf.Sign(c.y)); if (walker.Falls(V(p.x, 0.1f, p.y) - way * 4f, way, true)) over++; }
                l.Check(over == 0, $"a toy that runs and jumps at the bridge's sides and the gallery's railings goes over them {over} times"); walker.Doors(true); block.enabled = true; Physics.SyncTransforms();
            }

            private void Put(Transform room, GreatHallLayout.Furniture f, Transform have)
            {
                if (f.gone) { if (have != null) Object.DestroyImmediate(have.gameObject); return; }
                if (have == null)
                {
                    string path = string.IsNullOrEmpty(f.prefab) ? null : AssetDatabase.FindAssets(f.prefab + " t:Prefab").Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault(p => System.IO.Path.GetFileNameWithoutExtension(p) == f.prefab); if (!l.Check(path != null, $"{f.name}: in the room or in a pack")) return;
                    have = ((GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path), room)).transform; have.name = f.name; GameHomesLander.Settle(have.gameObject, true);
                }
                have.SetPositionAndRotation(f.position, Quaternion.Euler(f.turn)); if (f.scale != Vector3.zero) have.localScale = f.scale; EditorUtility.SetDirty(have);
            }
        }
    }
}
#endif
