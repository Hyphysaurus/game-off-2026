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
    /// D-0581: the treehouse in the big oak by the garden gate, for both sizes. Life size climbs the rope ladder. The toy goes up the old way: the
    /// boards that were nailed to the trunk before there was a ladder (two hang on by one nail), thrown from one to the next by the mushrooms that
    /// grow on them, past the wasps, and out through the hatch. Up there: the clubhouse with its treasure shelves, and the zipline over the fence
    /// to the street, one line for each size. A crow sits by it.
    /// Everything stands under "Treehouse (D-0581)" and is built again as written here; two trees of the grounds step aside for it.
    /// </summary>
    public static class TreehouseLander
    {
        private const string Tag = "[Treehouse]", RootName = "Treehouse (D-0581)", Menu = "Shift Jam/House/Treehouse/";
        internal static readonly Vector3 Foot = new Vector3(1155f, -160.7f, 430f);
        /// <summary>The deck's top over the oak's foot.</summary>
        internal const float Deck = 142f;
        /// <summary>D-0633: from step to step where the spring shoes are the way up (here, and the kitchen's tins). All other moves together end at 4.6 (MovementSettings, Most Up),
        /// and the body still gets over an edge 0.3 higher than that; the shoes get up 5.4.</summary>
        internal const float ShoeStep = 5.1f;
        internal const float TopShelf = 8f * ShoeStep;
        private const float Yaw = 15f, Size = 36f;

        private static MiniGameLanding _l; private static GroundsKit _k; private static MeshCollider _bark; private static Material _sawn, _paper, _dark, _boards, _old, _hay;

        /// <summary>A point by its place over the oak's foot.</summary>
        private static Vector3 T(float x, float h, float z) => Foot + new Vector3(x, h, z);

        [MenuItem(Menu + "Build It Again (D-0581)")] public static void LandMenu() => Debug.Log(Land());

        /// <summary>All of it, or only the parts named (the others stay as they stand).</summary>
        public static string Land(params string[] only)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Tag + " not while playing.";
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != MiniGameLanding.ScenePath) { if (!Application.isBatchMode) return Tag + " Greybox is not the open scene: nothing done."; scene = EditorSceneManager.OpenScene(MiniGameLanding.ScenePath, OpenSceneMode.Single); }
            else if (scene.isDirty && !Application.isBatchMode) return Tag + " Greybox has unsaved changes: nothing done (save or revert them first).";
            _l = new MiniGameLanding("Treehouse"); _k = GroundsBuilder.Standing(scene); if (_k == null) return Tag + " the grounds do not stand.";
            Begin(_l, "treehouse");
            _sawn = _k.Plain("Treehouse_Sawn", new Color(0.87f, 0.7f, 0.45f)); _paper = _k.Plain("Treehouse_WaspPaper", new Color(0.74f, 0.67f, 0.55f)); _dark = _k.Plain("Treehouse_Dark", new Color(0.09f, 0.07f, 0.06f));
            _boards = Wood("Treehouse_Boards", new Color(1.85f, 1.6f, 1.3f)); _old = Wood("Treehouse_OldBoards", new Color(2.7f, 2.5f, 2.15f)); _hay = _k.Plain("Treehouse_Hay", new Color(0.62f, 0.47f, 0.2f));
            GameObject root = scene.GetRootGameObjects().FirstOrDefault(g => g.name == RootName); bool some = only != null && only.Length > 0 && root != null;
            if (!some) { foreach (GameObject old in scene.GetRootGameObjects().Where(g => g.name == RootName).ToList()) Object.DestroyImmediate(old); root = new GameObject(RootName); SceneManager.MoveGameObjectToScene(root, scene); }
            Transform p = root.transform;
            void Step(string what, Action<Transform> build) { if (some) { if (!only.Contains(what)) return; Transform had = p.Find(what); if (had != null) { SameCoins(had); Object.DestroyImmediate(had.gameObject); } } Transform t = Child(p, what, Foot); try { build(t); Physics.SyncTransforms(); } catch (Exception e) { _l.Fail(what + ": " + e); } }
            Step("Neighbours", _ => Neighbours());
            Step("Oak", Oak); Step("Deck", Floor); Step("Railing", Railing); Step("Clubhouse", Clubhouse); Step("Rope ladder", Ladder); Step("Old way up", OldWay); Step("Treasure shelves", Shelves); Step("Ziplines", Lines);
            int one = 0; foreach (Transform t in p) if (!some || only.Contains(t.name)) one += MeshPile.Merge(t, "Treehouse/Small " + t.name, q => q.name.StartsWith("Loose board")); _l.Say($"{one} small things drawn as {p.childCount} at most; {MeshPile.LightBees()}");
            _l.Star("tree-climb", "Up the old oak", "Garden"); _l.Star("tree-club", "The clubhouse", "Garden"); _l.Star("tree-shelf", "The top shelf", "Garden"); _l.Star("tree-zip", "Over the fence", "Garden");
            var far = root.GetComponent<MiniGameFar>(); if (far == null) far = root.AddComponent<MiniGameFar>(); _l.Set(far, ("most", 620f), ("always", p.Cast<Transform>().Where(t => new[] { "Neighbours", "Oak", "Deck", "Railing", "Clubhouse", "Rope ladder" }.Contains(t.name)).ToArray()));   // from the house only what is seen of it from there
            Physics.SyncTransforms(); _l.Say($"{CoinsLaid} coins, {root.GetComponentsInChildren<Renderer>(true).Length} drawn things, {root.GetComponentsInChildren<Collider>(true).Length} solids and triggers");
            if (_l.Ok) { EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets(); }
            return Tag + (_l.Ok ? " LANDED and saved.\n" : " FAILED, the scene was not saved.\n") + _l.Log;
        }

        /// <summary>The planks' own atlas, lighter: up in the crown they stand in the shade.</summary>
        private static Material Wood(string name, Color light)
        {
            string path = GroundsKit.MaterialFolder + "/" + name + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path); Material from = _k.Worn(MeshPile.Of(MeshPile.Prefab("TAI_Plank_01A"))[0].wears[0]);
            if (m == null) { m = new Material(from) { name = name }; AssetDatabase.CreateAsset(m, path); } else m.CopyPropertiesFromMaterial(from);
            m.SetColor("_BaseColor", light); EditorUtility.SetDirty(m); return m;
        }

        // ---------- the trees that stood in its way ----------

        /// <summary>A tree of the grounds moved over, its foot as deep in the ground as before; found again where it was moved to.</summary>
        internal static void Aside(GroundsKit k, MiniGameLanding l, string group, string tree, Vector2 from, Vector2 to, float size = 0f)
        {
            Transform area = k.root.Find(group); if (area == null) { l.Say("no " + group); return; }
            Transform At(Vector2 p) => area.Cast<Transform>().Where(t => t.name.StartsWith(tree) && Vector2.Distance(new Vector2(t.position.x, t.position.z), p) < 12f).FirstOrDefault();
            Transform t = At(from); if (t == null) { l.Say(tree + (At(to) != null ? " already stands aside" : $" is not at {from:F0}")); return; }
            float deep = t.position.y - k.GroundAt(from.x, from.y); if (size > 0f) { deep *= size / t.localScale.x; t.localScale = Vector3.one * size; }
            t.position = new Vector3(to.x, k.GroundAt(to.x, to.y) + deep, to.y); l.Say($"{tree} from {from:F0} to {to:F0}");
        }

        private static void Neighbours()
        {
            Aside(_k, _l, "Greenery", "TFF_Oak_Tree_01C", new Vector2(1364f, 514f), new Vector2(1478f, 676f));
            Aside(_k, _l, "Pond Woods", "TFF_Birch_Tree_02A", new Vector2(981f, 476f), new Vector2(874f, 492f), 56f);
            Aside(_k, _l, "Pond Woods", "TFF_Aspen_Tree_01A", new Vector2(984f, 353f), new Vector2(951f, 340f));
            Aside(_k, _l, "Pond Woods", "TFF_Birch_Tree_01A", new Vector2(974f, 629f), new Vector2(962f, 668f));
            Aside(_k, _l, "Pond Woods", "TFF_Oak_Tree_01C", new Vector2(962f, 538f), new Vector2(929f, 526f));   // a branch of it grew into the clubhouse
        }

        // ---------- the oak ----------

        private static void Oak(Transform p)
        {
            GameObject pf = MeshPile.Prefab("TFF_Oak_Tree_01A"); var (mesh, own, wears) = MeshPile.Of(pf).OrderByDescending(m => m.mesh.vertexCount).First();
            Matrix4x4 at = Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(0f, Yaw, 0f), Vector3.one * Size) * own; Vector3[] v = mesh.vertices.Select(at.MultiplyPoint3x4).ToArray(), n = mesh.normals.Select(q => at.MultiplyVector(q).normalized).ToArray(); Vector2[] uv = mesh.uv;
            int wood = Enumerable.Range(0, mesh.subMeshCount).First(i => !wears[Mathf.Min(i, wears.Length - 1)].name.Contains("Vegetation")), leaves = Enumerable.Range(0, mesh.subMeshCount).First(i => i != wood);
            int[] bark = mesh.GetTriangles(wood), leaf = mesh.GetTriangles(leaves);

            // corners that lie in one place are one corner
            var one = new Dictionary<Vector3Int, int>(); var weld = new int[v.Length]; for (int i = 0; i < v.Length; i++) { Vector3Int c = Vector3Int.RoundToInt(v[i] * 8f); if (!one.TryGetValue(c, out int id)) one[c] = id = i; weld[i] = id; }
            var next = new Dictionary<int, HashSet<int>>(); void Join(int a, int b) { if (!next.TryGetValue(a, out HashSet<int> s)) next[a] = s = new HashSet<int>(); s.Add(b); }
            for (int i = 0; i < bark.Length; i += 3) for (int k = 0; k < 3; k++) { int a = weld[bark[i + k]], b = weld[bark[i + (k + 1) % 3]]; Join(a, b); Join(b, a); }

            // three low branches sawn off, for room to walk up there: everything beyond the cut, from the branch's tip back to it
            var gone = new HashSet<int>(); var stumps = new List<(Vector3 at, Vector3 way, float r)>();
            foreach (var (cut, dir, tip) in new[] { (V(30.5f, 160.5f, -12.2f), V(0.49f, 0f, -0.87f), V(64f, 227f, -88f)), (V(-24f, 151.3f, -28.8f), V(-0.74f, -0.17f, -0.65f), V(-61f, 178f, -55f)), (V(-24f, 186f, -28.2f), V(-0.76f, 0.53f, -0.36f), V(-87f, 227f, -62f)) })
            {
                Vector3 way = dir.normalized; int start = next.Keys.OrderBy(i => (v[i] - tip).sqrMagnitude).First(); var open = new Queue<int>(); open.Enqueue(start); var part = new HashSet<int> { start };
                while (open.Count > 0) foreach (int b in next[open.Dequeue()]) if (!part.Contains(b) && Vector3.Dot(v[b] - cut, way) > 0f) { part.Add(b); open.Enqueue(b); }
                // the ring next to the cut is drawn back onto it
                var ring = new List<Vector3>(); for (int i = 0; i < bark.Length; i += 3) { bool[] b = { part.Contains(weld[bark[i]]), part.Contains(weld[bark[i + 1]]), part.Contains(weld[bark[i + 2]]) }; if (b.All(q => q) || !b.Any(q => q)) continue; for (int k = 0; k < 3; k++) if (b[k]) { Vector3 q = v[weld[bark[i + k]]]; ring.Add(q - way * Vector3.Dot(q - cut, way)); } }
                Vector3 mid = ring.Aggregate(Vector3.zero, (a, b) => a + b) / Mathf.Max(1, ring.Count); stumps.Add((mid, way, ring.Average(q => Vector3.Distance(q, mid)))); _l.Say($"sawn off: a branch of {part.Count} corners at {mid:F0}, {stumps.Last().r:F1} thick");
                for (int i = 0; i < v.Length; i++) if (part.Contains(weld[i]) && next[weld[i]].Any(b => !part.Contains(b))) { Vector3 q = v[weld[i]]; v[i] = q - way * Vector3.Dot(q - cut, way); }
                gone.UnionWith(part);
            }
            var keeps = new List<int>(); for (int i = 0; i < bark.Length; i += 3) if (!(gone.Contains(weld[bark[i]]) && gone.Contains(weld[bark[i + 1]]) && gone.Contains(weld[bark[i + 2]]))) keeps.AddRange(new[] { bark[i], bark[i + 1], bark[i + 2] });

            // leaves: none in the house, in the ladder's or the lines' way, none left hanging where a branch was
            var tuft = new Dictionary<int, int>(); int Root(int i) { while (tuft.TryGetValue(i, out int up) && up != i) i = up; return i; }
            for (int i = 0; i < leaf.Length; i++) if (!tuft.ContainsKey(weld[leaf[i]])) tuft[weld[leaf[i]]] = weld[leaf[i]];
            for (int i = 0; i < leaf.Length; i += 3) for (int k = 1; k < 3; k++) { int a = Root(weld[leaf[i]]), b = Root(weld[leaf[i + k]]); if (a != b) tuft[a] = b; }
            var boxes = new Dictionary<int, Bounds>(); foreach (int i in leaf) { int r = Root(weld[i]); if (boxes.TryGetValue(r, out Bounds b)) { b.Encapsulate(v[i]); boxes[r] = b; } else boxes[r] = new Bounds(v[i], Vector3.zero); }
            Bounds Room(float x0, float x1, float h0, float h1, float z0, float z1) { var b = new Bounds(); b.SetMinMax(V(x0, h0, z0), V(x1, h1, z1)); return b; }
            Bounds[] free = { Room(-122f, 76f, 138f, 214f, -64f, 60f), Room(-124f, -20f, 138f, 238f, -34f, 64f), Room(60f, 230f, 100f, 226f, -44f, 40f), Room(-20f, 40f, 60f, 210f, -100f, -56f) }; Vector3[] stays = keeps.Select(i => v[i]).Where(q => q.y > 120f).ToArray();
            var out_ = new HashSet<int>(boxes.Where(b => free.Any(f => Vector3.Scale(b.Value.size, new Vector3(0.5f, 0.6f, 0.5f)) is Vector3 s && f.Intersects(new Bounds(b.Value.center, s))) || b.Value.center.y < 216f && stays.Min(q => (q - b.Value.center).sqrMagnitude) > 52f * 52f).Select(b => b.Key));
            int[] green = Enumerable.Range(0, leaf.Length / 3).Where(i => !out_.Contains(Root(weld[leaf[i * 3]]))).SelectMany(i => new[] { leaf[i * 3], leaf[i * 3 + 1], leaf[i * 3 + 2] }).ToArray();
            _l.Say($"leaves: {out_.Count} of {boxes.Count} tufts out of the way");

            Mesh Cut(string name, params int[][] parts)
            {
                var to = new Dictionary<int, int>(); var pts = new List<Vector3>(); var ns = new List<Vector3>(); var us = new List<Vector2>(); var m = new Mesh();
                int[][] all = parts.Select(part => part.Select(i => { if (!to.TryGetValue(i, out int j)) { to[i] = j = pts.Count; pts.Add(v[i]); ns.Add(n[i]); us.Add(uv[i]); } return j; }).ToArray()).ToArray();
                m.SetVertices(pts); m.SetNormals(ns); m.SetUVs(0, us); m.subMeshCount = all.Length; for (int i = 0; i < all.Length; i++) m.SetTriangles(all[i], i); m.RecalculateBounds(); return MeshPile.Save(m, name);
            }
            var tree = new GameObject("The oak", typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider)); tree.transform.SetParent(p, false); tree.transform.position = Foot;
            tree.GetComponent<MeshFilter>().sharedMesh = Cut("Treehouse/Oak", keeps.ToArray(), green); tree.GetComponent<MeshRenderer>().sharedMaterials = new[] { _k.Worn(wears[wood]), _k.Worn(wears[leaves]) };
            _bark = tree.GetComponent<MeshCollider>(); _bark.sharedMesh = Cut("Treehouse/Oak bark", keeps.ToArray());
            foreach (var (mid, way, r) in stumps) Shape(PrimitiveType.Cylinder, p, "Sawn off", Foot + mid + way * 0.05f, Quaternion.FromToRotation(Vector3.up, way), new Vector3(r * 2.1f, 0.18f, r * 2.1f), _sawn, false);
        }

        // ---------- the deck ----------

        /// <summary>Where a board of the deck lies, by the board's middle x: around the trunk and the hatch (measured from the oak as it stands).</summary>
        private static IEnumerable<(float from, float to)> Runs(int board)
        {
            switch (board)
            {
                case 8: yield return (-60f, -28f); yield return (24f, 58f); break;                  // the hatch: -10..24
                case 9: yield return (-60f, -28f); yield return (-11f, 0.5f); yield return (45.5f, 58f); break;
                case 10: yield return (-60f, -4f); yield return (45f, 58f); break;
                case 11: yield return (-60f, -1f); yield return (28.5f, 58f); break;
                default: yield return (-60f, 58f); break;
            }
        }
        private static float BoardX(int i) => -109.7f + 12.6f * i;

        private static void Plank(MeshPile pile, GameObject model, Vector3 a, Vector3 b, float wide, float thick, Vector3 face) => pile.Fit(model, (a + b) * 0.5f, Quaternion.LookRotation(b - a, face), V(wide, thick, (b - a).magnitude));

        private static void Floor(Transform p)
        {
            var pile = new MeshPile(_ => _boards); var rng = new System.Random(11); float R(float a) => ((float)rng.NextDouble() * 2f - 1f) * a; GameObject[] wood = { MeshPile.Prefab("TAI_Plank_01A"), MeshPile.Prefab("TAI_Plank_02A") };
            Transform solid = Child(p, "Boards to stand on", Foot);
            for (int i = 0; i < 15; i++) foreach (var (from, to) in Runs(i))
                {
                    float x = BoardX(i); Plank(pile, wood[rng.Next(2)], T(x + R(0.15f), Deck - 1.45f + R(0.12f), from + R(1.4f)), T(x + R(0.15f), Deck - 1.45f + R(0.12f), to + R(1.4f)), 12.35f, 2.8f, Vector3.up);
                    Solid(solid, T(x, Deck - 1.4f, (from + to) * 0.5f), V(12.6f, 2.8f, to - from));
                }
            // what carries it: two long beams and a cross one, and struts from the trunk
            foreach (float z in new[] { -42f, 47f }) { Plank(pile, wood[1], T(-117f, Deck - 6.2f, z), T(74f, Deck - 6.2f, z), 7f, 6.6f, Vector3.up); Solid(solid, T(-21.5f, Deck - 6.2f, z), V(191f, 6.6f, 7f)); }
            Plank(pile, wood[0], T(-66f, Deck - 12.4f, -50f), T(-66f, Deck - 12.4f, 54f), 6f, 6f, Vector3.up); Plank(pile, wood[0], T(47f, Deck - 12.4f, -50f), T(47f, Deck - 12.4f, 54f), 6f, 6f, Vector3.up);
            foreach (var (from, to) in new[] { (T(-11f, 82f, 20f), T(-64f, Deck - 15f, 47f)), (T(4f, 80f, 0f), T(46f, Deck - 15f, -40f)), (T(3f, 80f, 20f), T(46f, Deck - 15f, 45f)) }) { Plank(pile, wood[rng.Next(2)], from, to, 5.6f, 5.6f, Vector3.up); Solid(p, (from + to) * 0.5f, V(5.4f, 5.4f, (to - from).magnitude), Quaternion.LookRotation(to - from), "Strut"); }
            foreach (float z in new[] { -42f, 47f }) { Vector3 foot = T(-101f, 0f, z + R(3f)); foot.y = _k.GroundAt(foot.x, foot.z) - 4f; Vector3 head = T(-98f, Deck - 9.5f, z); Plank(pile, wood[rng.Next(2)], foot, head, 8f, 7.4f, Vector3.right); Solid(p, (foot + head) * 0.5f, V(7.6f, 7.2f, (head - foot).magnitude), Quaternion.LookRotation(head - foot, Vector3.right), "Post"); }
            pile.Make(p, "Boards", "Treehouse/Deck", Foot);

            // where a toy that falls comes back to: by the hatch
            BoxCollider here = Touch(p, "Toy's way back (deck)", T(-26f, Deck + 3f, 6f), V(20f, 8f, 40f)); Transform stand = Child(p, "Stands", T(-24f, Deck + 0.4f, 8f)); stand.rotation = Quaternion.Euler(0f, 180f, 0f);
            _l.Set(here.gameObject.AddComponent<Checkpoint>(), ("anySize", false), ("requiredSize", ShiftSize.Toy), ("repeat", true), ("point", stand));
        }

        private static void Railing(Transform p)
        {
            var pile = new MeshPile(_ => _boards); var rng = new System.Random(5); float R(float a) => ((float)rng.NextDouble() * 2f - 1f) * a; GameObject[] wood = { MeshPile.Prefab("TAI_Plank_01A"), MeshPile.Prefab("TAI_Plank_02A") }; Transform solid = Child(p, "Rails", Foot);
            void Post(float x, float z, float tall) { Plank(pile, wood[rng.Next(2)], T(x, Deck - 5f, z), T(x + R(0.7f), Deck + tall, z + R(0.7f)), 4.2f, 4f, Vector3.right); Solid(solid, T(x, Deck + tall * 0.5f, z), V(4f, tall, 4f)); }
            void Rail(Vector2 a, Vector2 b)   // two rails: a toy walks under the lower one, life size leans on the upper
            {
                Vector3 across = new Vector3(b.y - a.y, 0f, a.x - b.x).normalized;
                foreach (float h in new[] { 18f, 32f }) { Plank(pile, wood[rng.Next(2)], T(a.x, Deck + h + R(1.2f), a.y), T(b.x, Deck + h + R(1.2f), b.y), 5f, 1.7f, across); Vector2 m = (a + b) * 0.5f, d = b - a; Solid(solid, T(m.x, Deck + h, m.y), V(Mathf.Abs(d.x) + 2f, 5f, Mathf.Abs(d.y) + 2f)); }
            }
            // north, east with the way out to the lines, south with the ladder's gap, and before the clubhouse
            foreach (var (x, z) in new[] { (-27f, 57f), (22f, 57f), (71f, 57f), (71f, 27f), (71f, -16f), (71f, -59f), (25f, -59f), (-7f, -59f), (-61f, -59f), (-115f, -59f), (-115f, -26f) }) Post(x, z, 35f);
            Rail(new Vector2(-27f, 57f), new Vector2(22f, 57f)); Rail(new Vector2(22f, 57f), new Vector2(71f, 57f)); Rail(new Vector2(71f, 57f), new Vector2(71f, 27f)); Rail(new Vector2(71f, -16f), new Vector2(71f, -59f));
            Rail(new Vector2(71f, -59f), new Vector2(25f, -59f)); Rail(new Vector2(-7f, -59f), new Vector2(-61f, -59f)); Rail(new Vector2(-61f, -59f), new Vector2(-115f, -59f)); Rail(new Vector2(-115f, -59f), new Vector2(-115f, -26f));
            pile.Make(p, "Posts and rails", "Treehouse/Railing", Foot);
        }

        // ---------- the clubhouse ----------

        private const float West = -114f, East = -28f, South = -24f, North = 54f, Ridge = 98f, RidgeZ = 15f;
        private static float RoofAt(float z) => Ridge - Mathf.Abs(z - RidgeZ) * 0.5f;

        private static void Clubhouse(Transform p)
        {
            var pile = new MeshPile(_ => _boards); var rng = new System.Random(23); float R(float a) => ((float)rng.NextDouble() * 2f - 1f) * a; GameObject[] wood = { MeshPile.Prefab("TAI_Plank_01A"), MeshPile.Prefab("TAI_Plank_02A") }; Transform solid = Child(p, "Walls to bump into", Foot);
            void Up(float x, float z, float from, float to, Vector3 face, bool rough = true) { if (to - from > 3f) Plank(pile, wood[rng.Next(2)], T(x + R(0.3f), Deck + from, z + R(0.3f)), T(x + R(0.8f), Deck + to + (rough ? R(1.6f) : 0f), z + R(0.8f)), 12.9f, 2.6f, face); }
            // west: a window over the woods; east: a gap where the oak's own branch comes in; north: closed, for the shelves; south: open
            for (int i = 0; i < 6; i++)
            {
                float z = South + 13f * (i + 0.5f), top = RoofAt(z) - 2f;
                if (i == 2 || i == 3) { Up(West, z, 0f, 36f, Vector3.right); Up(West, z, 60f, top, Vector3.right); } else Up(West, z, 0f, top, Vector3.right);
                if (i == 1) { Up(East, z, 0f, 49f, Vector3.right); Up(East, z, 67f, top, Vector3.right); } else Up(East, z, 0f, top, Vector3.right);
            }
            for (int i = 0; i < 7; i++) Up(West + 12.3f * (i + 0.5f), North, 0f, RoofAt(North) - 1f, Vector3.forward);
            Up(West + 6.5f, South, 0f, 41f, Vector3.forward); Up(West + 19f, South, 0f, 38f, Vector3.forward);
            foreach (float x in new[] { West, East }) Plank(pile, wood[1], T(x, Deck, South), T(x, Deck + RoofAt(South), South), 5f, 5f, Vector3.right);
            Plank(pile, wood[1], T(West - 4f, Deck + RoofAt(South) - 3.5f, South), T(East + 4f, Deck + RoofAt(South) - 3.5f, South), 5f, 4f, Vector3.up); Plank(pile, wood[1], T(West - 8f, Deck + Ridge - 2.5f, RidgeZ), T(East + 9f, Deck + Ridge - 2.5f, RidgeZ), 4.5f, 5f, Vector3.up);
            foreach (float y in new[] { 34f, 61.5f }) Plank(pile, wood[0], T(West - 1.6f, Deck + y, 0f), T(West - 1.6f, Deck + y, 30f), 3.4f, 5.5f, Vector3.up);   // the window's sill and lintel
            float hs = RoofAt(South), hn = RoofAt(North);
            Solid(solid, T(West, Deck + 17f, 15f), V(3f, 34f, 78f)); Solid(solid, T(West, Deck + 48f, -11f), V(3f, 28f, 26f)); Solid(solid, T(West, Deck + 48f, 41f), V(3f, 28f, 26f)); Solid(solid, T(West, Deck + 77f, 15f), V(3f, 30f, 78f));
            Solid(solid, T(East, Deck + 24.5f, 15f), V(3f, 49f, 78f)); Solid(solid, T(East, Deck + 58f, -17.5f), V(3f, 18f, 13f)); Solid(solid, T(East, Deck + 58f, 28f), V(3f, 18f, 52f)); Solid(solid, T(East, Deck + 79f, 15f), V(3f, 24f, 78f));
            Solid(solid, T((West + East) * 0.5f, Deck + hn * 0.5f, North), V(East - West, hn, 3f)); Solid(solid, T(West + 12.5f, Deck + 19.5f, South), V(25f, 39f, 3f)); Solid(solid, T(East, Deck + hs * 0.5f, South), V(5f, hs, 5f)); Solid(solid, T((West + East) * 0.5f, Deck + hs - 3.5f, South), V(East - West + 8f, 4f, 5f));

            // the roof: boards down both sides, laid over each other, not one of them straight
            float slope = Mathf.Atan(0.5f) * Mathf.Rad2Deg;
            foreach (int side in new[] { -1, 1 })
            {
                Vector3 down = new Vector3(0f, -0.5f, side).normalized, face = new Vector3(0f, 1f, side * 0.5f).normalized; Vector3 top = T(0f, Deck + Ridge + 1.5f, RidgeZ);
                for (int i = 0; i < 9; i++) { float x = West - 5.5f + 11.8f * i, len = 57f + R(3f); Vector3 a = top + V(x + R(0.6f), i % 2 * 1.3f, 0f) + down * -1.5f, b = top + V(x + R(1.6f), i % 2 * 1.3f - 0.4f, 0f) + down * len; Plank(pile, wood[rng.Next(2)], a, b, 13.2f, 2.2f, face); }
                Vector3 mid = top + V((West + East) * 0.5f, 0.6f, 0f) + down * 28f; Solid(p, mid, V(108f, 3.4f, 58f), Quaternion.LookRotation(down, face), "Roof");
            }
            pile.Make(p, "Walls and roof", "Treehouse/Clubhouse", Foot);

            // its flag, the lantern on the branch that comes through the wall, and what lies about
            Vector3 pole = T(West + 3f, Deck + Ridge - 4f, RidgeZ); Rod(p, "Flag pole", pole, pole + Vector3.up * 42f, 1.5f, _wood); Ball(p, "Knob", pole + Vector3.up * 42.6f, 2.6f, _gold);
            GameObject flag = Model(p, "TAI_Flag_01A", pole + Vector3.up * 40f, V(0f, 90f, 0f), 20f, false); Bounds f = Seen(flag); flag.transform.position += pole + Vector3.up * 41f - new Vector3(f.max.x, f.max.y, f.center.z);
            var lamp = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Art/Garden/StormLantern.prefab"); if (lamp != null) { var g = (GameObject)PrefabUtility.InstantiatePrefab(lamp, p); g.name = "Lantern"; g.transform.position = T(-40f, 205f, -4f); Bounds b = Seen(g); g.transform.position += T(-40f, 203f, -4f) - new Vector3(b.center.x, b.max.y, b.center.z); foreach (Collider c in g.GetComponentsInChildren<Collider>()) c.enabled = false; }
            GameObject rug = Model(p, "TFP_Rug_02A", T(-72f, Deck + 0.15f, 14f), V(0f, 8f, 0f), 1f, false); Bounds rb = Seen(rug); rug.transform.localScale *= 46f / Mathf.Max(rb.size.x, rb.size.z);
            void Lies(string model, float x, float z, float yaw, float size, bool solidToo = true) { GameObject g = Model(p, model, T(x, Deck, z), V(0f, yaw, 0f), size, solidToo); Bounds b = Seen(g); g.transform.position += Vector3.up * (Foot.y + Deck - b.min.y); foreach (Renderer r in g.GetComponentsInChildren<Renderer>()) r.sharedMaterials = r.sharedMaterials.Select(_k.Worn).ToArray(); }
            Lies("TAI_Wood_Crate_01A", -100f, 14f, 6f, 17f); Lies("TAI_Spyglass_01A", 52f, 44f, 70f, 34f, false); Lies("TFP_Pillow_01B", -54f, 6f, 24f, 34f); Lies("TFP_Pillow_02C", -88f, -2f, -30f, 32f); Lies("TAI_Wood_Barrel_01A", -96f, -44f, 12f, 21f); Lies("Rope_Pile_1A", 38f, -46f, 30f, 28f, false);

            // life size: up the ladder and in
            Transform goal = Child(p, "Goal (life size)", T(-78f, Deck + 38f, 18f)); Star(goal, "tree-club", goal.position); YardStar star = goal.GetComponentInChildren<YardStar>(); _l.Set(star, ("toyOnly", false)); Wide(goal, 9f, true); star.transform.localScale = Vector3.one * 3.2f; goal.GetComponentInChildren<SphereCollider>().radius = 3f;
        }

        // ---------- life size's way up ----------

        /// <summary>How far over the boards the climb ends (D-0636; it was 3: the hands took hold of air, and the body dropped on to the deck).</summary>
        private const float LadderOver = 0.4f;

        /// <summary>Only the ladder's end, in the scene as it stands.</summary>
        [MenuItem("Shift Jam/House/Garden/Treehouse Ladder: Hands On The Boards (D-0636)")]
        public static void LadderEnd()
        {
            var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Game/Scenes/Greybox.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
            HandLine line = Object.FindObjectsByType<HandLine>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(h => h.name == "Rope ladder" && h.transform.root.name.StartsWith("Treehouse"));
            if (line == null) { Debug.LogError("[Ladder] FAILED: no rope ladder in the treehouse"); return; }
            Physics.SyncTransforms(); var so = new SerializedObject(line); SerializedProperty way = so.FindProperty("way"); Transform t = line.transform; Vector3 last = t.TransformPoint(way.GetArrayElementAtIndex(way.arraySize - 1).vector3Value);
            if (!Physics.Raycast(last + Vector3.up * 5f, Vector3.down, out RaycastHit deck, 20f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) { Debug.LogError("[Ladder] FAILED: no boards at its end"); return; }
            for (int i = 1; i < way.arraySize; i++) { Vector3 at = t.TransformPoint(way.GetArrayElementAtIndex(i).vector3Value); at.y = deck.point.y + LadderOver; way.GetArrayElementAtIndex(i).vector3Value = t.InverseTransformPoint(at); }
            so.ApplyModifiedPropertiesWithoutUndo(); UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene); UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
            Debug.Log($"[Ladder] boards ({deck.collider.name}) at {deck.point.y:F2}; the climb ended {last.y - deck.point.y:F2} over them, now {LadderOver}. saved");
        }

        private static void Ladder(Transform p)
        {
            const float x = 9f, z = -63.6f; Transform t = Child(p, "Rope ladder", T(x, 0f, z)); var rng = new System.Random(3);
            foreach (float side in new[] { -11f, 11f }) { Rod(t, "Rope", T(x + side, 2f, z), T(x + side, Deck + 1.2f, z), 1.1f, _cord); Rod(t, "Rope", T(x + side, Deck + 1.2f, z), T(x + side, Deck + 1.2f, -50f), 1.1f, _cord); Ball(t, "Knot", T(x + side, Deck + 1.4f, -50f), 2.6f, _cord); }
            for (float h = 9f; h < Deck - 4f; h += 13.2f) Rod(t, "Rung", T(x - 12.4f, h + (float)rng.NextDouble(), z), T(x + 12.4f, h + (float)rng.NextDouble(), z), 2.3f, _wood);
            var line = t.gameObject.AddComponent<HandLine>(); float stand = z - 12.4f; Vector3 On(float h, float at) => t.InverseTransformPoint(T(x, h, at));
            _l.Set(line, ("kind", HandLine.Kind.Ladder), ("way", new[] { On(0.6f, stand), On(Deck + LadderOver, stand), On(Deck + LadderOver, -42f) }), ("toy", false), ("lifeSize", true), ("prompt", "Climb the ladder"), ("wrongSize", "The rungs are far apart for me. There are old boards on the trunk..."), ("howTitle", ""), ("how", ""), ("speed", 1.5f),
                ("takes", Sound("Hook_Rope_Creak_01")), ("stops", Sound("Hook_Rope_Creak_02")));
            Touch(t, "At the foot", T(x, 26f, stand - 4f), V(34f, 56f, 34f)); Touch(t, "At the top", T(x, Deck + 28f, -44f), V(30f, 60f, 30f));
        }

        // ---------- the toy's way up ----------

        private static readonly (float h, float x, float z)[] Trunk = { (0f, -0.5f, 2f), (20f, 0f, 8f), (40f, 0.5f, 13.5f), (60f, -4f, 13f), (80f, -7f, 11.5f), (100f, -5.5f, 4.5f), (112f, -3f, 3f), (130f, 4f, 10f) };
        private static Vector3 Middle(float h) { for (int i = 1; i < Trunk.Length; i++) if (h <= Trunk[i].h || i == Trunk.Length - 1) { var a = Trunk[i - 1]; var b = Trunk[i]; float k = Mathf.InverseLerp(a.h, b.h, h); return T(Mathf.Lerp(a.x, b.x, k), h, Mathf.Lerp(a.z, b.z, k)); } return T(0f, h, 0f); }

        private static void OldWay(Transform p)
        {
            Physics.SyncTransforms(); var rng = new System.Random(9); float R(float a) => ((float)rng.NextDouble() * 2f - 1f) * a; GameObject[] wood = { MeshPile.Prefab("TAI_Plank_01A"), MeshPile.Prefab("TAI_Plank_02A") };
            // (the fourth hangs lower: the oak bulges out over the third's mushroom, that jump has the least air)
            // how high each board is, how far round the trunk (yaw from its middle), and at which end its mushroom grows
            (float h, float yaw, int end)[] boards = { (16f, 226f, 1), (32f, 216f, -1), (48f, 236f, 1), (61.5f, 225f, -1), (78f, 236f, 1), (96f, 226f, -1), (111f, 249f, 1), (127f, 270f, 1) };
            const float cap = 1.7f, throws = 21.5f; var from = Vector3.zero;
            Vector3 root = Bark(6f, 243f, out Vector3 outward); Vector3 first = new Vector3(root.x, _k.GroundAt(root.x, root.z), root.z) + outward * 7f + Vector3.Cross(Vector3.up, outward) * 2f; first.y = _k.GroundAt(first.x, first.z) - 0.1f; Mushroom(_l, p, first, 1.9f, 5.4f, 18.2f, 0, 40f);
            Fit(boards, throws); for (int i = 0; i < boards.Length; i++)
            {
                var (h, yaw, end) = boards[i]; Vector3 at, face;
                if (i == boards.Length - 1) { at = T(-4.6f, h, 11f); face = Vector3.left; }   // the last one, under the hatch
                else at = Nailed(h, yaw, out face);
                Vector3 along = Vector3.Cross(Vector3.up, face); float tilt = R(3.2f); bool loose = i == 3 || i == 5; Quaternion turn = Quaternion.AngleAxis(loose ? 0f : tilt, face) * Quaternion.LookRotation(along, face);
                Vector3 near = at + along * Mathf.Clamp(Vector3.Dot(from - at, along), -11f, 11f); near.y = from.y; if (i > 0) _l.Say($"from mushroom {i} it is {new Vector2(Mathf.Max(0f, Mathf.Abs(Vector3.Dot(from - at, along)) - 11.3f), Mathf.Max(0f, Mathf.Abs(Vector3.Dot(from - at, face)) - 2.2f)).magnitude:F1} over to board {i + 1}, {at.y - from.y:F1} up"); from = at + along * (8.6f * end);
                Transform b = Child(p, loose ? $"Loose board {i + 1}" : $"Board {i + 1}", at); Transform swings = Child(b, "Swings", at - along * (10.5f * end)); swings.rotation = Quaternion.LookRotation(face);
                // the board on edge, its top where the toy stands
                var one = new MeshPile(_ => _old); one.Fit(wood[i % 2], at + Vector3.down * 2.2f, turn, V(4.6f, 3.2f, 23f)); GameObject seen = one.Make(swings, "Plank", $"Treehouse/Board {i + 1}", at); seen.transform.SetParent(swings, true);
                Solid(swings, at + Vector3.down * 2.2f, V(4.4f, 3.4f, 22.6f), turn, "Top"); foreach (float nail in new[] { -9.6f, 9.6f }) if (!loose || nail * end < 0f) Ball(swings, "Nail", at + along * nail + Vector3.down * 2.2f + face * 1.7f, 0.9f, _iron);
                LaunchPad pad = Mushroom(_l, swings, at + along * (8.6f * end) + Vector3.down * 0.12f, cap, 4.6f, i == boards.Length - 1 ? 20f : throws, i + 1, yaw); pad.name = "Bounce " + (i + 1);
                if (loose)
                {
                    BoxCollider feet = Touch(b, "Under a toy's feet", at + Vector3.up * 0.7f, V(3.6f, 1.5f, 22f)); feet.transform.rotation = Quaternion.LookRotation(along); var gives = feet.gameObject.AddComponent<LooseBoard>();
                    _l.Set(gives, ("board", swings), ("axle", new Vector3(0f, 0f, -1f) * end), ("holds", 2.6f), ("creak", Sound("Hook_Rope_Creak_03")), ("gives", Sound("Hook_Thud_03")));
                }
                if (i > 0 && i < boards.Length - 1) Coins(p, at + Vector3.up * 1.5f - along * (4f * end));
            }

            Physics.SyncTransforms(); foreach (LaunchPad pad in p.GetComponentsInChildren<LaunchPad>()) { Vector3 q = pad.transform.position + Vector3.up * 0.8f; float up = new SerializedObject(pad).FindProperty("height").floatValue; if (Physics.CapsuleCast(q + Vector3.up * 0.4f, q + Vector3.up * 1.4f, 0.32f, Vector3.up, out RaycastHit over, up + 1f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) _l.Say($"over {pad.name} ({up:F1} high) there is {over.collider.name} of {over.collider.transform.parent.name} after {over.distance:F1}"); }
            { Vector3 west = T(-70f, 127f, 11f); if (_bark.Raycast(new Ray(west, Vector3.right), out RaycastHit side, 90f)) _l.Say($"the bark beside board 8 is at x {side.point.x - Foot.x:F1}"); }
            // the wasps: their paper nest on the bark, near boards 5 and 6
            Vector3 nest = Bark(93f, 314f, out Vector3 off) + off * 5.2f; Rod(p, "Twig", nest - off * 8f + Vector3.up * 3.4f, nest + off * 2.4f + Vector3.up * 1.4f, 1.1f, _wood); float[] wide = { 4.4f, 6.6f, 7.4f, 6.2f, 4f }; for (int i = 0; i < wide.Length; i++) Shape(PrimitiveType.Sphere, p, "Nest", nest + Vector3.down * (i * 1.75f), Quaternion.Euler(0f, i * 31f, R(5f)), V(wide[i], 2.9f, wide[i]), _paper, false);
            Shape(PrimitiveType.Sphere, p, "Nest hole", nest + Vector3.down * 7.6f + off * 0.6f, Quaternion.identity, V(1.7f, 1.7f, 1.7f), _dark, false); Solid(p, nest + Vector3.down * 3.5f, V(6f, 9f, 6f));
            GameObject bees = Trap(p, "Bees", nest + off * 4f + Vector3.down * 4f, 0f); bees.name = "The wasps"; _l.Say($"wasps at {bees.transform.position:F0}");

            // hay at the foot: a fall costs the climb, not the way back from the checkpoint
            foreach (var (x, z, model, size) in new[] { (-40f, 26f, "TFP_Hay_Stack_01A", 24f), (-33f, 2f, "TFP_Hay_Patch_01A", 34f), (-12f, -31f, "TFP_Hay_Patch_02A", 36f), (-31f, -24f, "TFP_Hay_Clump_01A", 20f) })
            {
                GameObject g = Model(p, model, T(x, 0f, z), V(0f, x * 7f, 0f), 1f, false); Bounds b = Seen(g); float k = size / Mathf.Max(b.size.x, b.size.z); g.transform.localScale *= k; b = Seen(g); g.transform.position += Vector3.up * (_k.GroundAt(b.center.x, b.center.z) - 0.4f - b.min.y); foreach (Renderer r in g.GetComponentsInChildren<Renderer>()) r.sharedMaterials = r.sharedMaterials.Select(_ => _hay).ToArray();
            }
            foreach (var (mid, size) in new[] { (T(-26f, 4f, 6f), V(44f, 9f, 84f)), (T(4f, 4f, -30f), V(70f, 9f, 34f)) }) { BoxCollider soft = Touch(p, "Soft landing", mid, size); soft.gameObject.AddComponent<SoftFall>(); }
            BoxCollider here = Touch(p, "Toy's way back (foot)", T(-34f, 5f, -44f), V(60f, 12f, 40f)); Transform stand = Child(p, "Stands", T(-34f, 0.8f, -52f)); stand.rotation = Quaternion.Euler(0f, 35f, 0f);
            _l.Set(here.gameObject.AddComponent<Checkpoint>(), ("anySize", false), ("requiredSize", ShiftSize.Toy), ("repeat", true), ("point", stand));

            // the prize for the climb: where the hatch lets you out
            Transform goal = Child(p, "Goal (the climb)", T(-17f, Deck + 2.6f, 17f)); Star(goal, "tree-climb", goal.position);
        }

        /// <summary>Turns the boards about the trunk (up to 26 degrees each) until every next board is a good jump away from the mushroom before it: not over the
        /// toy's head, not out of reach. The oak leans and bulges: where a throw ends at the bark, there is less time to steer over, and the next board
        /// has to be nearer. All boards together, for one board's place changes two jumps.</summary>
        private static void Fit((float h, float yaw, int end)[] boards, float throws)
        {
            const int Turns = 27; int n = boards.Length - 1; var ats = new Vector3[n, Turns]; var alongs = new Vector3[n, Turns]; var free = new float[n, Turns];
            Vector3 Pad(int i, int c) => ats[i, c] + alongs[i, c] * (8.6f * boards[i].end) + Vector3.up * 1.7f;
            for (int i = 0; i < n; i++) for (int c = 0; c < Turns; c++)
            {
                ats[i, c] = Nailed(boards[i].h, boards[i].yaw + (c - Turns / 2) * 2f, out Vector3 face); alongs[i, c] = Vector3.Cross(Vector3.up, face); Vector3 pad = Pad(i, c);
                free[i, c] = Physics.CapsuleCast(pad + Vector3.up * 1.2f, pad + Vector3.up * 1.5f, 1.1f, Vector3.up, out RaycastHit over, throws + 1f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? over.distance + 0.6f : throws + 1f;
            }
            // the air between a mushroom and the edge of the next board: a clear column over the mushroom, and no more than the toy covers while it is higher
            // than that board
            float Cost(int i, int c, Vector3 at, Vector3 along)
            {
                Vector3 pad = Pad(i, c), off = pad - at; float up = -off.y, a = Mathf.Abs(Vector3.Dot(off, along)), f = Mathf.Abs(Vector3.Dot(off, Vector3.Cross(along, Vector3.up))), gap = new Vector2(Mathf.Max(0f, a - 11.3f), Mathf.Max(0f, f - 2.2f)).magnitude, top = Mathf.Min(free[i, c], throws); if (top < up + 1f) return 300f;
                float g = 25f, v = Mathf.Sqrt(2f * g * (throws - up)), rest = Mathf.Sqrt(2f * g * Mathf.Max(0f, throws - top)), time = (v - rest) / g + Mathf.Sqrt(2f * (top - up) / (1.5f * g)), reach = 8.5f * time - 0.8f;
                // and the way over there must not lead through the bark
                float barred = 0f; Vector3 near = at + along * Mathf.Clamp(Vector3.Dot(off, along), -11f, 11f); near.y = pad.y; float far = Vector3.Distance(near, pad);
                foreach (float high in new[] { up + 0.6f, up + 2.4f, top }) { Vector3 over = pad + Vector3.up * high, there = near + Vector3.up * high; if (Physics.CapsuleCast(over + Vector3.up * 0.7f, over + Vector3.up * 1.6f, 0.6f, there - over, Mathf.Max(0.1f, far - 1.5f), Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) barred += 25f; }
                return barred + (gap < 3.4f ? (3.4f - gap) * 8f : 0f) + (gap > 8f ? (gap - 8f) * 1.2f : 0f) + (gap > reach ? (gap - reach) * 12f : 0f);
            }
            var best = new float[n, Turns]; var came = new int[n, Turns]; for (int c = 0; c < Turns; c++) best[0, c] = c == Turns / 2 ? 0f : 1e6f;   // the first one stays over the mushroom in the grass
            for (int i = 1; i < n; i++) for (int c = 0; c < Turns; c++) { best[i, c] = 1e9f; for (int d = 0; d < Turns; d++) { float cost = best[i - 1, d] + Cost(i - 1, d, ats[i, c], alongs[i, c]) + Mathf.Abs(c - Turns / 2) * 0.06f; if (cost < best[i, c]) { best[i, c] = cost; came[i, c] = d; } } }
            int last = 0; float least = 1e9f; Vector3 end = T(-4.6f, boards[n].h, 11f); for (int c = 0; c < Turns; c++) { float cost = best[n - 1, c] + Cost(n - 1, c, end, Vector3.forward); if (cost < least) { least = cost; last = c; } }
            var said = new List<string>(); for (int i = n - 1; i >= 0; i--) { boards[i].yaw += (last - Turns / 2) * 2f; said.Insert(0, $"{boards[i].yaw:F0} ({free[i, last]:F0} up)"); last = came[i, last]; } _l.Say($"boards turned to {string.Join(", ", said)}; left to wish for {least:F1}");
        }

        /// <summary>The bark's surface at a height, seen from outside in that direction, and the way out of it (level).</summary>
        private static Vector3 Bark(float h, float yaw, out Vector3 outward)
        {
            Vector3 mid = Middle(h), d = Dir(yaw); if (!_bark.Raycast(new Ray(mid + d * 60f, -d), out RaycastHit hit, 60f)) throw new Exception($"no bark at {h} {yaw}");
            // a board lies flat against the round: its face looks straight out from the trunk's middle
            outward = d; return hit.point;
        }

        /// <summary>Where a board of 23 lies when it is nailed flat to the bark there: its middle, and the way it looks.</summary>
        private static Vector3 Nailed(float h, float yaw, out Vector3 face)
        {
            Vector3 mid = Middle(h - 2f), d = Dir(yaw), along = Vector3.Cross(Vector3.up, d); Vector3? At(float u) => _bark.Raycast(new Ray(mid + along * u + d * 60f, -d), out RaycastHit hit, 62f) ? hit.point : (Vector3?)null;
            Vector3 a = At(-7f) ?? mid - along * 7f, b = At(7f) ?? mid + along * 7f; Vector3 line = b - a; line.y = 0f; line.Normalize(); face = Vector3.Cross(line, Vector3.up); if (Vector3.Dot(face, d) < 0f) face = -face;
            float out_ = float.MinValue; for (float u = -11f; u <= 11f; u += 1f) for (float up = -2f; up <= 2f; up += 2f) if (_bark.Raycast(new Ray(mid + line * u + Vector3.up * up + face * 60f, -face), out RaycastHit hit, 75f)) out_ = Mathf.Max(out_, Vector3.Dot(hit.point - mid, face));
            Vector3 at = mid + face * ((out_ > float.MinValue ? out_ : 16f) + 1.5f); at.y = Foot.y + h; return at;
        }

        // ---------- the double jump's own corner ----------

        private static void Shelves(Transform p)
        {
            var pile = new MeshPile(_ => _old); GameObject[] wood = { MeshPile.Prefab("TAI_Plank_01A"), MeshPile.Prefab("TAI_Plank_02A") }; Transform solid = Child(p, "Shelves to stand on", Foot); var rng = new System.Random(4);
            (float x, float h)[] at = { (-37f, ShoeStep), (-51f, 2f * ShoeStep), (-65f, 3f * ShoeStep), (-79f, 4f * ShoeStep), (-93f, 5f * ShoeStep), (-105f, 6f * ShoeStep), (-92f, 7f * ShoeStep), (-78f, TopShelf) }; const float z = 47.6f;
            for (int i = 0; i < at.Length; i++)
            {
                var (x, h) = at[i]; float wide = i == at.Length - 1 ? 13f : 9.6f; /* room between them: a toy running off one must not come up under the next */ Plank(pile, wood[i % 2], T(x - wide * 0.5f, Deck + h - 0.7f, z), T(x + wide * 0.5f, Deck + h - 0.7f, z), 10.4f, 1.3f, Vector3.up); Solid(solid, T(x, Deck + h - 0.7f, z), V(wide, 1.4f, 10.4f));
                foreach (float side in new[] { -0.36f, 0.36f }) Plank(pile, wood[0], T(x + wide * side, Deck + h - 5.4f, 52.4f), T(x + wide * side, Deck + h - 1.4f, 46f), 1.1f, 1.1f, Vector3.up);
                if (i < at.Length - 1) Coins(p, T(x, Deck + h + 1.5f, z));
            }
            pile.Make(p, "Treasure shelves", "Treehouse/Shelves", Foot);
            void On(int i, string model, float dx, float yaw, float tall) { var (x, h) = at[i]; GameObject g = Model(p, model, T(x + dx, Deck + h, z + 2.4f), V(0f, yaw, 0f), 1f, false); Bounds b = Seen(g); g.transform.localScale *= tall / b.size.y; b = Seen(g); g.transform.position += T(x + dx, Deck + h, z + 2.6f) - new Vector3(b.center.x, b.min.y, b.center.z); foreach (Renderer r in g.GetComponentsInChildren<Renderer>()) r.sharedMaterials = r.sharedMaterials.Select(_k.Worn).ToArray(); }
            On(1, "TAI_Skull_01A", -3f, 200f, 3f); On(3, "TFP_Bucket_Wood_01A", 3.4f, 10f, 4f); On(4, "TAI_Rock_Skull_01A", -3.2f, 170f, 2.6f); On(6, "TAI_Wood_Barrel_03A", 3.4f, 30f, 3.6f);
            GameObject web = Trap(p, "Cobweb", T(-93f, Deck + 5f * ShoeStep + 0.1f, 49f), 180f, 0.2f); web.name = "Shelf cobweb";
            foreach (var (mid, size) in new[] { (T(-70f, Deck + 3f, 36f), V(84f, 7f, 34f)) }) { BoxCollider soft = Touch(p, "Soft landing (the club's cushions)", mid, size); soft.gameObject.AddComponent<SoftFall>(); }
            Transform goal = Child(p, "Goal (top shelf)", T(-78f, Deck + TopShelf + 2.9f, z)); Star(goal, "tree-shelf", goal.position);
        }

        // ---------- over the fence ----------

        private static void Lines(Transform p)
        {
            // life size: a cable tied round the oak, over the deck's edge, to the tree in the middle of the street's round end
            Vector3 a = T(67f, Deck + 67.6f, 20f); Rod(p, "Cable to the oak", T(60f, Deck + 69.5f, 19.6f), a, 0.7f, _iron); Ring(p, T(57.4f, Deck + 69.4f, 19.4f), 6.4f, Vector3.up, _iron);
            HandLine big = Zip(_l, p, "Zipline (life size)", a, Street.LifeSizeEnd, false, 0.25f, 4.6f, 170f, 34f, T(56f, Deck + 30f, 8f), V(34f, 62f, 40f), "Take the zipline", "That handle is way up there. There is a string for me by the post...");
            // the toy: a string from the railing's post, a peg to hold on to
            Vector3 b = T(75.5f, Deck + 7.4f, -16f); Rod(p, "String to the post", T(71f, Deck + 7.7f, -16f), b, 0.13f, _cord); Ring(p, T(71f, Deck + 7.7f, -16f), 3.1f, Vector3.up, _cord);
            HandLine small = Zip(_l, p, "Zipline (toy)", b, Street.ToyEnd, true, 5.5f, 38f, 60f, 11f, T(70f, Deck + 2.2f, -20f), V(9f, 5f, 8f), "Take hold of the peg", "A string for toys. It would never hold me.");
            _l.Say($"lines: {big.Length:F0} and {small.Length:F0} long, the toy's falls {(b.y - Street.ToyEnd.y) / small.Length * 100f:F0}%");
            // it sits on the big cable, right over the string, and flies up when life size comes riding
            CrowAt(_l, p, "The crow", big.Point(big.Length * 0.52f) + Vector3.up * 0.1f, 280f, 122f);

            // what is worth leaning out for: coins to one side and the other, the star further out than the last
            Vector3 way = (Street.ToyEnd - b).normalized, side = Vector3.Cross(Vector3.up, way).normalized; Vector3 Beside(float along, float lean) => b + way * along + Quaternion.AngleAxis(lean, way) * Vector3.down * 6.6f;
            foreach (var (from, lean) in new[] { (96f, 0f), (150f, 38f), (212f, -38f), (330f, -44f), (392f, 40f) }) for (int i = 0; i < 3; i++) Coins(p, Beside(from + i * 9f, lean));
            Transform goal = Child(p, "Goal (the ride)", Beside(478f, -50f)); Star(goal, "tree-zip", goal.position); Wide(goal, 1.9f, true);
        }
    }
}
#endif
