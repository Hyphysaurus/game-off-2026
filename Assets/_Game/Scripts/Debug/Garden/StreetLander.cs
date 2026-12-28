#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using static ShiftJam.HookPlacesLander;
using static ShiftJam.LineKit;
using Object = UnityEngine.Object;

namespace ShiftJam
{
    /// <summary>
    /// D-0583: the street behind the garden gate. The pen past the gate is gone: a lane leads through the bank to the round end of the road, four
    /// neighbours round it, the tree in its middle where the treehouse's lines end. It is bin day: the lorry has broken down across the only way out.
    /// Every place on it is somebody's: a yard sale on a driveway (the spring shoes, D-0582), a lemonade stand, a chalk race track, a dog with a
    /// kennel, trainers thrown over a cable. StreetLander.Places builds those; this part the ground, the houses, the fences.
    /// Everything stands under "Street (D-0583)" and is built again as written here. The ground is only ever cut or filled to one level, so it may run
    /// again; after the yard's or the mountains' own builders it must.
    /// </summary>
    public static partial class StreetLander
    {
        private const string Tag = "[Street]", RootName = "Street (D-0583)", Menu = "Shift Jam/House/Street/";
        private const float Level = Street.Level, Lawn = Level - 0.9f, Metre = 35f, Seam = 1679f;
        private static readonly Vector2 M = new Vector2(1800f, 300f);

        private static MiniGameLanding _l; private static GroundsKit _k; private static Material _glass, _concrete;

        [MenuItem(Menu + "Build It Again (D-0583)")] public static void LandMenu() => Debug.Log(Land());

        /// <summary>All of it, or only the parts named (the others stay as they stand).</summary>
        public static string Land(params string[] only)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Tag + " not while playing.";
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != MiniGameLanding.ScenePath) { if (!Application.isBatchMode) return Tag + " Greybox is not the open scene: nothing done."; scene = EditorSceneManager.OpenScene(MiniGameLanding.ScenePath, OpenSceneMode.Single); }
            else if (scene.isDirty && !Application.isBatchMode) return Tag + " Greybox has unsaved changes: nothing done (save or revert them first).";
            _l = new MiniGameLanding("Street"); _k = GroundsBuilder.Standing(scene); if (_k == null) return Tag + " the grounds do not stand.";
            Begin(_l, "street"); _glass = _k.Plain("Street_Glass", new Color(0.2f, 0.3f, 0.4f)); _glass.SetFloat("_Smoothness", 0.85f); _glass.SetFloat("_SpecularHighlights", 0f); _glass.EnableKeyword("_SPECULARHIGHLIGHTS_OFF"); _concrete = _k.Plain("Street_Concrete", new Color(0.62f, 0.6f, 0.56f));
            if (HouseSplit.IsSplit("Street")) return Tag + " the street has its own scene now (" + HouseParts.PathOf("Street") + "): building it here would make a second one. Nothing done.";
            GameObject root = scene.GetRootGameObjects().FirstOrDefault(g => g.name == RootName); bool some = only != null && only.Length > 0 && root != null;
            if (!some) { foreach (GameObject old in scene.GetRootGameObjects().Where(g => g.name == RootName).ToList()) Object.DestroyImmediate(old); root = new GameObject(RootName); SceneManager.MoveGameObjectToScene(root, scene); }
            Transform p = root.transform;
            void Step(string what, Action<Transform> build) { if (some) { if (!only.Contains(what)) return; Transform had = p.Find(what); if (had != null) { SameCoins(had); Object.DestroyImmediate(had.gameObject); } } Transform t = Child(p, what, new Vector3(M.x, Level, M.y)); try { build(t); Physics.SyncTransforms(); } catch (Exception e) { _l.Fail(what + ": " + e); } }
            Step("Ground", _ => Ground()); Step("Gate", _ => Gate()); Step("Road", Road); Step("Neighbours", Houses); Step("Fences", Fences); Step("Bounds", Bounds_); Step("Green", Green);
            Places(Step);
            int one = 0; foreach (Transform t in p) if (!some || only.Contains(t.name)) one += MeshPile.Merge(t, "Street/Small " + t.name); _l.Say($"{one} small things drawn as {p.childCount} at most");
            var far = root.GetComponent<MiniGameFar>(); if (far == null) far = root.AddComponent<MiniGameFar>(); _l.Set(far, ("most", 620f), ("always", p.Cast<Transform>().Where(t => new[] { "Ground", "Gate", "Road", "Neighbours", "Fences", "Bounds", "Green", "Island", "Bin day" }.Contains(t.name)).ToArray()));   // from the house only what stands higher than the fence
            Physics.SyncTransforms(); _l.Say($"{CoinsLaid} coins, {root.GetComponentsInChildren<Renderer>(true).Length} drawn things, {root.GetComponentsInChildren<Collider>(true).Length} solids and triggers, {root.GetComponentsInChildren<MeshFilter>(true).Where(f => f.sharedMesh != null).Sum(f => (long)f.sharedMesh.triangles.Length / 3) / 1000}k triangles");
            if (_l.Ok) { EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets(); }
            return Tag + (_l.Ok ? " LANDED and saved.\n" : " FAILED, the scene was not saved.\n") + _l.Log;
        }

        // ---------- the ground ----------

        /// <summary>How far a point lies outside of what is level: the round place with the houses' lawns, the road south, the lane from the gate.</summary>
        private static float Out(float x, float z)
        {
            float Box(float x0, float x1, float z0, float z1) { float dx = Mathf.Max(x0 - x, x - x1, 0f), dz = Mathf.Max(z0 - z, z - z1, 0f); return Mathf.Sqrt(dx * dx + dz * dz); }
            float west = Mathf.Sqrt((x - M.x) * (x - M.x) + (z - M.y) * (z - M.y)) - 292f, east = x > M.x - 130f ? Mathf.Sqrt((x - M.x) * (x - M.x) + (z - M.y) * (z - M.y)) - 700f : float.MaxValue, north = Box(1500f, 1940f, 560f, 960f);
            return Mathf.Max(0f, Mathf.Min(Mathf.Min(west, east), Mathf.Min(north, Mathf.Min(Box(1640f, 1960f, -1290f, 200f), Box(1300f, 1580f, 244f, 462f)))));
        }

        /// <summary>The level there: the garden's at the gate, the street's from the lane's end on.</summary>
        private static float Want(float x) => Mathf.Lerp(-160.6f, Lawn, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1336f, 1530f, x)));

        private static void Ground()
        {
            Terrain yard = _k.ground; Terrain hills = Terrain.activeTerrains.FirstOrDefault(t => t != yard && t.name.StartsWith("Mountain")); if (hills == null) throw new Exception("no mountains");
            int Cut(Terrain t, float fromX, Func<float, float, float, float> height)
            {
                TerrainData d = t.terrainData; Vector3 o = t.transform.position, s = d.size; int n = d.heightmapResolution, x0 = Mathf.Clamp(Mathf.FloorToInt((fromX - o.x) / s.x * (n - 1)), 0, n - 1), x1 = Mathf.Clamp(Mathf.CeilToInt((3000f - o.x) / s.x * (n - 1)), 0, n - 1), z0 = Mathf.Clamp(Mathf.FloorToInt((-1300f - o.z) / s.z * (n - 1)), 0, n - 1), z1 = Mathf.Clamp(Mathf.CeilToInt((1600f - o.z) / s.z * (n - 1)), 0, n - 1);
                float[,] h = d.GetHeights(x0, z0, x1 - x0 + 1, z1 - z0 + 1); int moved = 0;
                for (int j = 0; j < h.GetLength(0); j++) for (int i = 0; i < h.GetLength(1); i++)
                    {
                        float x = o.x + (x0 + i) / (float)(n - 1) * s.x, z = o.z + (z0 + j) / (float)(n - 1) * s.z; if (x < fromX) continue;
                        float was = o.y + h[j, i] * s.y, to = height(x, z, was); if (Mathf.Abs(to - was) < 0.02f) continue; h[j, i] = Mathf.Clamp01((to - o.y) / s.y); moved++;
                    }
                d.SetHeights(x0, z0, h); EditorUtility.SetDirty(d); return moved;
            }
            float Levelled(float x, float z, float was) { float away = Out(x, z), want = Want(x); return Mathf.Clamp(was, want - away * 0.5f, want + away * 0.52f); }
            Transform trees = _k.root.Find("Greenery"); var stood = trees == null ? new List<(Transform t, float y)>() : trees.Cast<Transform>().Where(t => t.position.x > 1322f).Select(t => (t, GroundAt(t.position.x, t.position.z))).ToList();
            int a = Cut(yard, 1322f, Levelled);
            // under the yard's edge the mountains' coarser ground lies just below it, so that nothing gapes at the seam
            int b = Cut(hills, 1610f, (x, z, was) => x < Seam ? Mathf.Min(yard.SampleHeight(new Vector3(x, 0f, z)) + yard.transform.position.y - 1.2f, Mathf.Max(was, Levelled(x, z, was) - 1.2f)) : Levelled(x, z, was));
            yard.Flush(); hills.Flush(); Physics.SyncTransforms(); _l.Say($"ground: {a} + {b} points cut or filled");
            foreach (var (t, y0) in stood) { float down = GroundAt(t.position.x, t.position.z) - y0; if (Mathf.Abs(down) < 0.3f) continue; t.position += Vector3.up * down; _l.Say($"{t.name} at {t.position.x:F0}, {t.position.z:F0} goes {down:F0} with the ground"); }

            // the garden's path goes on through the lane
            TerrainData y = yard.terrainData; int res = y.alphamapResolution; Vector3 at = yard.transform.position, size = y.size; int U(float x) => Mathf.Clamp(Mathf.RoundToInt((x - at.x) / size.x * (res - 1)), 0, res - 1); int W(float z) => Mathf.Clamp(Mathf.RoundToInt((z - at.z) / size.z * (res - 1)), 0, res - 1);
            float[,,] there = y.GetAlphamaps(U(1230f), W(297f), 1, 1); int layers = y.alphamapLayers, path = Enumerable.Range(0, layers).OrderByDescending(i => there[0, 0, i]).First(), u0 = U(1300f), u1 = U(Seam), w0 = W(250f), w1 = W(350f);
            float[,,] map = y.GetAlphamaps(u0, w0, u1 - u0 + 1, w1 - w0 + 1);
            for (int j = 0; j < map.GetLength(0); j++) for (int i = 0; i < map.GetLength(1); i++)
                {
                    float x = at.x + (u0 + i) / (float)(res - 1) * size.x, z = at.z + (w0 + j) / (float)(res - 1) * size.z, mid = 300f + Mathf.Sin((x - 1318f) * 0.021f) * 9f * Mathf.InverseLerp(1318f, 1400f, x) * Mathf.InverseLerp(1550f, 1480f, x), k = x > 1560f ? 0f : Mathf.InverseLerp(19f, 12f, Mathf.Abs(z - mid)); if (k <= 0f) continue;
                    for (int q = 0; q < layers; q++) map[j, i, q] = Mathf.Lerp(map[j, i, q], q == path ? 1f : 0f, k);
                }
            y.SetAlphamaps(u0, w0, map);

            // the hills' grass is lighter than the garden's: the garden's turns into it before the seam
            int dark = Array.FindIndex(y.terrainLayers, q => q.name.Contains("Grass_1A")), light = Array.FindIndex(y.terrainLayers, q => q.name.Contains("Grass_2A"));
            if (dark >= 0 && light >= 0)
            {
                int g0 = U(1470f), g1 = res - 1, h0 = W(-1300f), h1 = W(1090f); map = y.GetAlphamaps(g0, h0, g1 - g0 + 1, h1 - h0 + 1);
                for (int j = 0; j < map.GetLength(0); j++) for (int i = 0; i < map.GetLength(1); i++)
                    {
                        float x = at.x + (g0 + i) / (float)(res - 1) * size.x, z = at.z + (h0 + j) / (float)(res - 1) * size.z, n = Mathf.PerlinNoise(x * 0.021f, z * 0.021f) * 0.7f + Mathf.PerlinNoise(x * 0.07f + 9f, z * 0.07f) * 0.3f, k = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1490f, 1650f, x + (n - 0.5f) * 120f)); if (x > 1672f) k = 1f;
                        float both = map[j, i, dark] + map[j, i, light]; map[j, i, light] = both * k; map[j, i, dark] = both * (1f - k);
                    }
                y.SetAlphamaps(g0, h0, map);
            }
            EditorUtility.SetDirty(y); _l.Say($"the path is the ground's layer {path} ({y.terrainLayers[path].name})");
        }

        internal static float GroundAt(float x, float z) { Terrain t = x <= Seam - 1f ? _k.ground : Terrain.activeTerrains.First(q => q != _k.ground && q.name.StartsWith("Mountain")); return t.SampleHeight(new Vector3(x, 0f, z)) + t.transform.position.y; }

        // ---------- the gate ----------

        /// <summary>The pen's end and its north side go, and so do the invisible walls round it; the garden's own walls north of the gate become as
        /// low as the pickets there, for the lines and whoever climbs over: behind them lies the lane.</summary>
        private static void Gate()
        {
            Transform pen = _k.root.Find("Gate Pen"), seals = _k.root.Find("Seals"); int off = 0;
            if (pen != null) foreach (Transform t in pen.Cast<Transform>().Where(t => !t.name.Contains("Mailbox")).ToList()) { Object.DestroyImmediate(t.gameObject); off++; }
            if (seals == null) throw new Exception("no Seals");
            foreach (BoxCollider c in seals.GetComponentsInChildren<BoxCollider>().ToList())
            {
                Bounds b = c.bounds; Vector3 m = b.center;
                if (m.x > 1332f && m.x < 1430f && m.z > 240f && m.z < 360f) { Object.DestroyImmediate(c.gameObject); off++; continue; }   // round the pen
                if (m.x > 1270f && m.x < 1332f && m.z > 345f && m.z < 480f) { Vector3 s = c.size; float foot = b.min.y; s.y = 58f - foot - 160.6f; c.size = s; c.center = Vector3.zero; c.transform.position = new Vector3(c.transform.position.x, foot + s.y * 0.5f, c.transform.position.z); off++; _l.Say($"wall by the gate at {m:F0} is only as high as the pickets now"); }
            }
            // south of the gate only as wide as the lane: the phone line goes over it, nobody gets out beside it
            foreach (BoxCollider c in seals.GetComponentsInChildren<BoxCollider>().ToList())
            {
                Bounds b = c.bounds; if (b.center.x < 1300f || b.center.x > 1332f || b.min.z > 248f || b.max.z < 255f || b.size.y < 100f) continue; float z0 = b.min.z, z1 = b.max.z; const float lane = 249f; Transform low = Object.Instantiate(c.gameObject, c.transform.parent).transform; low.name = c.name + " (low)";
                void Fit(Transform t, float from, float to, float up) { var q = t.GetComponent<BoxCollider>(); t.rotation = Quaternion.identity; q.center = Vector3.zero; q.size = new Vector3(b.size.x, up - b.min.y, to - from); t.position = new Vector3(b.center.x, (b.min.y + up) * 0.5f, (from + to) * 0.5f); }
                Fit(c.transform, z0, lane, b.max.y); Fit(low, lane, z1, -103f); off++; _l.Say($"wall south of the gate: high up to z {lane:F0}, low from there to {z1:F0}");
            }
            _l.Say($"gate: {off} pieces of the pen and its walls changed");
        }

        // ---------- the road ----------

        private static void Road(Transform p)
        {
            var pile = new MeshPile(_k.Worn); const float wide = 22f, high = 8f; float foot = Level - 1.15f;
            pile.Add(MeshPile.Prefab("TSP_Road_End_03A"), Matrix4x4.TRS(new Vector3(M.x, foot, M.y - 8f * wide), Quaternion.identity, new Vector3(wide, high, wide)));
            for (int i = 0; i < 5; i++) pile.Add(MeshPile.Prefab("TSP_Road_Straight_01A"), Matrix4x4.TRS(new Vector3(M.x, foot, M.y - (8f + 6f + 6f + 12f * i) * wide), Quaternion.identity, new Vector3(wide, high, wide)));
            pile.Make(p, "Road", "Street/Road", new Vector3(M.x, Level, M.y), true);
        }

        // ---------- the neighbours ----------

        private static readonly (string model, float yaw, float front, string name)[] Homes =
        {
            ("TSP_House_06A", -14f, 480f, "Number 7"), ("TSP_House_19A", 34f, 550f, "Number 9"), ("TSP_House_18A", 80f, 550f, "Number 11"), ("TSP_House_16A", 126f, 550f, "Number 13"),
        };
        /// <summary>D-0595, his "the cul de sac also feels a bit tight and needs spacing out": the houses stood 420 from the middle, now 550 (Number 7 480: behind it the
        /// garden's ground ends). How much more lawn a house has than before: what stands at the kerb stays there, what belongs to the house goes with it.</summary>
        private static float More(int i) => Homes[i].front - 420f;

        /// <summary>Flat: the way from the middle of the round place to a house.</summary>
        private static Vector3 Toward(float yaw) => Dir(yaw);
        private static Vector3 At(Vector2 p, float y) => new Vector3(p.x, y, p.y);
        /// <summary>A point before house i: so far to its right (seen from the street), so far out from its front, on the lawn.</summary>
        private static Vector3 Before(int i, float right, float out_, float up = 0f) { Vector3 d = Toward(Homes[i].yaw), r = Vector3.Cross(Vector3.up, d); Vector3 q = At(M, 0f) + d * (Homes[i].front - out_) + r * right; q.y = GroundAt(q.x, q.z) + up; return q; }

        private static void Houses(Transform p)
        {
            foreach (var (model, yaw, front, name) in Homes)
            {
                GameObject pf = MeshPile.Prefab(model); Bounds b = MeshPile.BoxOf(pf); Vector3 d = Toward(yaw); Quaternion turn = Quaternion.LookRotation(-d);
                Vector3 at = At(M, Lawn - 0.6f) + d * front - turn * new Vector3(b.center.x * Metre, 0f, b.max.z * Metre) - Vector3.up * (b.min.y * Metre);
                var pile = new MeshPile(m => m.name.Contains("Glass") ? _glass : Paint(_k.Worn(m))); pile.Add(pf, Matrix4x4.TRS(at, turn, Vector3.one * Metre), n => n.Contains("Interior") || n.Contains("Curtain") || n.Contains("Blinds"));
                GameObject home = pile.Make(p, name, "Street/" + model, new Vector3(at.x, Lawn, at.z), true); _l.Say($"{name}: {model}, {b.size.x * Metre:F0} wide, {b.size.z * Metre:F0} deep, {b.size.y * Metre:F0} high, {home.GetComponent<MeshFilter>().sharedMesh.triangles.Length / 3} triangles");
            }
        }

        /// <summary>D-0595: the sun stands behind these houses, and their fronts stood black against the sky. Their paint is a copy of the street's that
        /// gives back a little of its own colour.</summary>
        private static Material Paint(Material m)
        {
            string from = AssetDatabase.GetAssetPath(m), path = System.IO.Path.GetDirectoryName(from).Replace('\\', '/') + "/" + m.name + "_House.mat"; if (!from.StartsWith("Assets/_")) return m;
            var c = AssetDatabase.LoadAssetAtPath<Material>(path); if (c == null) { c = new Material(m); AssetDatabase.CreateAsset(c, path); } else c.CopyPropertiesFromMaterial(m);
            c.EnableKeyword("_EMISSION"); c.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None; c.SetTexture("_EmissionMap", m.GetTexture("_BaseMap")); c.SetColor("_EmissionColor", m.GetColor("_BaseColor") * new Color(0.34f, 0.32f, 0.3f)); EditorUtility.SetDirty(c); return c;
        }

        /// <summary>A corner of a house's front (side -1 its left, 1 its right, seen from the street), so far back along its side.</summary>
        private static Vector2 Corner(int i, int side, float back)
        {
            Bounds b = MeshPile.BoxOf(MeshPile.Prefab(Homes[i].model)); Vector3 d = Toward(Homes[i].yaw), r = Vector3.Cross(Vector3.up, d), q = At(M, 0f) + d * (Homes[i].front + back) + r * (side * b.size.x * 0.5f * Metre); return new Vector2(q.x, q.z);
        }

        /// <summary>Where a house's side wall begins, going back from its front: a porch or a garage in front of it has none.</summary>
        private static Vector2 Beside(int i, int side, float more = 0f)
        {
            Vector3 d = Toward(Homes[i].yaw), r = Vector3.Cross(Vector3.up, d) * side;
            for (float back = 8f; back < 330f; back += 6f)
            {
                Vector2 c = Corner(i, side, back); Vector3 from = At(c, Lawn + 26f) + r * 40f;
                foreach (RaycastHit h in Physics.RaycastAll(from, -r, 190f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance)) if (h.collider.name == Homes[i].name) { if (h.distance > 100f) break; Vector3 at = h.point + d * more; return new Vector2(at.x, at.z); }
            }
            return Corner(i, side, 60f + more);
        }

        // ---------- fences and what cannot be seen ----------

        private static void Fences(Transform p)
        {
            var pile = new MeshPile(_k.Worn); GameObject panel = MeshPile.Prefab("TSP_Fence_Wood_01A"), post = MeshPile.Prefab("TSP_Fence_Wood_01A_Pole"); int n = 0; Transform solid = Child(p, "Pickets to walk into", At(M, Level));
            void Run(params Vector2[] way)
            {
                for (int i = 0; i + 1 < way.Length; i++)
                {
                    Vector2 a = way[i], b = way[i + 1]; float len = Vector2.Distance(a, b); if (len < 6f) continue; int parts = Mathf.Max(1, Mathf.RoundToInt(len / 58f));
                    for (int k = 0; k < parts; k++)
                    {
                        Vector2 q = Vector2.Lerp(a, b, k / (float)parts), r = Vector2.Lerp(a, b, (k + 1f) / parts); Vector3 from = At(q, GroundAt(q.x, q.y)), to = At(r, GroundAt(r.x, r.y)); Quaternion turn = Quaternion.LookRotation(Vector3.ProjectOnPlane(to - from, Vector3.up));
                        pile.Fit(panel, (from + to) * 0.5f + Vector3.up * 29f, turn, V(5.6f, 60f, Vector3.Distance(from, to))); n++;
                        Solid(solid, (from + to) * 0.5f + Vector3.up * 27f, V(4f, 60f, Vector3.Distance(from, to)), turn, "Pickets");
                    }
                }
                foreach (Vector2 q in way) pile.Fit(post, At(q, GroundAt(q.x, q.y) + 31f), Quaternion.identity, V(6.4f, 66f, 6.4f));
            }
            // the lane's two sides, the bank west of the round place, and from house to house
            Run(new Vector2(1323f, 253f), new Vector2(1440f, 250f), new Vector2(1540f, 246f)); Run(new Vector2(1281f, 478f), new Vector2(1392f, 470f), new Vector2(1505f, 470f));
            Run(new Vector2(1505f, 470f), new Vector2(1512f, 560f), new Vector2(1528f, 640f), Beside(0, -1, 14f)); for (int i = 0; i < 3; i++) Run(Beside(i, 1, 14f), Beside(i + 1, -1, 14f));
            Run(Beside(3, 1, 14f), new Vector2(1998f, -118f), new Vector2(1944f, -210f), new Vector2(1944f, -330f)); Run(new Vector2(1540f, 246f), new Vector2(1552f, 170f), new Vector2(1596f, 88f), new Vector2(1656f, 20f), new Vector2(1656f, -140f), new Vector2(1656f, -330f));
            pile.Make(p, "Pickets", "Street/Pickets", At(M, Level)); _l.Say($"fences: {n} panels");
        }

        private static void Bounds_(Transform p)
        {
            void Wall(params Vector2[] way) { for (int i = 0; i + 1 < way.Length; i++) { Vector2 a = way[i], b = way[i + 1], m = (a + b) * 0.5f; float len = Vector2.Distance(a, b); Solid(p, At(m, Level + 170f), V(6f, 400f, len + 5f), Quaternion.LookRotation(At(b - a, 0f)), "Wall"); } }
            var round = new List<Vector2> { new Vector2(1323f, 249f), new Vector2(1440f, 246f), new Vector2(1537f, 242f), new Vector2(1549f, 168f), new Vector2(1593f, 85f), new Vector2(1652f, 18f), new Vector2(1652f, -318f), new Vector2(1948f, -318f), new Vector2(1948f, -208f), new Vector2(2002f, -121f) };
            for (int i = 3; i >= 0; i--) round.AddRange(new[] { Beside(i, 1, 18f), Corner(i, 1, 330f), Corner(i, -1, 330f), Beside(i, -1, 18f) });
            Wall(round.Concat(new[] { new Vector2(1524f, 641f), new Vector2(1508f, 561f), new Vector2(1501f, 474f), new Vector2(1392f, 474f), new Vector2(1279f, 482f) }).ToArray());
        }

        private static void Green(Transform p)
        {
            var rng = new System.Random(31); float R(float a, float b) => Mathf.Lerp(a, b, (float)rng.NextDouble());
            void Plant(string model, float x, float z, float size, bool solid) { GameObject g = Model(p, model, new Vector3(x, 0f, z), V(0f, R(0f, 360f), 0f), size, false); foreach (Renderer r in g.GetComponentsInChildren<Renderer>()) r.sharedMaterials = r.sharedMaterials.Select(_k.Worn).ToArray(); foreach (Collider c in g.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c); Bounds b = Seen(g); g.transform.position += Vector3.up * (GroundAt(x, z) - 1.4f - (solid ? g.transform.position.y - 1.5f : b.min.y)); }
            string[] bush = { "TFF_Bush_01A", "TFF_Bush_03A", "TFF_Bush_03C" }; int i = 0;
            foreach (var (x, z) in new[] { (1452f, 452f), (1486f, 456f), (1530f, 455f), (1452f, 262f), (1512f, 258f), (1536f, 560f), (1560f, 640f), (1574f, 150f), (1622f, 70f), (1672f, -40f), (1676f, -190f), (1928f, -190f) }) Plant(bush[i++ % 3], x, z, R(13f, 18f), false);
            for (int h = 0; h < 4; h++) foreach (int side in new[] { -1, 1 }) { Vector2 c = Corner(h, side, -16f); Vector3 q = Vector3.Lerp(At(c, 0f), At(M, 0f), 0.02f); Plant(bush[i++ % 3], q.x, q.z, R(12f, 16f), false); }
        }

        static partial void Places(Action<string, Action<Transform>> step);
    }
}
#endif
