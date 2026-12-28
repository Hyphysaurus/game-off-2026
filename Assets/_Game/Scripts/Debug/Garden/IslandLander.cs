#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using static ShiftJam.HookPlacesLander;
using static ShiftJam.LineKit;
using Object = UnityEngine.Object;

namespace ShiftJam
{
    /// <summary>
    /// D-0587, his "design the island in the lake and other water parts": the castaways' island in the empty east of the garden's lake, for the toy.
    /// Over there: on the turtle's shell, over lily pads that go under, or swimming, which the wind-up shark notices. On it: the wreck on the west beach,
    /// a way up the south side over a rope bridge, soldiers in the ruins, the old tower with the best view of the garden, a whale's bones, and a cave that only
    /// the sea leads into. A line runs from the tower back to the lawn. Everything stands under "The Island (D-0587)" and is built again as written here.
    /// </summary>
    public static partial class IslandLander
    {
        private const string Tag = "[Island]", RootName = "The Island (D-0587)", Menu = "Shift Jam/House/Lake/", Lake = "Assets/_Imports/Lake/", Swim = "Assets/_Imports/Mixamo/Swim/";
        internal static readonly Vector3 Middle = new Vector3(705f, -163.3f, 425f);
        private static MiniGameLanding _l; private static GroundsKit _k; private static Material _rock, _leaves; private static System.Random _dice;

        /// <summary>A place on the island: its height over the water; or on the ground there.</summary>
        private static Vector3 P(float x, float h, float z) => Middle + new Vector3(x, h, z);
        private static Vector3 G(float x, float z, float over = 0f, bool dark = false) => P(x, High(x, z, dark) + over, z);
        private static float R(float a, float b) => Mathf.Lerp(a, b, (float)_dice.NextDouble());

        [MenuItem(Menu + "Build The Island Again (D-0587)")] public static void LandMenu() => Debug.Log(Land());

        /// <summary>All of it, or only the parts named (the others stay as they stand).</summary>
        public static string Land(params string[] only)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Tag + " not while playing.";
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != MiniGameLanding.ScenePath) { if (!Application.isBatchMode) return Tag + " Greybox is not the open scene: nothing done."; scene = EditorSceneManager.OpenScene(MiniGameLanding.ScenePath, OpenSceneMode.Single); }
            else if (scene.isDirty && !Application.isBatchMode) return Tag + " Greybox has unsaved changes: nothing done (save or revert them first).";
            _l = new MiniGameLanding("Island"); _k = GroundsBuilder.Standing(scene); if (_k == null) return Tag + " the grounds do not stand.";
            Begin(_l, "island"); _dice = new System.Random(587);
            _rock = _k.Plain("Island_Rock", new Color(0.6f, 0.47f, 0.34f)); foreach (string map in new[] { "_BaseMap", "_MainTex", "_BumpMap" }) if (_rock.HasProperty(map)) _rock.SetTexture(map, null); _rock.DisableKeyword("_NORMALMAP"); _rock.SetFloat("_Smoothness", 0.08f); EditorUtility.SetDirty(_rock);
            _leaves = null;
            GameObject root = scene.GetRootGameObjects().FirstOrDefault(g => g.name == RootName); bool some = only != null && only.Length > 0 && root != null;
            if (!some) { foreach (GameObject old in scene.GetRootGameObjects().Where(g => g.name == RootName).ToList()) Object.DestroyImmediate(old); root = new GameObject(RootName); SceneManager.MoveGameObjectToScene(root, scene); }
            Transform p = root.transform;
            void Step(string what, Action<Transform> build) { if (some) { if (!only.Contains(what)) return; Transform had = p.Find(what); if (had != null) { SameCoins(had); Object.DestroyImmediate(had.gameObject); } } Transform t = Child(p, what, Middle); try { build(t); Physics.SyncTransforms(); } catch (Exception e) { _l.Fail(what + ": " + e); } }
            Step("Land", Body); Step("Swimming", Water); Step("Rocks", Rocks); Step("Wreck", Wreck); Step("Way up", WayUp); Step("Ruins", Ruins); Step("Tower", Tower); Step("Sea cave", SeaCave); Step("Whale", Whale); Step("Green", Green); Step("Turtle", Turtle); Step("Lily pads", Pads); Step("Shark", Shark);
            int one = 0; foreach (Transform t in p) if ((!some || only.Contains(t.name)) && new[] { "Wreck", "Way up", "Ruins", "Tower", "Whale", "Green" }.Contains(t.name)) one += MeshPile.Merge(t, "Island/Small " + t.name, q => q.name.StartsWith("Loose"));
            _l.Say($"{one} small things drawn as a few");
            _l.Star("island-wreck", "The crow's nest", "Garden"); _l.Star("island-cave", "What the sea left", "Garden"); _l.Star("island-tower", "The old lookout", "Garden");
            var far = root.GetComponent<MiniGameFar>(); if (far == null) far = root.AddComponent<MiniGameFar>(); _l.Set(far, ("most", 620f), ("always", p.Cast<Transform>().Where(t => new[] { "Land", "Swimming", "Rocks", "Wreck", "Tower" }.Contains(t.name)).ToArray()));
            Physics.SyncTransforms(); _l.Say($"{CoinsLaid} coins, {root.GetComponentsInChildren<Renderer>(true).Length} drawn things, {root.GetComponentsInChildren<Collider>(true).Length} solids and triggers");
            if (_l.Ok) { EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets(); }
            return Tag + (_l.Ok ? " LANDED and saved.\n" : " FAILED, the scene was not saved.\n") + _l.Log;
        }

        // ---------- the land ----------

        private static void Body(Transform p)
        {
            Mesh m = Kept(LandMesh(), LandPath); var go = new GameObject("Ground"); go.transform.SetParent(p, false); go.transform.position = Middle; go.isStatic = true;
            go.AddComponent<MeshFilter>().sharedMesh = m; go.AddComponent<MeshRenderer>().sharedMaterials = new[] { Painted(), _rock }; go.AddComponent<MeshCollider>().sharedMesh = m;
            // the lake's own lily pads that float where the island is now move out of its way
            int moved = 0; Transform pond = _k.root.Find("Pond"); if (pond != null) foreach (Transform t in pond) { if (t.name == "Water") continue; Vector3 at = t.position - Middle; float e = Ring(at.x, at.z); if (e > 1.3f || t.position.y > Middle.y + 3f) continue; Vector2 to = new Vector2(at.x, at.z) * (1.45f / Mathf.Max(0.2f, e)); t.position = new Vector3(Middle.x + to.x, t.position.y, Middle.z + to.y); moved++; }
            _l.Say($"land: {m.vertexCount} corners, {m.triangles.Length / 3} faces; {moved} of the lake's pads moved");
        }

        private static GameObject Set(Transform p, string model, float x, float z, float yaw, float size = 1f, float sink = 0f, bool solid = true, bool dark = false, float tiltX = 0f, float tiltZ = 0f)
        {
            GameObject g = Model(p, model, G(x, z, -sink, dark), V(tiltX, yaw, tiltZ), size, solid); _k.Swap(g); Lighter(g); return g;
        }
        /// <summary>The pack's leaves are nearly black in the garden's light: the same material, lighter.</summary>
        private static Material Leafy(Material m)
        {
            if (m == null || !m.name.StartsWith("TAI_Atlas_Vegetation")) return m; if (_leaves != null) return _leaves;
            string path = GroundsKit.MaterialFolder + "/Island_Leaves.mat"; _leaves = AssetDatabase.LoadAssetAtPath<Material>(path); if (_leaves == null) { _leaves = new Material(m) { name = "Island_Leaves" }; AssetDatabase.CreateAsset(_leaves, path); } else _leaves.CopyPropertiesFromMaterial(m);
            _leaves.SetColor("_BaseColor", new Color(2.3f, 2.35f, 1.7f)); EditorUtility.SetDirty(_leaves); return _leaves;
        }
        private static void Lighter(GameObject g) { foreach (Renderer r in g.GetComponentsInChildren<Renderer>(true)) r.sharedMaterials = r.sharedMaterials.Select(Leafy).ToArray(); }
        /// <summary>Moved up or down until its top is that high over the water.</summary>
        private static void TopAt(GameObject g, float high) { g.transform.position += Vector3.up * (Middle.y + high - Seen(g).max.y); }

        private static void Rocks(Transform p)
        {
            string[] big = { "TAI_Cliff_03A", "TAI_Rock_Large_06A", "TAI_Rock_Large_07A", "TAI_Cliff_03B", "TAI_Rock_Large_06B" }; int n = 0;
            for (int table = 0; table < 2; table++)
            {
                var t = Tables[table]; float every = table == 0 ? 19f : 31f;
                for (float a = table * 11f; a < 360f; a += every * R(0.85f, 1.15f))
                {
                    // on the edge, a little outside it
                    Vector2 d = new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad)); float k = 0.5f; while (k < 1.4f && Inside(table, t.x + d.x * t.rx * k, t.z + d.y * t.rz * k) > 0.2f) k += 0.01f;
                    float x = t.x + d.x * (t.rx * k + 1.6f), z = t.z + d.y * (t.rz * k + 1.6f), size = R(0.62f, 0.9f) * (table == 0 ? 1f : 0.74f);
                    if (FromWays(x, z) < 5.2f * size + 1.2f || table == 1 && x > 12f || table == 0 && Inside(1, x, z) > -3f) continue;
                    GameObject g = Set(p, big[n % big.Length], x, z, R(0f, 360f), size, 1.5f); TopAt(g, t.high + R(-2.6f, 0.5f)); n++;
                }
            }
            // a few in the shallows and on the beaches
            foreach (var (x, z, s) in new[] { (-50f, 15f, 0.75f), (-44f, 24f, 0.6f), (30f, -32f, 0.7f), (51f, -16f, 0.65f), (-14f, 34f, 0.7f), (28f, 33f, 0.75f), (46f, 23f, 0.6f), (-30f, -30f, 0.6f) }) { Set(p, n % 2 == 0 ? "TAI_Rock_Large_03A" : "TAI_Rock_Large_05A", x, z, R(0f, 360f), s, 1.2f); n++; }
            // the cave's mouth: a brow over it and a stone on either side
            GameObject brow = Set(p, "TAI_Rock_Large_01A", 9.6f, 24.2f, 4f, 0.62f, 0f); TopAt(brow, 13.4f); foreach (float side in new[] { -1f, 1f }) { GameObject g = Set(p, "TAI_Rock_Large_07A", 10.2f + side * 9.2f, 25.6f, side * 40f, 0.7f, 2f); TopAt(g, side < 0f ? 7.4f : 9f); }
            _l.Say(n + " rocks");
        }

        // ---------- the west beach ----------

        private static void Wreck(Transform p)
        {
            GameObject ship = Set(p, "TAI_Shipwreck_01A", -37f, -1f, 205f, 1f, 1.1f, true, false, 0f, 7f); ship.name = "The wreck"; Bounds b = Seen(ship); _l.Say($"wreck: {b.min - Middle:F1}..{b.max - Middle:F1}");
            Set(p, "TAI_Campfire_01A", -24f, 5f, 20f, 1.1f); foreach (var (m, x, z, yaw, s) in new[] { ("TAI_Wood_Barrel_01A", -27.5f, 8f, 0f, 1.2f), ("TAI_Wood_Barrel_02A", -26f, 9.2f, 40f, 1.2f), ("TAI_Wood_Crate_02A", -29.4f, 7f, 25f, 1.3f), ("TAI_Wood_Crate_01A", -21.5f, 8.5f, 70f, 1.4f), ("TAI_Sack_01A", -20.4f, 6.8f, 0f, 1.1f), ("TAI_Anchor_01A", -45.5f, -11f, 60f, 1.15f), ("TAI_Fishing_Net_02A", -30f, -16f, 200f, 1f), ("TAI_Boat_01A", -33f, 19f, 130f, 1f), ("TAI_Wood_Barrel_02A", -41f, 8f, 10f, 1.2f), ("TAI_Palm_Trunk_01A", -22.6f, 2.2f, 75f, 1f) }) Set(p, m, x, z, yaw, s, 0.08f);
            Transform cp = Child(p, "Checkpoint the west beach", G(-29f, -3f, 0.2f)); cp.rotation = Quaternion.Euler(0f, 90f, 0f); cp.gameObject.layer = 2; var box = cp.gameObject.AddComponent<BoxCollider>(); box.isTrigger = true; box.center = Vector3.up * 1.5f; box.size = V(34f, 7f, 26f); _l.Set(cp.gameObject.AddComponent<Checkpoint>(), ("anySize", true), ("repeat", true));
            Vector3 nest = OnTop(P(-35.1f, 16.6f, -0.5f)); Star(p, "island-wreck", nest + Vector3.up * 1.7f); Vector3 eye = nest + V(-1.3f, -1.5f, -1.9f); HookPlacesLander.Ring(p, eye, 0.42f, Vector3.right, _iron); Rod(p, "Rope to the ring", eye + Vector3.up * 0.4f, nest + V(-0.7f, 0f, -0.9f), 0.1f, _cord); Up(p, "The crow's nest", eye, nest, 66f, true); _l.Say($"the nest: {nest - Middle:F1}");
            Coins(p, G(-20f, -6f, 1.2f), G(-30f, 12f, 1.2f), G(-42f, 12f, 1.2f), G(-38f, -14f, 1.2f));
        }

        // ---------- the way up ----------

        private static void WayUp(Transform p)
        {
            // the rope bridge over the gorge: three lengths of it, the middle one hangs on by one rope
            Vector3 a = G(9.4f, -21.4f, 0.1f), b = G(20.9f, -18.3f, 0.1f); Vector3 way = b - a; Quaternion along = Quaternion.LookRotation(Vector3.Cross(Vector3.ProjectOnPlane(way, Vector3.up).normalized, Vector3.up)); 
            for (int i = 0; i < 3; i++)
            {
                Vector3 at = Vector3.Lerp(a, b, (i + 0.5f) / 3f) + Vector3.down * (i == 1 ? 0.27f : 0.22f); Transform hold = Child(p, i == 1 ? "Loose length" : "Length", at); GameObject g = Model(hold, "TAI_Wooden_Bridge_01A_Module_2", at, V(0f, along.eulerAngles.y, 0f), 1.02f); _k.Swap(g);
                if (i != 1) continue; BoxCollider feet = Touch(p, "Under a toy's feet", at + Vector3.up * 0.8f, V(3.7f, 1.5f, 2.6f)); feet.transform.rotation = along; _l.Set(feet.gameObject.AddComponent<LooseBoard>(), ("board", hold), ("axle", along * Vector3.right), ("swingsTo", 88f), ("holds", 0.85f), ("backAfter", 3f), ("creak", Sound("Hook_Rope_Creak_01")), ("gives", Sound("Hook_Thud_02")));
            }
            foreach (Vector3 end in new[] { a, b }) foreach (float side in new[] { -1.35f, 1.35f }) Rod(p, "Post", end + along * Vector3.forward * side + Vector3.down * 1.4f, end + along * Vector3.forward * side + Vector3.up * 1.9f, 0.34f, _wood);
            foreach (float side in new[] { -1.35f, 1.35f }) for (int i = 0; i < 8; i++) { Vector3 Sag(float t) => Vector3.Lerp(a, b, t) + along * Vector3.forward * side + Vector3.up * (1.7f - 1.5f * t * (1f - t) * 2f); Rod(p, "Rope", Sag(i / 8f), Sag((i + 1) / 8f), 0.09f, _cord); }
            // loose stones wait over the ledge on the east side
            Coins(p, G(-14f, -14.5f, 1.2f), G(-4f, -19f, 1.2f), G(5f, -21f, 1.2f), Vector3.Lerp(a, b, 0.5f) + Vector3.up * 1.6f, G(27f, -14.4f, 1.2f), G(34f, -7.5f, 1.2f), G(36.4f, 1f, 1.2f));
        }

        private static void Ruins(Transform p)
        {
            GameObject arch = Set(p, "TAI_Stone_Arch_02A", 34f, 7.6f, -147f, 0.92f, 0.3f); arch.name = "Gate";
            foreach (var (m, x, z, yaw, s) in new[] { ("TAI_Stone_Pillar_01A", 25.5f, 17f, 0f, 0.8f), ("TAI_Stone_Pillar_02A", 30.5f, 17.8f, 30f, 1f), ("TAI_Stone_Pillar_03A", 35f, 14.6f, 0f, 1.1f), ("TAI_Stone_Wall_01A", 27.8f, 18.2f, 88f, 1f), ("TAI_Stone_Wall_03A", 33f, 16.6f, 60f, 1f), ("TAI_Stone_Pavilion_01A", 27.5f, -1.5f, 25f, 0.95f), ("TAI_Stone_Block_04A", 32.4f, 2.4f, 15f, 1.2f), ("TAI_Stone_Block_04A", 31.2f, 3f, 50f, 0.9f), ("TAI_Stone_Pillar_03A", 21.5f, 14.5f, 0f, 1f) }) Set(p, m, x, z, yaw, s, 0.15f);
            // up to the tower: the old steps, what is left of them
            float[] tops = { 14.8f, 16.1f, 17.4f, 18.7f, 20f }; Vector2[] at = { new Vector2(25.6f, 7.2f), new Vector2(23.8f, 9.8f), new Vector2(21.2f, 11.8f), new Vector2(18.2f, 12.7f), new Vector2(15.3f, 11.5f) };
            for (int i = 0; i < tops.Length; i++)
            {
                float foot = High(at[i].x, at[i].y); GameObject g = Model(p, "TAI_Pavement_Block_01A", P(at[i].x, tops[i], at[i].y), V(0f, 18f * i, 0f), 0.86f); _k.Swap(g); g.name = "Step " + (i + 1);
                for (float h = tops[i] - 0.86f; h > foot - 0.4f; h -= 1.9f) { GameObject under = Model(p, "TAI_Stone_Block_04A", P(at[i].x, h - 1.95f, at[i].y), V(0f, R(0f, 90f), 0f), 1.95f); _k.Swap(under); }
            }
            Guard(p, G(27f, 6f), G(27f, 6f), G(31f, 13f), G(24f, 14.5f)); Guard(p, G(33f, 1f), G(33f, 1f), G(29.5f, 5f));
            Coins(p, G(28f, 11f, 1.2f), G(27.5f, -1.5f, 1.4f), P(21.2f, 18.8f, 11.8f), P(15.3f, 21.4f, 11.5f));
        }

        private static void Guard(Transform p, Vector3 post, params Vector3[] round)
        {
            GameObject g = Trap(p, "TanGuard", post, Quaternion.LookRotation(Vector3.ProjectOnPlane(round[1] - post, Vector3.up) + Vector3.forward * 0.01f).eulerAngles.y); Transform way = Child(p, "His round", post); Transform[] at = round.Select((q, i) => Child(way, "Point " + (i + 1), q)).ToArray(); _l.Set(g.GetComponentInChildren<ToySoldier>(), ("route", at));
        }

        private static void Tower(Transform p)
        {
            // the second storey stands on the first as in the pack's own scene: twelve higher and turned about, so that the stairs go on
            const float yaw = 20f; GameObject low = Set(p, "TAI_Stone_Tower_Module_1_01A", 5f, 2.5f, yaw, 1f, 0.3f); Vector3 foot = low.transform.position + Vector3.up * 12f + Quaternion.Euler(0f, yaw + 60f, 0f) * new Vector3(0.03f, 0f, -0.313f);
            GameObject high = Model(p, "TAI_Stone_Tower_Module_2_01A", foot, V(0f, yaw + 180f, 0f), 1f); _k.Swap(high); high.transform.position = foot; Physics.SyncTransforms();
            Vector3 top = OnTop(P(5f, 41f, 2.5f)); if (top.y < Middle.y + 39f) top = P(5f, 40.4f, 2.5f); Star(p, "island-tower", top + Vector3.up * 1.6f);
            Bounds a = Seen(low), b2 = Seen(high); _l.Say($"tower: low {a.min - Middle:F1}..{a.max - Middle:F1}, high {b2.min - Middle:F1}..{b2.max - Middle:F1}, its floor {top.y - Middle.y:F1}");
            // a short cut for the hookshot: from the west beach straight up to the ledge round the tower
            Vector3 eye = P(1.1f, 31.2f, 3.3f); HookPlacesLander.Ring(p, eye, 0.62f, Vector3.forward, _iron); Rod(p, "Bracket", P(3f, 31.9f, 3.3f), eye + Vector3.up * 0.6f, 0.2f, _iron); Up(p, "The ring on the tower", eye, P(1.6f, 27.7f, 3.4f), 78f, true);
            // the stairs inside end at a ledge that runs round the tower; a rope ladder hangs down to it from the top, on the ruins' side
            Transform t = Child(p, "Rope ladder", P(9.1f, 27.4f, 3.75f)); float up = top.y - Middle.y; foreach (float side in new[] { -0.42f, 0.42f }) { Rod(t, "Rope", P(9.1f, 27.6f, 3.75f + side), P(9.05f, up + 0.1f, 3.75f + side), 0.09f, _cord); Rod(t, "Rope", P(9.05f, up + 0.1f, 3.75f + side), P(7.3f, up + 0.08f, 3.75f + side), 0.09f, _cord); Rod(t, "Peg", P(7.3f, up - 0.3f, 3.75f + side), P(7.3f, up + 0.34f, 3.75f + side), 0.16f, _wood); }
            for (float h = 28f; h < up; h += 0.62f) { GameObject rung = Rod(t, "Loose rung", P(9.1f, h, 3.2f), P(9.1f, h, 4.3f), 0.12f, _wood); foreach (Collider c in rung.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c); }
            var line = t.gameObject.AddComponent<HandLine>(); Vector3 On(float x, float h) => t.InverseTransformPoint(P(x, h, 3.75f));
            _l.Set(line, ("kind", HandLine.Kind.Ladder), ("way", new[] { On(9.62f, 27.55f), On(9.62f, up + 0.25f), On(7.1f, up + 0.2f) }), ("toy", true), ("lifeSize", false), ("prompt", "Climb the rope ladder"), ("wrongSize", ""), ("howTitle", ""), ("how", ""), ("speed", 5.2f), ("takes", Sound("Hook_Rope_Creak_01")), ("stops", Sound("Hook_Rope_Creak_02")));
            Touch(t, "At the foot", P(9.6f, 28.6f, 3.75f), V(1.5f, 2.6f, 2.4f)); Touch(t, "At the top", P(7.2f, up + 1.3f, 3.75f), V(1.5f, 2.6f, 1.8f));
            LineHome(p, top);
        }

        /// <summary>From the lookout down over the water to the tip of the lawn.</summary>
        private static void LineHome(Transform p, Vector3 top)
        {
            Vector3 lawn = W(628f, 352f); lawn.y = _k.GroundAt(lawn.x, lawn.z); Vector3 way = Vector3.ProjectOnPlane(lawn - top, Vector3.up).normalized;
            // where the floor up there ends on that side
            Vector3 rim = top; for (float d = 0.5f; d < 6f; d += 0.25f) { if (!Physics.Raycast(top + way * d + Vector3.up * 1.5f, Vector3.down, out RaycastHit h, 2.4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || h.point.y < top.y - 0.6f) break; rim = h.point; }
            Vector3 foot = rim - way * 0.5f, a = foot + Vector3.up * 7.4f, b = lawn + Vector3.up * 8.2f; Vector3 beside = Vector3.Cross(Vector3.up, way);
            Rod(p, "Mast", foot + beside * 1.3f + Vector3.down * 0.3f, foot + beside * 1.3f + Vector3.up * 8.1f, 0.24f, _wood); Rod(p, "Arm", foot + beside * 1.3f + Vector3.up * 7.5f, a, 0.18f, _wood); Rod(p, "Post on the lawn", lawn + Vector3.down * 0.6f, lawn + Vector3.up * 8.8f, 0.42f, _wood); HookPlacesLander.Ring(p, b, 0.34f, way, _iron);
            HandLine line = Zip(_l, p, "Line home (toy)", a, b, true, 5.5f, 32f, 48f, 11f, foot + Vector3.up * 1.4f, V(3.4f, 3f, 3.4f), "Take the line home", "A string for toys. It would never hold me.", 0.13f);
            _l.Say($"the line home: from {a - Middle:F1} to {b - Middle:F1}, {line.Length:F0} long, falls {(a.y - b.y) / line.Length * 100f:F0}%");
        }

        // ---------- the cave ----------

        private static void SeaCave(Transform p)
        {
            GameObject chest = Set(p, "TAI_Treasure_Chest_01A", 6.4f, 1.6f, 25f, 1.5f, 0.05f, true, true); chest.name = "The chest"; Star(p, "island-cave", G(6.4f, 2.4f, 3.4f, true));
            foreach (var (m, x, z, yaw, s) in new[] { ("TAI_Gold_Sack_01A", 9f, 1.2f, 0f, 1.3f), ("TAI_Wood_Barrel_01A", 11.6f, 2.6f, 0f, 1.2f), ("TAI_Skull_01A", 10.6f, 4.8f, 40f, 1.6f), ("TAI_Gold_Coin_Stack_02A", 7.8f, 0.8f, 0f, 3.5f), ("TAI_Gold_Coin_Stack_01A", 5f, 3.4f, 0f, 3.5f), ("TAI_Fishing_Net_03A", 12.4f, 7f, 80f, 1f) }) Set(p, m, x, z, yaw, s, 0.05f, true, true);
            void Glow(Vector3 at, Color c, float range, float bright) { Light l = Child(p, "Glow", at).gameObject.AddComponent<Light>(); l.type = LightType.Point; l.color = c; l.range = range; l.intensity = bright; l.shadows = LightShadows.None; }
            foreach (var (x, z, s) in new[] { (12.6f, 4f, 2.6f), (4f, 6.6f, 2.2f), (12.6f, 14.5f, 2.4f), (7f, 16.5f, 2f) }) Set(p, "TFF_Glowing_Mushroom_01A", x, z, R(0f, 360f), s, 0.1f, false, true);
            Glow(G(9.6f, 6.2f, 4.2f, true), new Color(1f, 0.8f, 0.54f), 17f, 17f); Glow(P(10f, 2.4f, 15.5f), new Color(0.4f, 0.85f, 1f), 11f, 6f);
            Coins(p, P(10f, 0.6f, 27f), P(10.4f, 0.6f, 21f), P(10f, 0.8f, 15f), G(9f, 8f, 1.2f, true));
        }

        // ---------- the east beach ----------

        private static void Whale(Transform p)
        {
            // laid out along the beach from its head in the south to its tail
            Transform w = Child(p, "Bones", G(45.5f, -13f, 0.2f)); (string part, float at, float h)[] bones = { ("Head_Top_01A", 0f, 2.6f), ("Head_Bottom_01A", 0f, 2.6f), ("Spine_Front_01A", -6.2f, 1.7f), ("Spine_Front_02A", -12.4f, 1.6f), ("Spine_Middle_01A", -14.4f, 0.6f), ("Spine_Middle_02A", -20.9f, 0.4f), ("Spine_Back_01A", -27.5f, 1.6f) };
            foreach (var (part, at, h) in bones) { GameObject g = Model(w, "TAI_Whale_Skeleton_" + part, w.position + new Vector3(at, h, 0f), V(0f, 0f, 0f), 1f); _k.Swap(g); }
            foreach (var (side, z) in new[] { ("Left", 1.9f), ("Right", -1.9f) }) { GameObject g = Model(w, "TAI_Whale_Skeleton_Arm_01A_" + side, w.position + new Vector3(-5f, 0.5f, z), V(0f, 0f, 0f), 1f); _k.Swap(g); }
            w.rotation = Quaternion.Euler(0f, 78f, 0f); Bounds b = Seen(w.gameObject); _l.Say($"whale: {b.min - Middle:F1}..{b.max - Middle:F1}");
            for (int i = 0; i < 5; i++) Coins(p, w.TransformPoint(new Vector3(-5f - 5.4f * i, 2.2f, 0f)));
        }

        // ---------- what grows there ----------

        private static void Green(Transform p)
        {
            foreach (var (m, x, z, yaw, s) in new[] { ("TAI_Palm_Tree_01A", -27f, 17f, 20f, 1f), ("TAI_Palm_Tree_03A", -19f, 14f, 130f, 0.95f), ("TAI_Palm_Tree_04A", -46f, 4f, 95f, 0.9f), ("TAI_Palm_Tree_02A", -12f, 24f, 0f, 0.95f), ("TAI_Palm_Tree_01B", -33f, -14f, 60f, 0.9f), ("TAI_Palm_Tree_03B", -10f, -23.5f, 200f, 0.85f), ("TAI_Palm_Tree_01A", 30f, 26f, 250f, 1f), ("TAI_Palm_Tree_04B", 43f, 14f, 265f, 0.9f), ("TAI_Palm_Tree_02B", 27f, -27f, 170f, 0.9f), ("TAI_Palm_Tree_05A", -16f, 6f, 0f, 1.4f), ("TAI_Palm_Tree_06A", 22f, 1f, 0f, 1.2f), ("TAI_Tree_01A", -10f, 9f, 40f, 1.1f), ("TAI_Tree_02A", 0f, -10f, 0f, 1f), ("TAI_Tree_03A", 37f, 11.5f, 0f, 1f) }) Set(p, m, x, z, yaw, s, 0.2f);
            string[] small = { "TAI_Grass_Patch_01A", "TAI_Grass_Patch_02A", "TAI_Grass_Patch_03A", "TAI_Plant_01A", "TAI_Plant_02A", "TAI_Flowers_Patch_01A", "TAI_Plant_06A", "TAI_Flowers_Patch_01B", "TAI_Bush_01A", "TAI_Grass_Patch_04A", "TAI_Plant_08A" }; int n = 0; var piles = Enumerable.Range(0, 4).Select(_ => new MeshPile(m => Leafy(_k.Worn(m)))).ToArray();
            for (int i = 0; i < 1400 && n < 150; i++)
            {
                float x = R(-46f, 48f), z = R(-32f, 32f), h = High(x, z, true); if (h < 2.5f || Mathf.Abs(h - High(x, z)) > 0.05f || FromWays(x, z) < 0.6f) continue;
                if (Mathf.Abs(High(x + 1f, z) - High(x - 1f, z)) + Mathf.Abs(High(x, z + 1f) - High(x, z - 1f)) > 1.3f) continue;
                if (Physics.CheckSphere(P(x, h + 1.1f, z), 0.8f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                GameObject model = MeshPile.Prefab(small[_dice.Next(small.Length)]); piles[(x > 0f ? 1 : 0) + (z > 0f ? 2 : 0)].Add(model, Matrix4x4.TRS(P(x, h - 0.05f, z), Quaternion.Euler(0f, R(0f, 360f), 0f) * model.transform.rotation, model.transform.localScale * R(0.9f, 1.45f))); n++;
            }
            for (int i = 0; i < 4; i++) if (piles[i].Pieces > 0) piles[i].Make(p, "Small plants " + (i + 1), "Island/Plants " + (i + 1), Middle);
            _l.Say(n + " small plants");
        }
    }
}
#endif
