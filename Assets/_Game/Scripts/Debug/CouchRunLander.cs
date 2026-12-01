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
    /// D-0338..D-0340, his "top of the couch should have some collectibles and can be an IDEAL landing spot from falling from
    /// the flatzone hallway, perhaps introducing another flat zone on top of the couch with some ropes and platforms,
    /// especially with battlestadium platforms and obstacles" + "include collectibles and stars of course".
    /// The couch (Couch_08): x 128..250, z -171..-129; seat cushions at y -133, the backrest's top a strip at y -113 along
    /// z -146..-138, arms at y -122. The hallway's sprint gap opens over x 68..74 (z -150), 60 west of the couch.
    /// - D-0338 the dive: coins down the glide line from the gap to the couch, star 'couch-dive' on it; coins on the seat.
    /// - D-0339 up the backrest: a bouncy inflatable on the seat by the backrest (a toy LaunchPad) throws the toy up 22.
    /// - D-0340 the couch run: a copy of the bedside run's flat zone moved onto the backrest's top (same facing: camera on
    ///   the room's side), its floor and ceiling reset to the couch, its book course and letters taken out and a Battle
    ///   Stadium course put in: inflatable platforms and a bridge, two ropes, a moving platform, hurdles; coins along it;
    ///   star 'couch-run' by its exit.
    /// Re-run safe (its own root and "bp_couch" trails replaced). Shift Jam > Build Up > Land Couch Run (D-0338..D-0340).
    /// </summary>
    public static class CouchRunLander
    {
        private const string Tag = "[CouchRun]";
        private const string RootName = "Couch Run (D-0338)";
        private const string TrailPrefix = "bp_couch";
        private const string Stadium = "Assets/_Imports/ithappy/Battle_Stadium/Prefabs/";
        private const float Top = -113f, Seat = -133f, LaneZ = -142f, LaneX = 168f;   // the backrest's top, the seat, the lane (D-0342: the run starts at x 165, so the bounce at x 152 lands the toy before its entrance)

        [MenuItem("Shift Jam/Build Up/Land Couch Run (D-0338..D-0340)")]
        public static void Land()
        {
            var log = new StringBuilder();
            bool ok = true;
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != "Assets/_Game/Scenes/Greybox.unity")
                scene = EditorSceneManager.OpenScene("Assets/_Game/Scenes/Greybox.unity", OpenSceneMode.Single);
            else if (scene.isDirty && !Application.isBatchMode) { Debug.LogWarning($"{Tag} Greybox has unsaved changes: nothing done."); return; }

            GameObject old = scene.GetRootGameObjects().FirstOrDefault(g => g.name == RootName);
            if (old != null) Object.DestroyImmediate(old);
            var root = new GameObject(RootName).transform;
            var all = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToList();
            Transform Find(string name) => all.FirstOrDefault(t => t != null && t.name == name);
            Transform template = Find("WayBackStar");

            var set = Resources.Load<ObjectiveSet>("ObjectiveSet");
            AddStar(set, "couch-dive", "Couch dive", "Downstairs", log);
            AddStar(set, "couch-run", "Couch run", "Downstairs", log);

            // ---------------------------------------------------------------- D-0338 the dive
            var dive = Child(root, "Dive (D-0338)");
            if (template != null) Star(template, dive, "Dive Star", "couch-dive", new Vector3(116f, -92f, -150f), log);

            // ---------------------------------------------------------------- D-0339 up the backrest
            var bounce = Child(root, "Seat bounce (D-0339)");
            GameObject pad = Place(Stadium + "Inflatable/platform_002.prefab", bounce, new Vector3(152f, Seat, -149f), 7f, log);
            if (pad != null)
            {
                Bounds pb = Box(pad.transform);
                var trig = new GameObject("Bounce") { layer = LayerMask.NameToLayer("Ignore Raycast") };
                trig.transform.SetParent(bounce, false);
                trig.transform.position = new Vector3(pb.center.x, pb.max.y + 1f, pb.center.z);
                var bc = trig.AddComponent<BoxCollider>(); bc.isTrigger = true; bc.size = new Vector3(pb.size.x * 0.8f, 3f, pb.size.z * 0.8f);
                var lp = trig.AddComponent<LaunchPad>();
                var so = new SerializedObject(lp);
                so.FindProperty("anySize").boolValue = false;
                so.FindProperty("requiredSize").intValue = (int)ShiftSize.Toy;
                so.FindProperty("height").floatValue = 24f;
                so.FindProperty("visual").objectReferenceValue = pad.transform;
                so.ApplyModifiedPropertiesWithoutUndo();
                log.AppendLine($"{Tag} D-0339 a bouncy inflatable on the seat at {pb.center}, throwing a toy 24 up (the backrest's top is 20 over the seat)");
            }
            else ok = false;

            // ---------------------------------------------------------------- D-0340 the couch run
            var run = Child(root, "Couch run (D-0340)");
            Transform source = Find("FlatZone_BedsideBooks");
            if (source != null)
            {
                GameObject zone = Object.Instantiate(source.gameObject, run);
                zone.name = "FlatZone_CouchRun";
                zone.transform.position = new Vector3(LaneX, Top, LaneZ);
                // D-0348: turned half round. The bedside's lane runs west (its camera on the wall side, Lane facing +z), and
                // the couch course runs east from LaneX with the camera on the room's side: unturned, the zone's box, rail
                // and rifts lay west of the course (x 104..170 against a course at 177..229), so the run could not be entered.
                zone.transform.rotation = Quaternion.Euler(0f, 180f, 0f) * source.rotation;
                // the bedside's own course and letters stay at the bedside
                foreach (Transform t in zone.transform.Cast<Transform>().Where(t => t.name == "Books and bridges" || t.name.StartsWith("Letter_")).ToList())
                    Object.DestroyImmediate(t.gameObject);
                var fz = zone.GetComponent<FlatZone>();
                var so = new SerializedObject(fz);
                so.FindProperty("floor").floatValue = Top - 1f;
                // D-0358: the box and the ceiling reach over the whole course (the ropes hang from Top + 15): a toy that rose
                // out of the bedside's low box was let go mid-run (the camera swung back, the lane let go on the backrest)
                so.FindProperty("ceiling").floatValue = Top + 20f;
                so.FindProperty("centre").vector3Value = new Vector3(-31f, 9f, 0f);
                so.FindProperty("size").vector3Value = new Vector3(66f, 22f, 7f);
                so.FindProperty("alwaysCut").arraySize = 0;
                so.ApplyModifiedPropertiesWithoutUndo();
                log.AppendLine($"{Tag} D-0340 flat zone copied onto the backrest at ({LaneX}, {Top}, {LaneZ}); floor {Top - 1f}, ceiling {Top + 20f}; its books and letters taken out");
                // D-0358: low rails (unseen, Ignore Raycast) on the backrest's edges: the whole wall side, the arm end, the
                // seat side but where the bounce comes up (a fall to the seat side only lands on the seat)
                var rails = new GameObject("Couch rails (D-0358)") { layer = 2 };
                rails.transform.SetParent(run, false);
                void Rail(Vector3 c, Vector3 sz) { var bc = rails.AddComponent<BoxCollider>(); bc.center = c; bc.size = sz; }
                Rail(new Vector3(189f, Top + 0.75f, -138.2f), new Vector3(122f, 1.5f, 0.4f));
                Rail(new Vector3(128.2f, Top + 0.75f, LaneZ), new Vector3(0.4f, 1.5f, 8f));
                Rail(new Vector3(135f, Top + 0.75f, -145.8f), new Vector3(14f, 1.5f, 0.4f));
                Rail(new Vector3(206f, Top + 0.75f, -145.8f), new Vector3(88f, 1.5f, 0.4f));

                // the course along the lane (x from the lane's point; heights over the backrest's top)
                float X(float along) => LaneX + along;
                Place(Stadium + "Inflatable/wall_001.prefab", run, new Vector3(X(9f), Top, LaneZ), 3f, log, "hurdle");
                Place(Stadium + "Inflatable/platform_001.prefab", run, new Vector3(X(16f), Top + 3f, LaneZ), 4.5f, log, "step");
                Place(Stadium + "Inflatable/platform_001.prefab", run, new Vector3(X(22f), Top + 6f, LaneZ), 4.5f, log, "step");
                Place(Stadium + "Inflatable/bridge_001.prefab", run, new Vector3(X(31f), Top + 7.5f, LaneZ), 11f, log, "bridge");
                Rope(Find("Rope_Hall2"), run, new Vector3(X(39.5f), Top + 15f, LaneZ), log);
                Place(Stadium + "Inflatable/platform_002.prefab", run, new Vector3(X(45f), Top + 6f, LaneZ), 4f, log, "landing");
                Rope(Find("Rope_Hall3"), run, new Vector3(X(49f), Top + 14f, LaneZ), log);
                Transform shuttle = Find("Shuttle book");
                if (shuttle != null)
                {
                    var lift = Object.Instantiate(shuttle.gameObject, run);
                    lift.name = "Couch lift";
                    Bounds lb = Box(lift.transform);
                    lift.transform.position += new Vector3(X(54f), Top + 2f, LaneZ) - new Vector3(lb.center.x, lb.max.y, lb.center.z);
                    var lso = new SerializedObject(lift.GetComponent<RidingPlatform>());
                    lso.FindProperty("travel").vector3Value = new Vector3(0f, 7f, 0f);
                    lso.FindProperty("seconds").floatValue = 2.2f;
                    lso.FindProperty("rest").floatValue = 0.8f;
                    lso.ApplyModifiedPropertiesWithoutUndo();
                    log.AppendLine($"{Tag} D-0340 a lift (copy of the bedside shuttle) at x {X(54f)}, rising 7 every 2.2 s");
                }
                Place(Stadium + "Obstacles/box_001.prefab", run, new Vector3(X(58.5f), Top, LaneZ), 2.4f, log, "box");
                if (template != null) Star(template, run, "Couch Run Star", "couch-run", new Vector3(X(60.5f), Top + 4.5f, LaneZ), log);
            }
            else { log.AppendLine($"{Tag} NOT: no FlatZone_BedsideBooks to copy"); ok = false; }

            // ---------------------------------------------------------------- coins
            Physics.SyncTransforms();
            var trails = new List<CollectibleTrails.Trail>
            {
                Trail("_dive_hi", "Downstairs", new[] { "82,-158,-150", "102,-158,-150" }, 4, 112f),
                Trail("_dive_lo", "Downstairs", new[] { "108,-158,-150", "124,-158,-150" }, 3, 78f),
                Trail("_seat", "Downstairs", new[] { "140,-130,-160", "236,-130,-160" }, 8, 1.2f),
                Trail("_run", "Downstairs", new[] { $"{LaneX + 2f},-112,{LaneZ}", $"{LaneX + 62f},-112,{LaneZ}" }, 12, 1.2f),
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

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            log.AppendLine($"{Tag} {(ok ? "LANDED" : "LANDED WITH GAPS")} and saved.");
            Debug.Log(log.ToString());
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }

        private static CollectibleTrails.Trail Trail(string name, string zone, string[] points, int per, float lift) =>
            new CollectibleTrails.Trail { name = TrailPrefix + name, zone = zone, waypoints = points, perSegment = per, lift = lift, size = 1.2f };

        /// <summary>A Battle Stadium piece, scaled so its widest side is <paramref name="wide"/>, its bottom on
        /// <paramref name="at"/>.y, centred on its x and z; a box collider added when it has none.</summary>
        private static GameObject Place(string path, Transform parent, Vector3 at, float wide, StringBuilder log, string what = null)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) { log.AppendLine($"{Tag} NOT: no {path}"); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            Bounds b = Box(go.transform);
            float big = Mathf.Max(b.size.x, b.size.z);
            if (big > 1e-4f) go.transform.localScale *= wide / big;
            b = Box(go.transform);
            go.transform.position += new Vector3(at.x - b.center.x, at.y - b.min.y, at.z - b.center.z);
            foreach (MonoBehaviour mb in go.GetComponentsInChildren<MonoBehaviour>(true)) mb.enabled = false;   // the pack's own motion scripts stay still
            if (go.GetComponentInChildren<Collider>() == null)
            {
                b = Box(go.transform);
                var bc = go.AddComponent<BoxCollider>();
                bc.center = go.transform.InverseTransformPoint(b.center);
                Vector3 s = go.transform.lossyScale;
                bc.size = new Vector3(b.size.x / Mathf.Abs(s.x), b.size.y / Mathf.Abs(s.y), b.size.z / Mathf.Abs(s.z));
            }
            log.AppendLine($"{Tag} {(what ?? prefab.name)}: {prefab.name} at {go.transform.position}, {wide:0.#} wide");
            return go;
        }

        private static void Rope(Transform source, Transform parent, Vector3 at, StringBuilder log)
        {
            if (source == null) { log.AppendLine($"{Tag} NOT: no rope to copy"); return; }
            var r = Object.Instantiate(source.gameObject, parent);
            r.name = "Couch rope";
            r.transform.position = at;
            log.AppendLine($"{Tag} rope (a copy of {source.name}) hung at {at}");
        }

        private static void Star(Transform template, Transform parent, string name, string id, Vector3 at, StringBuilder log)
        {
            var go = Object.Instantiate(template.gameObject, parent);
            go.name = name;
            go.transform.position = at;
            var so = new SerializedObject(go.GetComponent<WayBackStar>());
            so.FindProperty("starId").stringValue = id;
            so.FindProperty("unlockZone").stringValue = "downstairs";
            so.FindProperty("trail").arraySize = 0;
            so.ApplyModifiedPropertiesWithoutUndo();
            log.AppendLine($"{Tag} STAR {name}: '{id}' at {at}");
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

        private static Transform Child(Transform parent, string name)
        {
            var t = new GameObject(name).transform; t.SetParent(parent, false); return t;
        }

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
