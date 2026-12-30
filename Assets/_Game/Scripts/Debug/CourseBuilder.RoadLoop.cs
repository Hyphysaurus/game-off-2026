#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>D-0637, the first step of the house as a city: one road that comes back to where it began. Up the stair road, across the hallway's
    /// tall end, through the wall into the playroom and up on to the raceway; off it again to a lift that takes the car down to the kitchen, and along
    /// a taped road back to the start. Numbers: RoadLoopLayout. Everything new is under the scene's root "Road Loop", but for the walls and tiles that
    /// were cut: those stand beside the ones they replace, which are switched off, so the house's own readers still find them. The raceway's side is
    /// opened where the roads meet it, with a piece that shuts it again during a race. It can be run again.</summary>
    public static partial class CourseBuilder
    {
        internal const string RoadLoopRoot = "Road Loop";
        private const string RlRaceway = "Environment/Zones/R3_Playroom/Playroom Raceway", RlMeshes = "Assets/_Imports/Generated/RoadLoop", RlOpen = "_open_";

        [MenuItem("Shift Jam/House/Road Loop: Land (D-0637)")] public static void LandRoadLoopMenu() => Debug.Log(LandRoadLoop());

        public static string LandRoadLoop()
        {
            var l = new MiniGameLanding("RoadLoop"); if (!l.Open(RoadLoopRoot)) return l.Log.ToString();
            var s = AssetDatabase.LoadAssetAtPath<RoadLoopLayout>(RoadLoopLayout.Path);
            if (s == null) { s = ScriptableObject.CreateInstance<RoadLoopLayout>(); AssetDatabase.CreateAsset(s, RoadLoopLayout.Path); }
            Log.Clear(); DownMats.Load(); new RoadLoopMaker(l, s).Make();
            if (l.Ok) l.Say(HouseShellBuilder.Land(l.Scene));   // last: the brick and the roofs are read from the tiles as they stand now
            foreach (string line in Log.ToString().Split('\n').Where(x => x.Contains("MISSING"))) l.Fail(line.Trim());
            if (l.Ok) { EditorSceneManager.MarkSceneDirty(l.Scene); EditorSceneManager.SaveScene(l.Scene); AssetDatabase.SaveAssets(); }
            return l.Log + (l.Ok ? "[RoadLoop] LANDED and saved." : "[RoadLoop] FAILED, the scene was not saved.");
        }

        private sealed class RoadLoopMaker
        {
            private readonly MiniGameLanding l; private readonly RoadLoopLayout s; private readonly Transform root;
            private Transform hall, play, down, raceway, track; private RacePath path; private XwKit kit; private Mesh source; private Vector2 railUv; private Material red;

            internal RoadLoopMaker(MiniGameLanding landing, RoadLoopLayout layout) { l = landing; s = layout; root = l.Root; }

            internal void Make()
            {
                hall = Objectives.Resolve(l.Scene, "Environment/Zones/R2_FlatzoneHallway"); play = Objectives.Resolve(l.Scene, "Environment/Zones/R3_Playroom"); down = Objectives.Resolve(l.Scene, "Environment/Zones/Downstairs"); raceway = Objectives.Resolve(l.Scene, RlRaceway);
                track = raceway != null ? raceway.Find("Track") : null; path = raceway != null ? raceway.GetComponentInChildren<RacePath>() : null; kit = XwMakeKit();
                if (hall == null || play == null || down == null || track == null || path == null || kit == null) { l.Fail("a room, the raceway or the track piece is missing"); return; }
                source = kit.Straight.GetComponentInChildren<MeshFilter>().sharedMesh; railUv = TrackBender.RailUv(source); red = Painted("Road_Red", new Color(0.86f, 0.2f, 0.16f));
                if (!AssetDatabase.IsValidFolder(RlMeshes)) AssetDatabase.CreateFolder("Assets/_Imports/Generated", "RoadLoop");
                Toys(); if (!l.Ok) return;
                Arch(); if (!l.Ok) return;
                Shut(track);
                Ribbon up = Up(), off = Off(); if (!l.Ok) return;
                CarLift lift = Lift(); if (!l.Ok) return;
                Gates(up, off, lift); Tape(); if (!SignCarLift(lift, s)) l.Fail("no floor for the car lift's board");
            }

            // ---------- small helpers ----------

            private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

            private static Material Painted(string name, Color c)
            {
                string at = "Assets/_Game/Data/House/" + name + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(at); if (m != null) return m;
                m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name }; m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", 0.3f); AssetDatabase.CreateAsset(m, at); return m;
            }

            private static Mesh Keep(Mesh made, string name)
            {
                string at = RlMeshes + "/" + name + ".asset"; made.name = name; var have = AssetDatabase.LoadAssetAtPath<Mesh>(at);
                if (have == null) { AssetDatabase.CreateAsset(made, at); return made; }
                have.Clear(); EditorUtility.CopySerialized(made, have); have.name = name; EditorUtility.SetDirty(have); Object.DestroyImmediate(made); return have;
            }

            private GameObject Shape(string name, Transform on, Mesh mesh, Material look, bool solid = true)
            {
                var g = new GameObject(name); g.transform.SetParent(on, false); g.AddComponent<MeshFilter>().sharedMesh = mesh; g.AddComponent<MeshRenderer>().sharedMaterial = look; if (solid) g.AddComponent<MeshCollider>().sharedMesh = mesh; return g;
            }

            /// <summary>The one part of that name under <paramref name="on"/>, switched on again and without its earlier cut.</summary>
            private GameObject Whole(Transform on, string name, System.Func<Bounds, bool> here)
            {
                foreach (Transform cut in on.Cast<Transform>().Where(t => t.name == "Cut " + name).ToList()) Object.DestroyImmediate(cut.gameObject);
                List<GameObject> found = Standing(on, name, here); if (found.Count != 1) { l.Fail($"{found.Count} x {name} to cut, not one; under {on.name}: " + string.Join(", ", on.Cast<Transform>().Where(t => t.name == name).Select(t => B(t.gameObject).ToString()))); return null; }
                return found[0];
            }

            private void Toys()
            {
                foreach (RoadLoopLayout.Toy t in s.toys)
                {
                    Transform on = string.IsNullOrEmpty(t.under) ? play : Objectives.Resolve(l.Scene, t.under), toy = on == null ? null : on.Cast<Transform>().Where(x => x.name == t.name).OrderBy(x => Mathf.Min(Flat(x.position, t.from), Flat(x.position, t.to))).FirstOrDefault();
                    if (toy == null || Mathf.Min(Flat(toy.position, t.from), Flat(toy.position, t.to)) > 1.5f) { l.Fail($"no {t.name} at {t.from} or {t.to}"); continue; }
                    toy.position = V(t.to.x, toy.position.y, t.to.y);
                }
                Physics.SyncTransforms(); l.Say($"{s.toys.Length} things stand beside the road");
            }
            private static float Flat(Vector3 a, Vector2 b) => Vector2.Distance(new Vector2(a.x, a.z), b);

            // ---------- the way through the wall ----------

            private void Arch()
            {
                float z0 = s.archZ - s.archWide * 0.5f, z1 = s.archZ + s.archWide * 0.5f, high = s.archHigh; var gap = new Vector2(z0, z1); bool At(Bounds b) => b.min.z < z0 && b.max.z > z1;
                Transform westWing = l.All.FirstOrDefault(t => t != null && t.name == "Cut Wall_W" && t.parent != null && t.parent.name == "House West Wing" && Standing(t, "Wall_W part", At).Count == 1); if (westWing == null) { l.Fail("no wall of the west wing spans the opening"); return; }   // several walls there have been cut before and share the name
                GameObject shelf = Whole(hall, "TallShelf", At), wall = Whole(hall, "TallWallE", At), paper = Whole(westWing, "Wall_W part", At); if (!l.Ok) return;
                Bounds a = B(shelf), b = B(paper); float x0 = a.min.x, x1 = b.max.x;
                CutWall(hall, shelf, gap, high, false); CutWall(hall, wall, gap, high, false, 0f); CutWall(westWing, paper, gap, high, false);
                Transform on = Child(root, "Way through the wall"); Carpentry.Slab(on, "Sill", V(a.max.x, -1f, z0), V(x1, 0f, z1), DownMats.Stair);
                foreach (var (x, way) in new[] { (x0, -1f), (x1, 1f) })
                {
                    float p = x + way * 0.6f, q = x - way * 0.4f;
                    Carpentry.Slab(on, "Frame", V(p, 0f, z0 - 0.8f), V(q, high + 0.8f, z0 + 0.2f), DownMats.Trim); Carpentry.Slab(on, "Frame", V(p, 0f, z1 - 0.2f), V(q, high + 0.8f, z1 + 0.8f), DownMats.Trim); Carpentry.Slab(on, "Frame", V(p, high - 0.2f, z0 + 0.2f), V(q, high + 0.8f, z1 - 0.2f), DownMats.Trim);
                }
                PointLight("Lamp", on, V((x0 + x1) * 0.5f + 5f, high - 2f, s.archZ), 24f, 2.2f, new Color(1f, 0.82f, 0.55f));
                l.Say($"the way through the wall: x {x0:F1}..{x1:F1}, z {z0:F1}..{z1:F1}, {high:F1} high");
            }

            // ---------- the roads ----------

            /// <summary>A narrow road laid along any line: where it goes over the raceway it lies just under its surface, leaning with it.</summary>
            private sealed class Ribbon
            {
                public readonly List<Vector3> P = new List<Vector3>(); public readonly List<Quaternion> R = new List<Quaternion>(); public readonly List<float> S = new List<float>();
                public readonly List<bool> LeftIn = new List<bool>(), RightIn = new List<bool>(); public float[] Lap;   // the raceway's distance beside each point
                public float Length => S[S.Count - 1]; public GameObject Strip; public Transform On;
                public void At(float d, out Vector3 p, out Quaternion r) { int i = 0; while (i < S.Count - 2 && S[i + 1] < d) i++; float t = Mathf.InverseLerp(S[i], S[i + 1], d); p = Vector3.Lerp(P[i], P[i + 1], t); r = Quaternion.Slerp(R[i], R[i + 1], t); }
            }

            private static IEnumerable<Vector2> Bend(Vector2 a, Vector2 da, Vector2 b, Vector2 db, float pull, int n)
            {
                float k = Vector2.Distance(a, b) * pull;
                for (int i = 0; i <= n; i++) { float t = i / (float)n, t2 = t * t, t3 = t2 * t; yield return (2f * t3 - 3f * t2 + 1f) * a + (t3 - 2f * t2 + t) * k * da + (3f * t2 - 2f * t3) * b + (t3 - t2) * k * db; }
            }

            private static List<Vector2> Even(IEnumerable<Vector2> line, float step)
            {
                var p = line.ToList(); var o = new List<Vector2> { p[0] }; float over = 0f;
                for (int i = 1; i < p.Count; i++) { float d = Vector2.Distance(p[i - 1], p[i]); if (d < 1e-4f) continue; float at = step - over; while (at <= d) { o.Add(Vector2.Lerp(p[i - 1], p[i], at / d)); at += step; } over = d - (at - step); }
                if (Vector2.Distance(o[o.Count - 1], p[p.Count - 1]) > step * 0.3f) o.Add(p[p.Count - 1]); else o[o.Count - 1] = p[p.Count - 1]; return o;
            }

            private const float Under = 0.1f;   // the road's surface lies this far under the raceway's where both are
            private float RaceOuter => TrackBender.Widened(kit.Shape, RwWiden).OuterHalf * XwScale;

            private Vector2 Flat(float lap) { path.Sample(lap, out Vector3 p, out _, out _); return new Vector2(p.x, p.z); }

            /// <summary>How far to the right of the raceway's middle a spot lies, and the height of its surface there (leaning on past its edge).</summary>
            private float Beside(Vector2 at, float hint, out float right, out float y)
            {
                y = 10f; right = 0f; float d = hint;
                for (int i = 0; i < 4; i++) { d = path.Track(V(at.x, y, at.y), d, out _, out right, out float over); path.Sample(d, out _, out Vector3 up, out _); y -= over / up.y; }
                return d;
            }

            /// <summary>The road along <paramref name="line"/>: <paramref name="height"/> says how high it is where it is on its own; <paramref name="near"/> the lap's distance where it meets the raceway.</summary>
            private Ribbon Lay(string name, List<Vector2> line, System.Func<int, float> height, float near, Vector2 reach, float wallsFrom)
            {
                var r = new Ribbon { On = Child(root, name) }; float half = kit.Half, outer = RaceOuter; int n = line.Count; float steep = 0f, tight = 999f; r.Lap = new float[n];
                bool Meets(int i) => line[i].x > reach.x && line[i].x < reach.y; bool joinsLast = Vector2.Distance(line[n - 1], Flat(near)) < Vector2.Distance(line[0], Flat(near)); float lap = near;   // followed from where the two roads are one: the lap is only looked for close to the last spot
                for (int k = 0; k < n; k++) { int i = joinsLast ? n - 1 - k : k; if (Meets(i)) lap = Beside(line[i], lap, out _, out _); r.Lap[i] = lap; }
                for (int i = 0; i < n; i++)
                {
                    Vector2 f = (line[Mathf.Min(i + 1, n - 1)] - line[Mathf.Max(i - 1, 0)]).normalized, side = new Vector2(f.y, -f.x); float yl = height(i), yr = yl; bool li = false, ri = false;
                    if (Meets(i))
                    {
                        float a = Beside(line[i] - side * half, r.Lap[i], out float la, out float ya), b = Beside(line[i] + side * half, r.Lap[i], out float lb, out float yb); li = Mathf.Abs(la) < outer; ri = Mathf.Abs(lb) < outer;
                        float w = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.5f, 14f, Mathf.Min(Mathf.Abs(la), Mathf.Abs(lb)) - outer)); yl = Mathf.Lerp(yl, ya - Under, w); yr = Mathf.Lerp(yr, yb - Under, w);
                    }
                    r.P.Add(V(line[i].x, (yl + yr) * 0.5f, line[i].y)); r.LeftIn.Add(li); r.RightIn.Add(ri); r.S.Add(i == 0 ? 0f : r.S[i - 1] + Vector3.Distance(r.P[i - 1], r.P[i])); r.R.Add(Quaternion.LookRotation(V(side.x * 2f * half, yr - yl, side.y * 2f * half)));   // for now: its right
                }
                for (int i = 0; i < n; i++)
                {
                    Vector3 ahead = (r.P[Mathf.Min(i + 1, n - 1)] - r.P[Mathf.Max(i - 1, 0)]).normalized, right = r.R[i] * Vector3.forward; steep = Mathf.Max(steep, Mathf.Asin(Mathf.Abs(ahead.y)) * Mathf.Rad2Deg);
                    r.R[i] = Quaternion.LookRotation(ahead, Vector3.Cross(ahead, right)); if (i > 1 && i < n - 1) { float turn = Vector2.Angle(line[i] - line[i - 1], line[i + 1] - line[i]) * Mathf.Deg2Rad; if (turn > 1e-4f) tight = Mathf.Min(tight, Vector2.Distance(line[i], line[i + 1]) / turn); }
                }
                // pieces: a new one where a rail begins or ends, none longer than 24
                int from = 0, made = 0;
                for (int i = 1; i < n; i++)
                {
                    bool last = i == n - 1, other = !last && (r.LeftIn[i] != r.LeftIn[from] || r.RightIn[i] != r.RightIn[from]); if (!last && !other && r.S[i] - r.S[from] < 24f) continue;
                    if (r.S[i] - r.S[from] > 0.05f) Piece(r, name, made++, r.S[from], r.S[i], !r.LeftIn[from], !r.RightIn[from], r.S[from] >= wallsFrom); from = i;
                }
                l.Say($"{name}: {r.Length:F0} long in {made} pieces, steepest {steep:F1} degrees, tightest bend {tight:F0}"); l.Check(steep < 16f && tight > 15f, name + " is a road a toy car can take"); return r;
            }

            private void Piece(Ribbon r, string name, int n, float d0, float d1, bool left, bool right, bool walls)
            {
                r.At(d0, out Vector3 p0, out Quaternion q0); Quaternion back = Quaternion.Inverse(q0); int slices = Mathf.Max(2, Mathf.CeilToInt((d1 - d0) / 1.2f));
                TrackBender.Path way = (float t, out Vector3 at, out Quaternion turn) => { r.At(Mathf.Lerp(d0, d1, t), out Vector3 p, out Quaternion q); at = back * (p - p0) / XwScale; turn = back * q; };
                string key = name.Replace(" ", "") + "_" + n; GameObject g = Shape(key, r.On, Keep(TrackBender.Sweep(source, key, left, right, slices, way), key), kit.Material); g.transform.localScale = Vector3.one * XwScale; g.transform.SetPositionAndRotation(p0, q0);
                if (!walls || (!left && !right)) return;
                Shape("Walls", g.transform, Keep(TrackBender.SweepWalls(kit.Shape, key + "_Walls", RwWall / XwScale, left, right, slices, way, railUv), key + "_Walls"), kit.Material);
            }

            private Ribbon Up()
            {
                List<Vector2> line = Even(new[] { s.upFrom }.Concat(Bend(s.upStraightTo, Vector2.right, s.upJoins, Vector2.right, 1f, 60)), 1f); Vector2[] h = s.upHeights;
                float High(int i) { float x = line[i].x; if (x <= h[0].x) return h[0].y; for (int k = 1; k < h.Length; k++) if (x <= h[k].x) return Mathf.SmoothStep(h[k - 1].y, h[k].y, Mathf.InverseLerp(h[k - 1].x, h[k].x, x)); return h[h.Length - 1].y; }
                Ribbon r = Lay("Up to the raceway", line, High, path.Nearest(V(s.upJoins.x, 10f, s.upJoins.y)), new Vector2(s.upStraightTo.x + 10f, 9999f), s.upBarrierX - s.upFrom.x);
                Pillars(r, s.upPillars.Select(x => x - s.upFrom.x)); Open(r); return r;
            }

            private Ribbon Off()
            {
                path.Sample(s.offAt, out Vector3 p, out _, out Vector3 f); Vector2 way = new Vector2(f.x, f.z).normalized, start = new Vector2(p.x, p.z) + new Vector2(way.y, -way.x) * s.offRight, foot = s.lift - Vector2.up * (LiftHalf.y + 0.2f);
                List<Vector2> line = Even(Bend(start, way, foot - Vector2.up * 5f, Vector2.up, s.offPull, 60).Concat(new[] { foot }), 1f);
                Ribbon r = Lay("Off to the lift", line, i => s.liftTop, s.offAt, new Vector2(-9999f, 9999f), 0f); Pillars(r, new[] { r.Length - 9f }); Open(r); return r;
            }

            private void Pillars(Ribbon r, IEnumerable<float> at)
            {
                Transform like = raceway.Find("Pillars")?.Cast<Transform>().FirstOrDefault(t => t.name == "Pillar"); if (like == null) { l.Fail("no pillar to copy"); return; } Bounds b = B(like.gameObject);
                foreach (float d in at)
                {
                    r.At(d, out Vector3 p, out _); float high = p.y - kit.Shape.Depth * XwScale; GameObject g = Object.Instantiate(like.gameObject, r.On); g.name = "Pillar"; Vector3 size = g.transform.localScale; size.y *= high / b.size.y; g.transform.localScale = size; Bounds now = B(g);
                    g.transform.position += V(p.x - now.center.x, -now.min.y, p.z - now.center.z);
                }
            }

            // ---------- the raceway's side, opened where a road meets it ----------

            /// <summary>Every piece of the raceway as it was before a road was let in.</summary>
            private void Shut(Transform on)
            {
                foreach (MeshFilter f in on.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (f.sharedMesh == null) { l.Fail("a raceway piece without its shape: " + f.name); continue; }
                    int cut = f.sharedMesh.name.IndexOf(RlOpen, System.StringComparison.Ordinal); if (cut < 0) continue; var old = AssetDatabase.LoadAssetAtPath<Mesh>(RwMeshDir + "/" + f.sharedMesh.name.Substring(0, cut) + ".asset"); if (old == null) { l.Fail("the raceway's own " + f.sharedMesh.name + " is gone"); continue; }
                    f.sharedMesh = old; if (f.TryGetComponent(out MeshCollider c)) c.sharedMesh = old;
                }
                Physics.SyncTransforms();
            }

            /// <summary>The rail pressed flat and the wall taken out where <paramref name="r"/> crosses the raceway's edge; the wall's piece becomes the strip that shuts it in a race.</summary>
            private void Open(Ribbon r)
            {
                int a = -1, b = -1; for (int i = 1; i < r.S.Count; i++) { if (r.RightIn[i] != r.RightIn[i - 1]) a = i; if (r.LeftIn[i] != r.LeftIn[i - 1]) b = i; } if (a < 0 || b < 0) { l.Fail(r.On.name + " does not cross the raceway's edge"); return; }
                float D(int i, float side, out float lateral) { Vector3 e = r.P[i] + r.R[i] * Vector3.right * (side * kit.Half); return Beside(new Vector2(e.x, e.z), r.Lap[i], out lateral, out _); }
                float da = D(a, 1f, out float la), db = D(b, -1f, out _), d0 = Mathf.Min(da, db) - 1f, d1 = Mathf.Max(da, db) + 1f, sign = Mathf.Sign(la), near = (d0 + d1) * 0.5f, road = TrackBender.Widened(kit.Shape, RwWiden).RoadHalf * XwScale; var strip = new List<Vector3>(); var stripUv = new List<Vector2>(); var changed = new List<string>();
                TrackBender.Shape wide = TrackBender.Widened(kit.Shape, RwWiden); TrackBender.Path straight = (float t, out Vector3 p, out Quaternion q) => { p = V(0f, 0f, wide.Length * t); q = Quaternion.identity; };
                bool In(Vector3 w, out float over, out Vector3 up) { float d = path.Track(w, near, out _, out float lat, out over); path.Sample(d, out _, out up, out _); return d >= d0 && d <= d1 && lat * sign > road - 0.05f && lat * sign < road + 3f && Mathf.Abs(over) < 4f; }
                foreach (Transform piece in track)
                {
                    var f = piece.GetComponent<MeshFilter>(); if (f == null || !piece.TryGetComponent(out Renderer look) || path.Track(look.bounds.center, near, out _, out _, out float far) < -1f || Mathf.Abs(far) > 25f) continue; bool flat = f.sharedMesh.name.StartsWith("Straight"); Transform wallsOn = piece.Find("Walls");
                    // does the opening reach this piece at all?
                    bool reach = false; Bounds near0 = look.bounds; near0.Expand(0.5f); for (float d = d0; d <= d1 && !reach; d += 1f) { path.Sample(d, out Vector3 p, out Vector3 up, out Vector3 fw); reach = near0.Contains(p + Vector3.Cross(up, fw) * (sign * road)); } if (!reach) continue;
                    string own = f.sharedMesh.name, wallOwn = wallsOn != null ? wallsOn.GetComponent<MeshFilter>().sharedMesh.name : null; own = own.Split(new[] { RlOpen }, System.StringSplitOptions.None)[0];
                    Mesh m = flat ? TrackBender.Sweep(source, own, true, true, 25, straight, RwWiden) : Object.Instantiate(f.sharedMesh); Vector3[] v = m.vertices, nor = m.normals; int pressed = 0;
                    for (int i = 0; i < v.Length; i++) { Vector3 w = piece.TransformPoint(v[i]); if (!In(w, out float over, out Vector3 up) || over < 0.02f) continue; v[i] = piece.InverseTransformPoint(w - up * over); nor[i] = piece.InverseTransformDirection(up); pressed++; }
                    if (pressed == 0) { Object.DestroyImmediate(m); continue; }
                    m.vertices = v; m.normals = nor; m.RecalculateBounds(); m = Keep(m, own + RlOpen + piece.name); f.sharedMesh = m; piece.GetComponent<MeshCollider>().sharedMesh = m; changed.Add(piece.name);
                    if (wallOwn == null) continue; var wf = wallsOn.GetComponent<MeshFilter>(); wallOwn = wallOwn.Split(new[] { RlOpen }, System.StringSplitOptions.None)[0];
                    Mesh k = flat ? TrackBender.SweepWalls(wide, wallOwn, RwWall / XwScale, true, !wallOwn.Contains("LeftOnly"), 25, straight, railUv) : Object.Instantiate(wf.sharedMesh); Vector3[] kv = k.vertices; Vector2[] ku = k.uv; int[] tri = k.triangles; var stay = new List<int>();
                    for (int i = 0; i + 2 < tri.Length; i += 3)
                    {
                        Vector3 A = wallsOn.TransformPoint(kv[tri[i]]), B1 = wallsOn.TransformPoint(kv[tri[i + 1]]), C = wallsOn.TransformPoint(kv[tri[i + 2]]);
                        if (In(A, out _, out _) && In(B1, out _, out _) && In(C, out _, out _)) { strip.Add(A); strip.Add(B1); strip.Add(C); for (int j = 0; j < 3; j++) stripUv.Add(ku[tri[i + j]]); } else { stay.Add(tri[i]); stay.Add(tri[i + 1]); stay.Add(tri[i + 2]); }
                    }
                    k.triangles = stay.ToArray(); k = Keep(k, wallOwn + RlOpen + piece.name); wf.sharedMesh = k; wallsOn.GetComponent<MeshCollider>().sharedMesh = k;
                }
                if (!l.Check(changed.Count > 0 && strip.Count > 0, $"{r.On.name}: the raceway's side is open from {d0:F0} to {d1:F0} along the lap ({string.Join(", ", changed)})")) return;
                Vector3 mid = Vector3.zero; foreach (Vector3 p in strip) mid += p / strip.Count; var shut = new Mesh(); shut.SetVertices(strip.Select(p => p - mid).ToList()); shut.SetUVs(0, stripUv); shut.SetTriangles(Enumerable.Range(0, strip.Count).ToArray(), 0); shut.RecalculateNormals(); shut.RecalculateBounds();
                r.Strip = Shape("Strip", r.On, Keep(shut, r.On.name.Replace(" ", "") + "_Strip"), kit.Material); r.Strip.transform.position = mid; Physics.SyncTransforms();
            }

            // ---------- the lift ----------

            private const string LiftPiece = "Assets/_Imports/ithappy/Playroom/Prefabs/Toys/RaceTrack_Elevator_01.prefab";
            private Vector2 LiftHalf { get { var g = AssetDatabase.LoadAssetAtPath<GameObject>(LiftPiece); Vector3 e = g.GetComponentInChildren<MeshFilter>().sharedMesh.bounds.extents * s.liftScale; return new Vector2(e.x, e.z); } }

            private CarLift Lift()
            {
                Transform on = Child(root, "Car lift"); Vector2 half = LiftHalf; float x = s.lift.x, z = s.lift.y, top = s.liftTop, gx = half.x + s.liftGap, gz = half.y + s.liftGap; const float T = 0.5f; Rect hole = Rect.MinMaxRect(x - gx - T, z - gz - T, x + gx + T, z + gz + T);
                bool Holds(Bounds b) => b.min.x < hole.xMin && b.max.x > hole.xMax && b.min.z < hole.yMin && b.max.z > hole.yMax; Transform shell = down.Find("Shell");
                string over = shell.Cast<Transform>().Where(t => t.name.StartsWith("Ceiling_")).Select(t => t.name).Distinct().FirstOrDefault(n => Standing(shell, n, Holds).Count == 1); if (over == null) { l.Fail("no ceiling tile of the kitchen holds the whole shaft"); return null; }
                GameObject floor = Whole(play, "Floor", Holds), ceiling = Whole(shell, over, Holds); if (!l.Ok) return null; float low = B(ceiling).min.y, foot = B(shell.GetComponentsInChildren<Transform>().First(t => t.name.StartsWith("Floor_") && t.GetComponentInChildren<Renderer>() != null && Holds(B(t.gameObject))).gameObject).max.y;
                CutFloor(play, floor, hole); CutFloor(shell, ceiling, hole);

                // the shaft: from the kitchen's ceiling up past the playroom's floor to the road; open to the road, a stop at the far end
                Transform shaft = Child(on, "Shaft"); Material paint = DownMats.Paint, trim = DownMats.Trim; float h = top - 0.05f;
                Carpentry.Slab(shaft, "West", V(hole.xMin, low, hole.yMin), V(hole.xMin + T, h, hole.yMax), paint); Carpentry.Slab(shaft, "East", V(hole.xMax - T, low, hole.yMin), V(hole.xMax, h, hole.yMax), paint);
                Carpentry.Slab(shaft, "South", V(hole.xMin + T, low, hole.yMin), V(hole.xMax - T, h - 0.15f, hole.yMin + T), paint); Carpentry.Slab(shaft, "North", V(hole.xMin + T, low, hole.yMax - T), V(hole.xMax - T, h, hole.yMax), paint);
                Carpentry.Slab(shaft, "Stop", V(hole.xMin, h, hole.yMax - T), V(hole.xMax, h + 3f, hole.yMax), red); Carpentry.Slab(shaft, "Rail", V(hole.xMin, h, hole.yMin), V(hole.xMin + T, h + 2f, hole.yMax - T), trim); Carpentry.Slab(shaft, "Rail", V(hole.xMax - T, h, hole.yMin), V(hole.xMax, h + 2f, hole.yMax - T), trim);

                GameObject g = l.Place(LiftPiece, on, "Platform"); if (g == null) return null; g.transform.localScale = Vector3.one * s.liftScale; g.transform.SetPositionAndRotation(V(x, 0f, z), Quaternion.identity); Physics.SyncTransforms();
                Collider shape = g.GetComponentInChildren<Collider>(); if (!shape.Raycast(new Ray(V(x, 50f, z), Vector3.down), out RaycastHit hit, 100f)) { l.Fail("the lift has no floor in its middle"); return null; }
                Vector3 middle = B(g).center; float thick = hit.point.y - B(g).min.y; g.transform.position += V(x - middle.x, top - hit.point.y, z - middle.z); Transform deck = l.Child("Deck", g.transform, V(x, top, z), Quaternion.identity);
                foreach (Transform part in g.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(part.gameObject, 0);
                var body = g.AddComponent<Rigidbody>(); body.isKinematic = true; body.interpolation = RigidbodyInterpolation.Interpolate; body.useGravity = false;
                Sills(on, shape, x, z, top, thick, foot, half);
                float under = top - thick; var pole = new GameObject("Pole").transform; pole.SetParent(on, false); pole.position = V(x, foot, z); GameObject stick = GameObject.CreatePrimitive(PrimitiveType.Cylinder); stick.name = "Stick"; stick.transform.SetParent(pole, false); stick.transform.localScale = V(2.4f, (under - foot) * 0.5f, 2.4f); stick.transform.localPosition = Vector3.up * ((under - foot) * 0.5f); stick.GetComponent<Renderer>().sharedMaterial = trim; Flattens(stick);
                var lift = on.gameObject.AddComponent<CarLift>(); StarGate gate = l.All.Where(t => t != null && t.name == "Gate_Kitchen").Select(t => t.GetComponent<StarGate>()).FirstOrDefault(t => t != null); if (!l.Check(gate != null, "the kitchen's star gate keeps the lift shut")) return null;
                l.Set(lift, ("platform", body), ("deck", deck), ("pole", pole), ("half", new Vector2(half.x * 0.75f, half.y * 0.95f)), ("drop", top - thick - foot - 0.05f), ("seconds", s.liftSeconds), ("gate", gate));
                l.Say($"the lift: {half.x * 2f:F1} x {half.y * 2f:F1}, its floor {thick:F2} thick, from {top:F1} down {top - thick - foot - 0.05f:F1}; the shaft x {hole.xMin:F1}..{hole.xMax:F1}, z {hole.yMin:F1}..{hole.yMax:F1}, cut from {over}"); return lift;
            }

            /// <summary>The platform's floor ends short of its corner posts: a sill between them carries the road on to it at the top, and a small ramp the car down from it at the bottom.</summary>
            private void Sills(Transform on, Collider shape, float x, float z, float top, float thick, float foot, Vector2 half)
            {
                Physics.SyncTransforms(); bool Floor(float px, float pz) => shape.Raycast(new Ray(V(px, top + 5f, pz), Vector3.down), out RaycastHit h, 6f) && Mathf.Abs(h.point.y - top) < 0.12f; bool Any(float px, float pz) => shape.Raycast(new Ray(V(px, top + 5f, pz), Vector3.down), out _, 12f);
                float EndOf(float way) { float at = 0f; while (at < half.y && Floor(x, z + way * (at + 0.05f))) at += 0.05f; return at; }
                float south = EndOf(-1f), north = EndOf(1f), free = 0f; bool Clear(float a, float end, float way) { for (float q = end + 0.15f; q < half.y; q += 0.1f) if (Any(x + a, z + way * q) || Any(x - a, z + way * q)) return false; return true; }
                while (free < half.x && Clear(free + 0.1f, south, -1f) && Clear(free + 0.1f, north, 1f)) free += 0.1f;
                float wide = free - 0.15f; if (!l.Check(wide > 1.8f && south > 3f && north > 3f, $"a car fits between the platform's posts: {wide * 2f:F1} wide, its floor {south:F2} and {north:F2} long from the middle, of {half.y:F2}")) return;
                float edge = z - south - 0.1f, road = z - half.y - 0.7f; Carpentry.Slab(on, "Sill", V(x - wide, top - 0.6f, road), V(x + wide, top - 0.02f, edge), DownMats.Trim); Carpentry.Slab(on, "Sill", V(x - wide, top - 0.6f, z + north + 0.1f), V(x + wide, top - 0.02f, z + half.y + s.liftGap), DownMats.Trim);
                // at the bottom it stands turned half round: its north end looks south
                float high = foot + thick + 0.03f, near = z - north - 0.1f, far = z - half.y - 3.2f; var m = new Mesh(); Vector3[] c = { V(x - wide, high, near), V(x + wide, high, near), V(x + wide, foot + 0.02f, far), V(x - wide, foot + 0.02f, far), V(x - wide, foot, near), V(x + wide, foot, near) };
                var v = new List<Vector3>(); void Face(params int[] k) { for (int i = 1; i + 1 < k.Length; i++) { v.Add(c[k[0]]); v.Add(c[k[i]]); v.Add(c[k[i + 1]]); } }
                Face(0, 1, 2, 3); Face(0, 3, 4); Face(1, 5, 2); Face(0, 4, 5, 1); m.SetVertices(v); m.SetTriangles(Enumerable.Range(0, v.Count).ToArray(), 0); m.RecalculateNormals(); m.RecalculateBounds(); Shape("Ramp off", on, Keep(m, "Lift_Ramp"), red);
            }

            // ---------- what opens and shuts ----------

            private RoadGate Gate(string name, Vector3 at, Quaternion turn, Vector3 feel)
            {
                Transform t = l.Child(name, root, at, turn); var box = t.gameObject.AddComponent<BoxCollider>(); box.isTrigger = true; box.size = feel; box.center = Vector3.up * (feel.y * 0.5f - 0.5f); return t.gameObject.AddComponent<RoadGate>();
            }

            /// <summary>A striped arm across a road on a post beside it, and what it blocks with.</summary>
            private (Transform arm, Collider block) Boom(Transform on, float wide)
            {
                float x = -wide * 0.5f - 1.2f; Material white = DownMats.Trim; Vector3 At(float a, float b, float c) => on.TransformPoint(V(a, b, c));
                GameObject Bar(string n, Transform p, Vector3 c, Vector3 size, Material m) { GameObject g = Cube(n, p, At(c.x, c.y, c.z), size, m); g.transform.rotation = on.rotation; return g; }
                Bar("Post", on, V(x, 1.4f, 0f), V(1.2f, 4.2f, 1.2f), red); Transform arm = l.Child("Arm", on, At(x, 2.4f, 0f), on.rotation); int n = 7; float each = (wide + 1.6f) / n;
                for (int i = 0; i < n; i++) Object.DestroyImmediate(Bar("Stripe", arm, V(x + 0.6f + each * (i + 0.5f), 2.4f, 0f), V(each, 0.7f, 0.5f), i % 2 == 0 ? red : white).GetComponent<Collider>());
                var block = new GameObject("Block"); block.transform.SetParent(on, false); var box = block.AddComponent<BoxCollider>(); box.center = Vector3.up * 2f; box.size = V(wide + 1f, 5f, 0.8f); return (arm, box);
            }

            private void Gates(Ribbon up, Ribbon off, CarLift lift)
            {
                float wide = kit.Shape.RoadHalf * 2f * XwScale;
                // the door in the wall: slats, up into the shelf
                RoadGate door = Gate("Door in the wall", V(s.archDoorX, 0f, s.archZ), Quaternion.Euler(0f, 90f, 0f), V(s.archWide - 1f, 8f, 22f)); Transform slats = Child(door.transform, "Slats"); int n = 6; float each = s.archHigh / n;
                for (int i = 0; i < n; i++) Cube("Slat", slats, V(s.archDoorX, each * (i + 0.5f), s.archZ), V(i % 2 == 0 ? 0.8f : 0.6f, each - 0.12f, s.archWide - 0.1f), i == 1 ? red : DownMats.Trim).transform.rotation = Quaternion.identity;   // sizes are the world's
                l.Set(door, ("unseenRoom", s.archRoom), ("unseenWords", RoadLoopLayout.ArchWords), ("slide", slats), ("slideBy", Vector3.up * (s.archHigh - 0.3f)), ("seconds", 1.4f), ("blocks", slats.GetComponentsInChildren<Collider>().Cast<Object>().ToArray()));

                up.At(s.upBarrierX - s.upFrom.x, out Vector3 p, out Quaternion q); RoadGate foot = Gate("Barrier to the raceway", p, Quaternion.Euler(0f, q.eulerAngles.y, 0f), V(wide + 4f, 6f, 16f)); var (arm, block) = Boom(foot.transform, wide);
                l.Set(foot, ("inRace", true), ("slide", up.Strip.transform), ("slideBy", Vector3.down * (RwWall + 0.6f)), ("boom", arm), ("blocks", new Object[] { block, up.Strip.GetComponent<Collider>() }));

                Bounds b = off.Strip.GetComponent<Renderer>().bounds; Vector3 mid = off.Strip.transform.position; path.Track(mid, s.offAt + 15f, out Vector3 along, out _, out _); RoadGate side = Gate("Side of the raceway to the lift", V(mid.x, mid.y - 1f, mid.z), Quaternion.LookRotation(V(along.x, 0f, along.z)), V(5f, 6f, new Vector2(b.size.x, b.size.z).magnitude));
                l.Set(side, ("inRace", true), ("lift", lift), ("liftNeed", RoadGate.LiftNeed.InUse), ("slide", off.Strip.transform), ("slideBy", Vector3.down * (RwWall + 0.6f)), ("blocks", new Object[] { off.Strip.GetComponent<Collider>() }), ("endsLapAlone", true));

                off.At(off.Length - 3f, out p, out q); RoadGate last = Gate("Barrier at the lift", p, Quaternion.Euler(0f, q.eulerAngles.y, 0f), V(wide + 4f, 6f, 16f)); (arm, block) = Boom(last.transform, wide);
                l.Set(last, ("lift", lift), ("liftNeed", RoadGate.LiftNeed.AtTheTop), ("boom", arm), ("blocks", new Object[] { block }));
            }

            // ---------- the taped road ----------

            private void Tape()
            {
                Transform on = Child(root, "Taped road"); Material white = Painted("Road_Tape", new Color(0.98f, 0.93f, 0.72f)); Physics.SyncTransforms(); var v = new List<Vector3>(); var t = new List<int>();
                List<Vector2> way = Smooth(s.floor); Lines(way, -159f, v, t); float floorLong = way.Count; Lines(Smooth(s.hall), 1f, v, t);
                var m = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds(); GameObject g = Shape("Tape", on, Keep(m, "Tape"), white, false); g.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var arrow = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Pieces/Traversal/BoostArrow.prefab"); if (arrow == null) { l.Fail("no boost arrow"); return; }
                foreach (float x in s.boosts) { int i = Enumerable.Range(1, way.Count - 2).OrderBy(k => Mathf.Abs(way[k].x - x)).First(); var a = (GameObject)PrefabUtility.InstantiatePrefab(arrow, on); a.name = "BoostArrow"; Vector2 f = way[i + 1] - way[i - 1]; a.transform.SetPositionAndRotation(V(way[i].x, Ground(way[i], -150f) + 0.03f, way[i].y), Quaternion.LookRotation(V(f.x, 0f, f.y))); }
                l.Say($"the taped road: {floorLong:F0} long downstairs, {v.Count} corners");
            }

            private static List<Vector2> Smooth(Vector2[] p)
            {
                var o = new List<Vector2>(); for (int i = 0; i + 1 < p.Length; i++) { Vector2 a = p[Mathf.Max(0, i - 1)], b = p[i], c = p[i + 1], d = p[Mathf.Min(p.Length - 1, i + 2)]; float w = Vector2.Distance(b, c); Vector2 mb = (c - a) / Mathf.Max(0.01f, Vector2.Distance(a, b) + w) * w, mc = (d - b) / Mathf.Max(0.01f, w + Vector2.Distance(c, d)) * w; if (i == 0) mb = c - b; if (i + 2 == p.Length) mc = c - b;
                    for (int k = 0; k < 24; k++) { float t = k / 24f, t2 = t * t, t3 = t2 * t; o.Add((2f * t3 - 3f * t2 + 1f) * b + (t3 - 2f * t2 + t) * mb + (3f * t2 - 2f * t3) * c + (t3 - t2) * mc); } }
                o.Add(p[p.Length - 1]); return Even(o, 1f);
            }

            private float Ground(Vector2 at, float from)
            {
                float best = float.MinValue; foreach (RaycastHit h in Physics.RaycastAll(V(at.x, from, at.y), Vector3.down, 14f, ~0, QueryTriggerInteraction.Ignore)) if (h.normal.y > 0.8f && !h.collider.transform.IsChildOf(root) && h.point.y > best) best = h.point.y; return best;
            }

            /// <summary>Two edge lines and a dashed middle one on the floor under <paramref name="way"/>.</summary>
            private void Lines(List<Vector2> way, float from, List<Vector3> v, List<int> t)
            {
                float w = s.tapeWide * 0.5f, d = 0f;
                for (int i = 0; i + 1 < way.Count; i++)
                {
                    Vector2 F(int k) => (way[Mathf.Min(k + 1, way.Count - 1)] - way[Mathf.Max(k - 1, 0)]).normalized; Vector2 a = way[i], b = way[i + 1], fa = F(i), fb = F(i + 1), ra = new Vector2(fa.y, -fa.x), rb = new Vector2(fb.y, -fb.x); float step = Vector2.Distance(a, b); d += step;
                    foreach (float side in new[] { -s.lane * 0.5f, 0f, s.lane * 0.5f })
                    {
                        if (side == 0f && Mathf.Repeat(d, s.dash.x + s.dash.y) > s.dash.x) continue; Vector2 pa = a + ra * side, pb = b + rb * side; float ya = Ground(pa, from + 8f), yb = Ground(pb, from + 8f); if (ya < from - 3f || yb < from - 3f || Mathf.Abs(ya - yb) > 1f || ya > from + 1.5f) continue;
                        int n = v.Count; const float Over = 0.08f; v.Add(V(pa.x - ra.x * w, ya + Over, pa.y - ra.y * w)); v.Add(V(pa.x + ra.x * w, ya + Over, pa.y + ra.y * w)); v.Add(V(pb.x + rb.x * w, yb + Over, pb.y + rb.y * w)); v.Add(V(pb.x - rb.x * w, yb + Over, pb.y - rb.y * w)); t.AddRange(new[] { n, n + 3, n + 2, n, n + 2, n + 1 });
                    }
                }
            }
        }
    }
}
#endif
