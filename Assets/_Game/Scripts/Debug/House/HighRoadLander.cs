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
    /// D-0584: downstairs, higher than the floor. The kitchen: up the tea towel onto the table, by the mouse trap to the wooden spoon, over the aisle in
    /// its fling, along the stove, and up the tins to the cake on the microwave (the tins want the spring shoes). The living room: the string of fairy
    /// lights from the stairs' rail to the mantelpiece, its big bulbs hot; a second string on to the coffee table; and there "The floor is lava", over
    /// the seats that stand there anyway. D-0585: the balcony's own line, down over the pond to the sailors' pier.
    /// Not one thing of it stands on a floor (his "the living room is feeling a bit crowded"). Everything stands under "High Road (D-0584)".
    /// </summary>
    public static class HighRoadLander
    {
        private const string Tag = "[High Road]", RootName = "High Road (D-0584)", Menu = "Shift Jam/House/High Road/", Pictures = "Assets/_Game/Art/Street/";
        private static MiniGameLanding _l; private static GroundsKit _k;

        [MenuItem(Menu + "Build It Again (D-0584)")] public static void LandMenu() => Debug.Log(Land());

        /// <summary>All of it, or only the parts named (the others stay as they stand).</summary>
        public static string Land(params string[] only)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Tag + " not while playing.";
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != MiniGameLanding.ScenePath) { if (!Application.isBatchMode) return Tag + " Greybox is not the open scene: nothing done."; scene = EditorSceneManager.OpenScene(MiniGameLanding.ScenePath, OpenSceneMode.Single); }
            else if (scene.isDirty && !Application.isBatchMode) return Tag + " Greybox has unsaved changes: nothing done (save or revert them first).";
            _l = new MiniGameLanding("High Road"); _k = GroundsBuilder.Standing(scene); if (_k == null) return Tag + " the grounds do not stand."; Begin(_l, "highroad");
            GameObject root = scene.GetRootGameObjects().FirstOrDefault(g => g.name == RootName); bool some = only != null && only.Length > 0 && root != null;
            if (!some) { foreach (GameObject old in scene.GetRootGameObjects().Where(g => g.name == RootName).ToList()) Object.DestroyImmediate(old); root = new GameObject(RootName); SceneManager.MoveGameObjectToScene(root, scene); }
            Transform p = root.transform;
            void Step(string what, Vector3 at, Action<Transform> build) { if (some) { if (!only.Contains(what)) return; Transform had = p.Find(what); if (had != null) { SameCoins(had); Object.DestroyImmediate(had.gameObject); } } Transform t = Child(p, what, at); try { build(t); Physics.SyncTransforms(); } catch (Exception e) { _l.Fail(what + ": " + e); } }
            Physics.SyncTransforms();
            Step("Kitchen", V(600f, -119f, -200f), Kitchen); Step("Fairy lights", V(230f, -80f, -110f), FairyLights); Step("Lava", V(189f, -137f, -205f), Lava); Step("Balcony line", V(300f, -60f, 210f), Balcony);
            foreach (var (id, title, room) in new[] { ("kitchen-cake", "Midnight snack", "Downstairs"), ("lights-ride", "String of lights", "Downstairs"), ("floor-lava", "The floor is lava", "Downstairs"), ("balcony-ride", "Off the balcony", "Garden") }) _l.Star(id, title, room);
            int one = 0; foreach (Transform t in p) if (!some || only.Contains(t.name)) one += MeshPile.Merge(t, "HighRoad/Small " + t.name, q => q.name.StartsWith("Still cold"));
            var far = root.GetComponent<MiniGameFar>(); if (far == null) far = root.AddComponent<MiniGameFar>(); _l.Set(far, ("most", 700f));   // not drawn from another storey
            Physics.SyncTransforms(); _l.Say($"{one} small things merged; {CoinsLaid} coins, {root.GetComponentsInChildren<Renderer>(true).Length} drawn things, {root.GetComponentsInChildren<Collider>(true).Length} solids and triggers");
            if (_l.Ok) { EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets(); }
            return Tag + (_l.Ok ? " LANDED and saved.\n" : " FAILED, the scene was not saved.\n") + _l.Log;
        }

        private static Material Plain(string name, float r, float g, float b, float smooth = 0.25f) { Material m = _k.Plain("House_" + name, new Color(r, g, b)); m.SetFloat("_Smoothness", smooth); return m; }
        private static Material Lit(string name, Color c, float strong) { Material m = Plain(name, c.r, c.g, c.b, 0.6f); m.SetColor("_EmissionColor", c * strong); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive; m.EnableKeyword("_EMISSION"); EditorUtility.SetDirty(m); return m; }
        private static void Soft(Transform p, Vector3 mid, Vector3 size) => Touch(p, "Soft landing", mid, size).gameObject.AddComponent<SoftFall>();
        private static void Back(Transform p, string name, Vector3 mid, Vector3 size, Vector3 stand, float yaw)
        {
            BoxCollider here = Touch(p, "Toy's way back (" + name + ")", mid, size); Transform s = Child(p, "Stands", stand); s.rotation = Quaternion.Euler(0f, yaw, 0f);
            _l.Set(here.gameObject.AddComponent<Checkpoint>(), ("anySize", false), ("requiredSize", ShiftSize.Toy), ("repeat", true), ("point", s));
        }
        private static GameObject Dressed(GameObject g) { foreach (Renderer r in g.GetComponentsInChildren<Renderer>()) r.sharedMaterials = r.sharedMaterials.Select(_k.Worn).ToArray(); return g; }
        /// <summary>A model with its middle over the foot and as high as said.</summary>
        private static GameObject Put(Transform p, string model, Vector3 foot, float yaw, float tall, bool solid = true) { GameObject g = Dressed(Model(p, model, foot, V(0f, yaw, 0f), 1f, solid)); Bounds b = Seen(g); g.transform.localScale *= tall / b.size.y; b = Seen(g); g.transform.position += foot - V(b.center.x, b.min.y, b.center.z); return g; }

        // ---------- the kitchen ----------

        private static void Kitchen(Transform p)
        {
            const float table = -119f, counter = -112.6f, floor = -160f;
            // the tea towel over the table's end: red checks, each one a hold
            Material cloth = Plain("Towel", 0.94f, 0.92f, 0.86f, 0.05f), red = Plain("Towel_Red", 0.8f, 0.16f, 0.14f, 0.05f); const float tx = 561.5f, edge = -155.6f; Transform towel = Child(p, "Tea towel", V(tx, floor, edge + 0.6f));
            Shape(PrimitiveType.Cube, towel, "Hangs", V(tx, (table + floor + 2.6f) * 0.5f, edge + 0.55f), Quaternion.Euler(1.2f, 0f, 0f), V(9.6f, table - floor - 2.6f, 0.4f), cloth, false); Shape(PrimitiveType.Cube, towel, "Lies", V(tx, table + 0.2f, edge - 4.4f), Quaternion.Euler(0f, 3f, 0f), V(9.6f, 0.36f, 9.6f), cloth, false);
            for (float y = floor + 5f; y < table - 1f; y += 5.2f) Shape(PrimitiveType.Cube, towel, "Check", V(tx, y, edge + 0.8f), Quaternion.identity, V(9.7f, 1.1f, 0.3f), red, false); foreach (float x in new[] { -2.6f, 2.6f }) Shape(PrimitiveType.Cube, towel, "Stripe", V(tx + x, (table + floor + 2.6f) * 0.5f, edge + 0.72f), Quaternion.Euler(1.2f, 0f, 0f), V(0.9f, table - floor - 2.8f, 0.3f), red, false);
            var up = towel.gameObject.AddComponent<HandLine>(); Vector3 On(float y, float z) => towel.InverseTransformPoint(V(tx, y, z));
            _l.Set(up, ("kind", HandLine.Kind.Ladder), ("way", new[] { On(floor + 0.2f, edge + 1.5f), On(table + 0.8f, edge + 1.5f), On(table + 0.8f, edge - 4.4f) }), ("toy", true), ("lifeSize", false), ("prompt", "Climb the tea towel"), ("wrongSize", ""), ("howTitle", ""), ("how", ""), ("speed", 7f), ("takes", Sound("Hook_Rope_Creak_01")), ("stops", Sound("Hook_Rope_Creak_02")));
            Touch(towel, "At the foot", V(tx, floor + 2.4f, edge + 3f), V(10f, 5f, 5f)); Touch(towel, "At the top", V(tx, table + 2f, edge - 3f), V(8f, 3.6f, 4f)); Back(p, "tea towel", V(tx, floor + 5f, edge + 9f), V(24f, 10f, 14f), V(tx, floor + 0.4f, edge + 9f), 180f);

            // the table: a trap by the cheesecake, a guard round the melon, the spoon at the edge
            Trap(p, "MouseTrap", V(556f, table, -189f), 80f); GameObject g = Trap(p, "TanGuard", V(552f, table, -214f), 0f); Transform way = Child(p, "His round", V(552f, table, -214f)); _l.Set(g.GetComponentInChildren<ToySoldier>(), ("route", new[] { V(552f, table, -214f), V(575f, table, -217f), V(574f, table, -226f), V(545f, table, -219f) }.Select((q, i) => Child(way, "Point " + (i + 1), q)).ToArray()));
            Coins(p, V(tx, table + 1.4f, -166f), V(560f, table + 1.4f, -178f), V(551f, table + 1.4f, -183f), V(566f, table + 1.4f, -187f));
            Vector3 cork = V(573.5f, table, -181f); Material wood = Plain("Spoon", 0.78f, 0.58f, 0.35f, 0.3f); Shape(PrimitiveType.Cylinder, p, "Cork", cork + Vector3.up * 1.5f, Quaternion.Euler(90f, 0f, 0f), V(3f, 2.4f, 3f), Plain("Cork", 0.72f, 0.54f, 0.36f, 0.05f), true);
            var spoon = Child(p, "Wooden spoon", cork + Vector3.up * 3.2f); spoon.rotation = Quaternion.LookRotation(Vector3.left) * Quaternion.Euler(9f, 0f, 0f); Vector3 S(float z, float y) => spoon.TransformPoint(0f, y, z);
            Rod(spoon, "Handle", S(9f, 0f), S(-15f, 0f), 1.25f, wood); GameObject bowl = Shape(PrimitiveType.Sphere, spoon, "Bowl", S(11.8f, -0.05f), spoon.rotation, V(6.2f, 1.1f, 8.4f), wood, false); GameObject hollow = Shape(PrimitiveType.Sphere, spoon, "Hollow", S(11.8f, 0.28f), spoon.rotation, V(4.6f, 0.7f, 6.4f), Plain("Spoon_Dark", 0.56f, 0.38f, 0.21f, 0.3f), false);
            Transform base_ = Child(p, "Spoon catapult", cork), seat = Child(base_, "Seat", V(S(11.8f, 0f).x, S(11.8f, 0.75f).y, cork.z)), lands = Child(base_, "Lands", V(655.5f, counter + 0.3f, -178f)); spoon.SetParent(base_, true);
            Solid(spoon, S(11.6f, -0.1f), V(5f, 0.9f, 7f), spoon.rotation, "Bowl to stand on"); _l.Set(base_.gameObject.AddComponent<SpoonCatapult>(), ("spoon", spoon), ("seat", seat), ("lands", lands), ("high", 25f), ("dips", 0.6f), ("down", 1.6f), ("up", 60f), ("creak", Sound("Hook_Rope_Creak_03")), ("twang", Sound("Hook_Thud_01"))); Touch(base_, "Sit down", seat.position + Vector3.up * 1.6f, V(9f, 5f, 9f));
            foreach (var (x, y) in new[] { (590f, -99f), (604f, -94.6f), (618f, -94.2f), (632f, -98f) }) Coins(p, V(x, y, Mathf.Lerp(-181f, -178f, (x - 562f) / 93f))); Soft(p, V(657f, counter + 4f, -178f), V(26f, 9f, 24f)); Back(p, "counter", V(661f, counter + 4f, -176f), V(34f, 9f, 26f), V(662f, counter + 0.4f, -172f), 180f);

            // past the stove (its plates and the kettle are the hook's place, D-0575) the tins: 5.1 from one to the next (D-0633), only the spring shoes get up there
            Material rim = Plain("Tin", 0.8f, 0.82f, 0.85f, 0.75f); rim.SetFloat("_Metallic", 0.7f); int n = 0; (Color label, string name)[] kinds = { (new Color(0.78f, 0.2f, 0.13f), "Tomatoes"), (new Color(0.2f, 0.45f, 0.25f), "Peas"), (new Color(0.92f, 0.66f, 0.16f), "Corn") };
            foreach (var (x, z, h) in new[] { (674f, -241.6f, TreehouseLander.ShoeStep), (663.4f, -242.6f, 2f * TreehouseLander.ShoeStep), (652.8f, -242.2f, 3f * TreehouseLander.ShoeStep) })
            {
                var (c, name) = kinds[n++]; Vector3 foot = V(x, Physics.Raycast(V(x, -96f, z), Vector3.down, out RaycastHit under, 30f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? under.point.y : counter, z); Shape(PrimitiveType.Cylinder, p, name, foot + Vector3.up * h * 0.5f, Quaternion.Euler(0f, n * 47f, 0f), V(9.4f, h * 0.5f, 9.4f), rim, false); Shape(PrimitiveType.Cylinder, p, name + " (label)", foot + Vector3.up * h * 0.5f, Quaternion.identity, V(9.6f, h * 0.5f - 0.5f, 9.6f), Plain("Label_" + name, c.r, c.g, c.b, 0.2f), false);
                Solid(p, foot + Vector3.up * h * 0.5f, V(7.8f, h, 7.8f), Quaternion.identity, name); if (n < 3) Coins(p, foot + Vector3.up * (h + 1.5f));
            }
            Vector3 oven = V(656f, -96f, -262f); if (Physics.Raycast(oven + Vector3.up * 8f, Vector3.down, out RaycastHit hit, 20f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) oven = hit.point; Put(p, "Cheesecake_001", oven + V(2f, 0f, -6.5f), 30f, 5.6f); Put(p, "Cookie_001", oven + V(-4f, 0f, 4f), 0f, 0.9f, false); Transform goal = Child(p, "Goal kitchen-cake", oven + V(0f, 2.6f, -0.5f)); Star(goal, "kitchen-cake", goal.position);
            _l.Say($"kitchen: the microwave's top at {oven.y:F1}, the spoon's seat at {seat.position:F1}, it flings to {lands.position:F1}");
        }

        // ---------- the fairy lights ----------

        private static readonly Vector3 Rail = new Vector3(426f, -53.2f, 4.2f), Mantel = new Vector3(37.5f, -101.6f, -227f), Mug = new Vector3(201f, -127.6f, -203.6f);

        private static void FairyLights(Transform p)
        {
            Color[] kinds = { new Color(1f, 0.3f, 0.2f), new Color(1f, 0.75f, 0.2f), new Color(0.3f, 0.85f, 0.4f), new Color(0.35f, 0.6f, 1f), new Color(0.95f, 0.45f, 0.9f) }; Material[] glow = kinds.Select((c, i) => Lit("Bulb_" + i, c, 1.9f)).ToArray(); Material green = Plain("Cable", 0.08f, 0.24f, 0.13f, 0.3f), hot = Lit("Bulb_Hot", new Color(1f, 0.32f, 0.1f), 4.2f);
            void Bulbs(Vector3 a, Vector3 b, float from, float to)
            {
                Vector3 d = (b - a).normalized, side = Vector3.Cross(Vector3.up, d).normalized; float len = Vector3.Distance(a, b); int n = 0; for (float at = from; at < len - to; at += 9.6f, n++) { Vector3 q = a + d * at + side * (n % 2 == 0 ? 0.62f : -0.62f) + Vector3.up * 0.1f; Shape(PrimitiveType.Sphere, p, "Bulb", q + side * (n % 2 == 0 ? 0.5f : -0.5f), Quaternion.LookRotation(side), V(0.8f, 0.8f, 1.15f), glow[n * 3 % glow.Length], false); }
            }
            Rod(p, "Knot round the rail", V(425f, -53f, 6.4f), Rail, 0.24f, green); Ring(p, V(425f, -53f, 7f), 1.7f, Vector3.up, green); Rod(p, "Hook in the wall", V(30.4f, -101.2f, -227f), Mantel, 0.5f, _iron);
            HandLine line = Zip(_l, p, "Fairy lights (toy)", Rail, Mantel, true, 5.5f, 36f, 50f, 12f, V(429f, -57.5f, 8.5f), V(12f, 7f, 9f), "Ride the fairy lights", "Those would come down with me.", 0.2f); Bulbs(Rail, Mantel, 12f, 8f);

            // the big bulbs hang low and are hot: one to the left, one to the right; the coins show the cool side
            Vector3 way = (Mantel - Rail).normalized, right = Vector3.Cross(Vector3.up, way).normalized; Vector3 Beside(float along, float lean) => Rail + way * along + Quaternion.AngleAxis(lean, way) * Vector3.down * 6.6f;
            int k = 0; foreach (float along in new[] { 92f, 138f, 184f, 230f, 268f, 312f })
            {
                int s = k++ % 2 == 0 ? 1 : -1; Vector3 at = Rail + way * along + right * (1.5f * s), low = at + Vector3.down * 6.3f; Rod(p, "Cord of a big bulb", at + right * (-0.8f * s), low + Vector3.up * 1.8f, 0.16f, green); Shape(PrimitiveType.Cylinder, p, "Socket", low + Vector3.up * 1.9f, Quaternion.identity, V(1.3f, 0.5f, 1.3f), green, false); Shape(PrimitiveType.Sphere, p, "Big bulb", low, Quaternion.identity, V(3f, 3.6f, 3f), hot, false);
                Transform t = Child(p, "Hot", low); t.gameObject.layer = 2; var ball = t.gameObject.AddComponent<SphereCollider>(); ball.isTrigger = true; ball.radius = 1.9f; _l.Set(t.gameObject.AddComponent<Underfoot>(), ("hot", true), ("damage", 8f), ("push", 7f), ("lift", 3f), ("again", 1.2f), ("words", "Ouch! The big bulbs are hot. Lean to the other side!"), ("hit", Sounds("Hook_Fire_Whoosh")));
                // which way is away from it: leaning turns the body about the way ahead
                float cool = Vector3.Distance(Beside(along, 36f), low) > Vector3.Distance(Beside(along, -36f), low) ? 36f : -36f; for (int i = -1; i <= 1; i++) Coins(p, Beside(along + i * 5f, cool));
            }
            Transform goal = Child(p, "Goal lights-ride", Beside(352f, -48f)); Star(goal, "lights-ride", goal.position); Wide(goal, 1.9f, true);

            // and on to the coffee table: the string goes round a pencil in a mug
            Vector3 c0 = V(52.6f, -102.2f, -229.4f); Rod(p, "String along the mantel", Mantel, c0, 0.2f, green); Rod(p, "Candle that holds it", V(52.6f, -110f, -230.8f), V(52.6f, -101f, -230.8f), 1.7f, Plain("Candle", 0.92f, 0.88f, 0.76f, 0.35f)); Rod(p, "Loop", V(52.6f, -102.2f, -230.8f), c0, 0.24f, green);
            HandLine next = Zip(_l, p, "On to the coffee table (toy)", c0, Mug, true, 5.5f, 24f, 30f, 10f, V(51.5f, -107f, -227.6f), V(7f, 6f, 6f), "Ride on to the table", "", 0.2f); Bulbs(c0, Mug, 12f, 8f); Vector3 foot = V(Mug.x + 1.2f, -137f, Mug.z); if (Physics.Raycast(foot + Vector3.up * 9f, Vector3.down, out RaycastHit h, 20f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) foot.y = h.point.y;
            Put(p, "SM_Gen_Prop_Mug_01", foot, 40f, 4.6f, false); Rod(p, "Pencil in the mug", foot + Vector3.up * 0.8f, V(Mug.x + 0.4f, Mug.y + 1.6f, Mug.z), 0.9f, Plain("Pencil", 0.95f, 0.7f, 0.16f, 0.4f)); Solid(p, foot + Vector3.up * 2.4f, V(4.4f, 4.8f, 4.4f), Quaternion.identity, "Mug to bump into");
            Back(p, "stairs", V(432f, -55f, 24f), V(26f, 14f, 32f), V(436f, -54.6f, 20f), 200f); _l.Say($"fairy lights {line.Length:F0} long, on to the table {next.Length:F0}");
            Physics.SyncTransforms(); var hits = new HashSet<string>(); foreach (var (a, b) in new[] { (Rail, Mantel), (c0, Mug) }) { float len = Vector3.Distance(a, b); Vector3 d = (b - a).normalized; for (float at = 6f; at < len - 12f; at += 4f) foreach (Collider q in Physics.OverlapCapsule(a + d * at + Vector3.down * 7.2f, a + d * at + Vector3.down * 5.4f, 1.1f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) if (!q.transform.IsChildOf(p)) hits.Add($"{q.name} at {at:F0} of {len:F0}"); }
            _l.Say(hits.Count == 0 ? "nothing in the strings' way" : "IN THE STRINGS' WAY: " + string.Join(", ", hits));
        }

        // ---------- the floor is lava ----------

        private static void Lava(Transform p)
        {
            Vector3 table = V(189f, -137f, -205f); (string name, Vector3 at, Vector3 size, float throws)[] seats =
            {
                ("Pink sofa, left", V(170f, -141f, -259f), V(30f, 6f, 24f), 26f), ("Pink sofa, right", V(208f, -141f, -259f), V(30f, 6f, 24f), 21f), ("Armchair", V(115f, -137.4f, -253f), V(34f, 7f, 26f), 20f), ("Blue sofa, left", V(154f, -133f, -159f), V(24f, 6f, 20f), 0f), ("Blue sofa, right", V(223f, -133f, -159f), V(24f, 6f, 20f), 0f),
            };
            Material mark = Lit("Lava_Mark", new Color(1f, 0.5f, 0.1f), 2.6f); var boxes = new List<BoxCollider>(); var marks = new List<GameObject>();
            foreach (var (name, at, size, throws) in seats)
            {
                float top = at.y; if (Physics.Raycast(at + Vector3.up * 14f, Vector3.down, out RaycastHit h, 24f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) top = h.point.y; Vector3 on = V(at.x, top, at.z); boxes.Add(Touch(p, "Seat: " + name, on + Vector3.up * 1.2f, V(size.x, 5f, size.z))); Soft(p, on + Vector3.up * 3f, V(size.x + 20f, 9f, size.z + 14f));
                if (throws > 0f) { BoxCollider b = Touch(p, "Springs of " + name, on + Vector3.up * 0.7f, V(size.x * 0.6f, 1.5f, size.z * 0.55f)); LaunchPad pad = b.gameObject.AddComponent<LaunchPad>(); _l.Set(pad, ("height", throws), ("softLanding", true), ("anySize", false), ("requiredSize", ShiftSize.Toy)); }
                Transform m = Child(p, "Still cold: " + name, on); Ring(m, on + Vector3.up * 0.5f, 5.2f, Vector3.up, mark); Transform over = Child(m, "Comes down", on + Vector3.up * 6.5f); Ring(over, over.position, 2.8f, Vector3.up, mark); over.gameObject.AddComponent<LavaMark>(); marks.Add(m.gameObject);
            }
            // between its cushions a toy walks into a fold it does not get out of: a little firmer there
            foreach (float fold in new[] { 173.2f, 206.4f }) Solid(p, V(fold, -134.9f, -158.6f), V(4f, 2.2f, 23f), Quaternion.identity, "Fold between the cushions");
            // over to the blue sofa is too far and too high for a jump: whoever played here last threw a cushion on the table
            Vector3 rim = table + V(0f, 0f, 15.4f); if (Physics.Raycast(rim + Vector3.up * 9f, Vector3.down, out RaycastHit top_, 14f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) rim = top_.point; GameObject cushion = Dressed(Model(p, "TSP_Pillow_01C", rim, V(84f, 24f, 0f), 30f, false)); Bounds cb = Seen(cushion); cushion.transform.localScale *= 12.4f / Mathf.Max(cb.size.x, cb.size.z); cb = Seen(cushion); cushion.transform.position += rim - V(cb.center.x, cb.min.y + 0.3f, cb.center.z); cb = Seen(cushion);
            Solid(p, V(cb.center.x, cb.center.y - 0.3f, cb.center.z), V(cb.size.x * 0.72f, cb.size.y * 0.8f, cb.size.z * 0.72f), Quaternion.identity, "Cushion to stand on"); BoxCollider bounce = Touch(p, "Springs of the cushion", V(cb.center.x, cb.max.y - 0.2f, cb.center.z), V(cb.size.x * 0.6f, 1.6f, cb.size.z * 0.6f)); _l.Set(bounce.gameObject.AddComponent<LaunchPad>(), ("height", 19f), ("softLanding", true), ("anySize", false), ("requiredSize", ShiftSize.Toy), ("visual", cushion.transform)); BoxCollider around = Touch(p, "Side of the cushion", cb.center, V(cb.size.x + 2f, cb.size.y, cb.size.z + 2f)); _l.Set(around.gameObject.AddComponent<LaunchPad>(), ("side", true), ("softLanding", true), ("anySize", false), ("requiredSize", ShiftSize.Toy)); _l.Say($"cushion {cb.size.x:F1} by {cb.size.z:F1}, {cb.size.y:F1} high, at {cb.center:F1}");
            BoxCollider room = Touch(p, "Where it is played", V(190f, -118f, -210f), V(190f, 92f, 220f)); Transform back = Child(p, "Back on the table", table + V(-6f, 0.6f, 4f)); back.rotation = Quaternion.Euler(0f, 180f, 0f); Transform prize = Child(p, "Goal floor-lava", table + Vector3.up * 3.4f); Star(prize, "floor-lava", prize.position); Wide(prize, 2f, true);
            _l.Set(Child(p, "The game", table).gameObject.AddComponent<LavaRun>(), ("seats", boxes.ToArray()), ("marks", marks.ToArray()), ("room", room), ("floor", -157.6f), ("back", back), ("prize", prize.gameObject), ("step", Sound("Hook_Latch_Metal_02")), ("hiss", Sounds("Hook_Fire_Whoosh").FirstOrDefault()));
            Material sign = Paper(); Quaternion face = Quaternion.Euler(-10f, 20f, 0f); Vector3 stands = table + V(-9f, 3f, 11f); Shape(PrimitiveType.Cube, p, "The rules", stands, face, V(8.4f, 6f, 0.3f), Plain("Cardboard", 0.72f, 0.56f, 0.38f, 0.05f), true);
            foreach (int s in new[] { 1, -1 }) { GameObject q = GameObject.CreatePrimitive(PrimitiveType.Quad); Object.DestroyImmediate(q.GetComponent<Collider>()); q.name = "The rules (written)"; q.transform.SetParent(p, true); q.transform.SetPositionAndRotation(stands + face * Vector3.forward * (0.18f * s), s > 0 ? face * Quaternion.Euler(0f, 180f, 0f) : face); q.transform.localScale = V(8.2f, 5.8f, 1f); q.GetComponent<MeshRenderer>().sharedMaterial = sign; }
            Back(p, "coffee table", table + Vector3.up * 3f, V(34f, 7f, 34f), back.position, 180f);
        }

        private static Material Paper()
        {
            string path = Pictures + "Sign_Lava.mat", file = Pictures + "Sign_Lava.png"; var m = AssetDatabase.LoadAssetAtPath<Material>(path); if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(file)); m.SetFloat("_Smoothness", 0.04f); EditorUtility.SetDirty(m); return m;
        }

        // ---------- off the balcony ----------

        private static void Balcony(Transform p)
        {
            Vector3 a = V(126f, 9.6f, 207.4f), b = V(464.4f, -152.3f, 218f); Rod(p, "Post on the balcony", V(126f, 1f, 203.6f), V(126f, 12f, 203.6f), 1.5f, _wood); Rod(p, "Arm", V(126f, 11.2f, 203.6f), V(126f, 11.2f, 208.2f), 0.9f, _wood); Rod(p, "Loop", V(126f, 11.2f, 207.4f), a, 0.3f, _cord);
            // where it comes down the sailors have laid two more boards beside their pier
            Physics.SyncTransforms(); float deck = Physics.Raycast(V(458.6f, -150f, 219.9f), Vector3.down, out RaycastHit h, 14f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? h.point.y : -160.2f;
            foreach (var (x, low) in new[] { (460.6f, 0.05f), (453.4f, 0.1f) }) { GameObject g = Model(p, "Wooden_Pier_1A", V(x, deck, 217.6f), V(0f, 90f, 0f), 1.86f); Physics.SyncTransforms(); g.transform.position += Vector3.up * (deck - low - g.GetComponentsInChildren<Collider>().Max(c => c.bounds.max.y)); }
            Rod(p, "Post on the pier", V(465.2f, deck - 3.5f, b.z), V(465.2f, b.y + 1.4f, b.z), 1.3f, _wood); Rod(p, "Knot", b, V(465.2f, b.y, b.z), 0.24f, _cord); Solid(p, V(465.2f, (deck + b.y) * 0.5f, b.z), V(1.1f, b.y - deck, 1.1f), Quaternion.identity, "Post to bump into");
            HandLine line = Zip(_l, p, "Balcony line (toy)", a, b, true, 5.5f, 42f, 80f, 9f, V(126f, 4.4f, 203f), V(12f, 6f, 8f), "Ride down to the pier", "A clothes line for dolls. Not for me."); Vector3 way = (b - a).normalized; Vector3 Beside(float along, float lean) => a + way * along + Quaternion.AngleAxis(lean, way) * Vector3.down * 6.6f;

            // the koi know when something comes: they leap across the last stretch, one from each side
            foreach (var (along, yaw, every, phase) in new[] { (line.Length - 48f, 0f, 3.4f, 0.1f), (line.Length - 26f, 180f, 3.4f, 0.6f) }) { Vector3 q = a + way * along; if (!Physics.Raycast(V(q.x, -150f, q.z), Vector3.down, out RaycastHit bed, 40f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || bed.point.y > -164.2f) _l.Say($"NO WATER for a koi at {q.x:F0}, {q.z:F0}: {bed.point.y:F1} {(bed.collider != null ? bed.collider.name : "nothing")}"); GameObject k = Trap(p, "LeapingKoi", V(q.x, -163.05f, q.z), yaw); _l.Set(k.GetComponent<LeapingFish>(), ("high", Mathf.Max(5f, q.y - 6.4f + 163.05f)), ("every", every), ("phase", phase)); }
            foreach (var (along, lean) in new[] { (70f, 0f), (118f, 40f), (166f, -40f), (214f, 40f) }) for (int i = 0; i < 3; i++) Coins(p, Beside(along + i * 8f, lean)); Transform goal = Child(p, "Goal balcony-ride", Beside(258f, -50f)); Star(goal, "balcony-ride", goal.position); Wide(goal, 1.9f, true);
            _l.Say($"balcony line {line.Length:F0} long, falls {(a.y - b.y) / line.Length * 100f:F0}%, the pier's deck at {deck:F1}");
            Physics.SyncTransforms(); var hits = new HashSet<string>(); for (float at = 8f; at < line.Length - 12f; at += 4f) foreach (Collider q in Physics.OverlapCapsule(a + way * at + Vector3.down * 7.4f, a + way * at + Vector3.up * 1f, 1.4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) if (!q.transform.IsChildOf(p)) hits.Add($"{q.name} at {at:F0}"); _l.Say(hits.Count == 0 ? "nothing in the balcony line's way" : "IN THE BALCONY LINE'S WAY: " + string.Join(", ", hits));
        }
    }
}
#endif
