#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ShiftJam
{
    /// <summary>
    /// D-0326..D-0328, his 30 Nov 17:4x asks for the bedroom: "polish under the bed", "add more stars and collectibles ...
    /// more verticality and more moving platforms", "the book run in the bedroom doesnt have a flat zone rift", "can we add
    /// that Ocarina of Time like fog under the bed". Re-run safe: it replaces its own root and trails.
    /// - D-0326 under the bed: the fog fills the space (8 high, thicker), slow dust motes in the dark, a faint purple glow
    ///   from the star lamp's side, four lost toys at the edges, a coin trail leading in.
    /// - D-0327 the claw machine summit: an updraft fan beside the machine lifts the toy over its top (85 high); a gold star
    ///   'claw-summit' and coins up there.
    /// - D-0328 the lamp ride: from the summit a moving book carries the toy across the room toward the planet lamp; a
    ///   gold star 'lamp-ride' hangs under the lamp at the ride's end (a miss is a glide down on the plane).
    /// - The bedside run's way in: a second rift sheet facing the room (the first faces along the lane, so from the
    ///   room it was seen edge-on, invisible).
    /// Run: Shift Jam > Build Up > Land Bedroom Plus, or -executeMethod ShiftJam.BedroomPlusLander.Land
    /// </summary>
    public static class BedroomPlusLander
    {
        private const string Tag = "[BedroomPlus]";
        private const string RootName = "Bedroom Plus (D-0326)";
        private const string TrailPrefix = "bp_";
        private const string FanPiece = "Assets/_Game/Prefabs/Pieces/Traversal/UpdraftFan.prefab";
        private const string Toys = "Assets/_Imports/ithappy/Playroom/Prefabs/";

        [MenuItem("Shift Jam/Build Up/Land Bedroom Plus (D-0326..D-0328)")]
        public static void Land()
        {
            var log = new StringBuilder();
            bool ok = true;
            Scene open = SceneManager.GetActiveScene();
            if (open.path == "Assets/_Game/Scenes/Greybox.unity" && open.isDirty && !Application.isBatchMode)
            {
                Debug.LogWarning($"{Tag} Greybox has unsaved changes in the editor: nothing done (save or revert them first).");
                return;
            }
            var scene = EditorSceneManager.OpenScene("Assets/_Game/Scenes/Greybox.unity", OpenSceneMode.Single);
            GameObject old = scene.GetRootGameObjects().FirstOrDefault(g => g.name == RootName);
            if (old != null) Object.DestroyImmediate(old);
            var root = new GameObject(RootName).transform;
            var all = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToList();
            Transform Find(string name) => all.FirstOrDefault(t => t != null && t.name == name);

            var set = Resources.Load<ObjectiveSet>("ObjectiveSet");
            AddStar(set, "claw-summit", "Claw machine summit", "Bedroom", log);
            AddStar(set, "lamp-ride", "Lamp ride", "Bedroom", log);

            // ---------------------------------------------------------------- D-0326 under the bed
            var under = new GameObject("Under the bed (D-0326)").transform; under.SetParent(root, false);
            Transform fog = Find("Fog: Under the bed");
            if (fog != null && fog.TryGetComponent(out GroundFog gf))
            {
                Vector2 plan = new Vector2(51f, 91f);
                gf.Setup(plan, 8f, 3f);
                EditorUtility.SetDirty(gf);
                var fs = Resources.Load<GroundFogSettings>("GroundFogSettings");
                if (fs != null) foreach (var p in fs.patches) if (p != null && p.name == "Under the bed") { p.height = 8f; p.density = 3f; EditorUtility.SetDirty(fs); }
                log.AppendLine($"{Tag} D-0326 fog under the bed: 8 high (was 2.6), thickness 3 (was 1.3), {plan.x} x {plan.y}");
            }
            else { log.AppendLine($"{Tag} NOT: no 'Fog: Under the bed' (land the world pass first)"); ok = false; }

            Motes(under, new Vector3(99f, 5f, 0f), new Vector3(58f, 9f, 104f));
            var glow = new GameObject("Purple glow").AddComponent<Light>();
            glow.transform.SetParent(under, false);
            glow.transform.position = new Vector3(112f, 4f, 15f);
            glow.type = LightType.Point; glow.range = 38f; glow.intensity = 0.6f; glow.color = new Color(0.62f, 0.4f, 1f); glow.shadows = LightShadows.None;
            log.AppendLine($"{Tag} D-0326 dust motes under the bed, a purple glow at {glow.transform.position}");

            (string piece, Vector2 at, float turn)[] lost =
            {
                ("Toys/Ball_01", new Vector2(118f, 38f), 0f),
                ("Wooden_Toys/Wooden_Car_01", new Vector2(116f, 30f), 35f),
                ("Stationery/Paper_Block_01", new Vector2(118f, -38f), 70f),
                ("Toys/Basketball_Ball_01", new Vector2(84f, -38f), 0f),   // D-0355: in from the sheet (it clipped through at 76, -48)
            };
            foreach (var l in lost)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Toys + l.piece + ".prefab");
                if (prefab == null) { log.AppendLine($"{Tag} lost toy {l.piece}: no prefab"); continue; }
                if (!Ground(new Vector3(l.at.x, 9f, l.at.y), 20f, out RaycastHit hit)) continue;
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, under);
                go.transform.SetPositionAndRotation(hit.point, Quaternion.Euler(0f, l.turn, 0f));
                log.AppendLine($"{Tag} D-0326 lost toy {prefab.name} at {hit.point}");
            }

            // ---------------------------------------------------------------- D-0327 the claw machine summit
            var summit = new GameObject("Claw summit (D-0327)").transform; summit.SetParent(root, false);
            var fanPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(FanPiece);
            if (fanPrefab != null && Ground(new Vector3(-46f, 20f, 95f), 40f, out RaycastHit fh))
            {
                var fan = (GameObject)PrefabUtility.InstantiatePrefab(fanPrefab, summit);
                fan.name = "Fan to the claw machine's top";
                fan.transform.position = fh.point;
                Updraft up = fan.GetComponentInChildren<Updraft>();
                BoxCollider column = up != null ? up.GetComponent<BoxCollider>() : null;
                if (column != null)
                {
                    float scaleY = Mathf.Max(1e-4f, Mathf.Abs(column.transform.lossyScale.y));
                    float bottom = column.transform.TransformPoint(column.center - Vector3.up * column.size.y * 0.5f).y;
                    float want = 96f - bottom;
                    Vector3 size = column.size; float grow = want / scaleY - size.y; size.y = want / scaleY;
                    column.size = size; column.center += Vector3.up * grow * 0.5f;
                }
                log.AppendLine($"{Tag} D-0327 fan at {fh.point}, its column to y 96 ({(column != null ? "made taller" : "NO column")})");
            }
            else { log.AppendLine($"{Tag} NOT: the summit fan"); ok = false; }

            // the claw machine's top has no collider of its own: a lid the toy can stand on, flush with its drawn top
            Transform claw = Find("ClawMachine");
            if (claw != null)
            {
                Bounds cb = Box(claw);
                var lid = new GameObject("Claw machine lid") { layer = 0 };
                lid.transform.SetParent(summit, false);
                lid.transform.position = new Vector3(cb.center.x, cb.max.y - 0.25f, cb.center.z);
                lid.AddComponent<BoxCollider>().size = new Vector3(cb.size.x, 0.5f, cb.size.z);
                Physics.SyncTransforms();
                log.AppendLine($"{Tag} D-0327 a walkable lid over the claw machine at y {cb.max.y:F1} ({cb.size.x:F0} x {cb.size.z:F0})");
            }
            Transform template = Find("WayBackStar");
            float clawTop = 85f;
            if (Physics.Raycast(new Vector3(-95f, 200f, 95f), Vector3.down, out RaycastHit ch, 200f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && ch.point.y > 75f) clawTop = ch.point.y;
            else log.AppendLine($"{Tag} the claw machine's top has no collider found from above: the star is placed at y 85 anyway");
            if (template != null) ok &= Star(template, summit, "Summit Star", "claw-summit", new Vector3(-95f, clawTop + 1.6f, 95f), log);

            // ---------------------------------------------------------------- D-0328 the lamp ride
            var ride = new GameObject("Lamp ride (D-0328)").transform; ride.SetParent(root, false);
            Transform shuttle = Find("Shuttle book");
            if (shuttle != null && shuttle.GetComponent<RidingPlatform>() != null)
            {
                var book = Object.Instantiate(shuttle.gameObject, ride);
                book.name = "Lamp ride book";
                book.transform.localScale = shuttle.lossyScale * 1.6f;
                Bounds bb = Box(book.transform);
                Vector3 start = new Vector3(-64f, 76f, 80f), end = new Vector3(-22f, 76f, 22f);
                book.transform.position += start - new Vector3(bb.center.x, bb.max.y, bb.center.z);
                var so = new SerializedObject(book.GetComponent<RidingPlatform>());
                so.FindProperty("travel").vector3Value = end - start;
                so.FindProperty("seconds").floatValue = 4.5f;
                so.FindProperty("rest").floatValue = 1.2f;
                so.ApplyModifiedPropertiesWithoutUndo();
                log.AppendLine($"{Tag} D-0328 ride: a book from {start} to {end} (its top at 76), 4.5 s each way, 1.2 s at each end");
                if (template != null) ok &= Star(template, ride, "Lamp Star", "lamp-ride", new Vector3(-12f, 79f, 12f), log);
            }
            else { log.AppendLine($"{Tag} NOT: no 'Shuttle book' to copy (land the world pass first)"); ok = false; }

            // ---------------------------------------------------------------- the bedside run's rift, facing the room
            Transform entrance = all.FirstOrDefault(t => t != null && t.name == "Entrance" && t.parent != null && t.parent.name == "FlatZone_BedsideBooks");
            Transform sheet = entrance != null ? entrance.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Sheet") : null;
            if (sheet != null)
            {
                foreach (Transform t in entrance.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("Sheet (room")).ToList()) Object.DestroyImmediate(t.gameObject);
                // copies turned a quarter round the vertical, one each way, so one of them faces the room whichever side
                // the sheet's look draws on
                for (int k = -1; k <= 1; k += 2)
                {
                    var face = Object.Instantiate(sheet.gameObject, sheet.parent);
                    face.name = "Sheet (room " + (k < 0 ? "a" : "b") + ")";
                    face.transform.position = sheet.position + Vector3.back * 0.6f;
                    face.transform.rotation = Quaternion.AngleAxis(90f * k, Vector3.up) * sheet.rotation;
                }
                log.AppendLine($"{Tag} bedside rift: sheets facing the room at {sheet.position + Vector3.back * 0.6f}");
            }
            else { log.AppendLine($"{Tag} NOT: no bedside Entrance/Sheet"); ok = false; }

            // ---------------------------------------------------------------- coins
            var trails = new List<CollectibleTrails.Trail>
            {
                new CollectibleTrails.Trail { name = TrailPrefix + "underbed", zone = "R1_Bedroom", waypoints = new[] { "72,0,6", "96,0,16", "118,0,32" }, perSegment = 3, lift = 1.2f, size = 1.2f },
                new CollectibleTrails.Trail { name = TrailPrefix + "claw_top", zone = "R1_Bedroom", waypoints = new[] { $"-114,{clawTop + 0.5f:0.#},95", $"-80,{clawTop + 0.5f:0.#},95" }, perSegment = 5, lift = 1.2f, size = 1.2f },
            };
            var asset = AssetDatabase.LoadAssetAtPath<CollectibleTrails>(CollectibleTrails.AssetPath);
            if (asset != null)
            {
                var list = (asset.trails ?? new CollectibleTrails.Trail[0]).Where(t => t == null || !t.name.StartsWith(TrailPrefix)).ToList();
                list.AddRange(trails);
                asset.trails = list.ToArray();
                EditorUtility.SetDirty(asset);
                AssetDatabase.SaveAssets();
                string report = CollectibleBuilder.Land(scene);
                foreach (string l in (report ?? "").Split('\n')) if (l.Contains(TrailPrefix) || l.Contains("LANDED")) log.AppendLine($"{Tag}   {l.Trim()}");
            }
            else { log.AppendLine($"{Tag} NOT: no coin trails asset"); ok = false; }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            log.AppendLine($"{Tag} {(ok ? "LANDED" : "LANDED WITH GAPS")} and saved.");
            Debug.Log(log.ToString());
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }

        private static void Motes(Transform parent, Vector3 centre, Vector3 size)
        {
            var go = new GameObject("Dust motes");
            go.transform.SetParent(parent, false);
            go.transform.position = centre;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true; main.playOnAwake = true; main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(6f, 10f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.02f, 0.15f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.2f);
            main.startColor = new Color(1f, 0.92f, 0.8f, 0.5f);
            main.maxParticles = 160;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission; em.rateOverTime = 16f;
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = size;
            var noise = ps.noise; noise.enabled = true; noise.strength = 0.15f; noise.frequency = 0.2f;
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var pr = go.GetComponent<ParticleSystemRenderer>();
            Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (sh != null)
            {
                string path = "Assets/_Game/Art/WorldPass/DustMote.mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); }
                m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 2f);   // transparent, additive
                m.SetColor("_BaseColor", new Color(1f, 0.9f, 0.75f, 0.6f));
                m.renderQueue = 3000;
                EditorUtility.SetDirty(m);
                pr.sharedMaterial = m;
            }
            pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private static bool Star(Transform template, Transform parent, string name, string id, Vector3 at, StringBuilder log)
        {
            var go = Object.Instantiate(template.gameObject, parent);
            go.name = name;
            go.transform.position = at;
            var so = new SerializedObject(go.GetComponent<WayBackStar>());
            so.FindProperty("starId").stringValue = id;
            so.FindProperty("unlockZone").stringValue = "bedroom";
            so.FindProperty("trail").arraySize = 0;
            so.ApplyModifiedPropertiesWithoutUndo();
            log.AppendLine($"{Tag} STAR {name}: '{id}' at {at}");
            return true;
        }

        private static void AddStar(ObjectiveSet set, string id, string title, string room, StringBuilder log)
        {
            if (set == null) return;
            var so = new SerializedObject(set);
            SerializedProperty stars = so.FindProperty("stars");
            for (int i = 0; i < stars.arraySize; i++) if (stars.GetArrayElementAtIndex(i).FindPropertyRelative("id").stringValue == id) return;
            stars.arraySize++;
            SerializedProperty e = stars.GetArrayElementAtIndex(stars.arraySize - 1);
            e.FindPropertyRelative("id").stringValue = id;
            e.FindPropertyRelative("title").stringValue = title;
            e.FindPropertyRelative("room").stringValue = room;
            e.FindPropertyRelative("doneWhen").arraySize = 0;
            so.ApplyModifiedPropertiesWithoutUndo();
            log.AppendLine($"{Tag} OBJECTIVESET: added star '{id}' \"{title}\"; stars now {stars.arraySize}");
        }

        private static bool Ground(Vector3 from, float reach, out RaycastHit hit) =>
            Physics.Raycast(from, Vector3.down, out hit, reach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

        private static Bounds Box(Transform t)
        {
            Renderer[] rs = t.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(t.position, Vector3.zero);
            Bounds b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            return b;
        }
    }
}
#endif
