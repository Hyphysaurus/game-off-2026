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
    /// D-0419: the house's outer brick made solid (his 7 Dec "no collision on some of the outdoor walls of the house").
    /// Measures first, from the garden in: rows of level rays at every side of the house, every 2 across and every 2 up,
    /// each meeting the first face of the house that can be SEEN from there (a stand-in collider on every drawn mesh of the
    /// rooms and the shell, on a spare layer, thrown away after), then asking whether anything SOLID stands within 2 of
    /// that face. A face seen but not solid is a way through. Then lands HouseShellBuilder.LandSolidWalls, measures again,
    /// lists whatever the new boxes overlap, and saves Greybox only when no brick of the shell is still open and no box
    /// reaches into what is kept clear.
    /// Menu: Shift Jam > House > Land Solid Shell Walls (D-0419). Headless:
    /// -executeMethod ShiftJam.ShellWallsLander.SurveyBatch (measures only, saves nothing) or .RunBatch (lands, saves).
    /// </summary>
    public static class ShellWallsLander
    {
        private const string Tag = "[ShellWalls]";
        private const string ScenePath = "Assets/_Game/Scenes/Greybox.unity";
        private const int SeenLayer = 31;       // unnamed in the project: only the stand-ins live on it, only while measuring
        private const float Step = 2f;
        private const float Near = 2f;          // solid within this of the seen face counts as that face being solid
        private static bool _failed;

        [MenuItem("Shift Jam/House/Land Solid Shell Walls (D-0419)")]
        public static void LandMenu() => Debug.Log(Land());

        public static void SurveyBatch()
        {
            _failed = false;
            var log = new StringBuilder();
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Survey(scene, log, "AS IT IS");
            log.AppendLine($"{Tag} survey only; nothing saved.");
            Debug.Log(log.ToString());
            EditorApplication.Exit(0);
        }

        public static void RunBatch()
        {
            string report = Land();
            Debug.Log(report);
            EditorApplication.Exit(_failed ? 1 : 0);
        }

        public static string Land()
        {
            _failed = false;
            var log = new StringBuilder();
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            else if (scene.isDirty && !Application.isBatchMode) return $"{Tag} Greybox has unsaved changes: nothing done.";

            Dictionary<string, int> before = Survey(scene, log, "BEFORE");
            string picture = Picture(scene);
            log.Append(HouseShellBuilder.LandSolidWalls(scene));
            Physics.SyncTransforms();
            Dictionary<string, int> after = Survey(scene, log, "AFTER");
            Overlaps(scene, log);

            int shellBefore = before.Where(p => p.Key.Contains("House Shell")).Sum(p => p.Value);
            int shellAfter = after.Where(p => p.Key.Contains("House Shell")).Sum(p => p.Value);
            log.AppendLine($"{Tag} rays through the shell's brick: {shellBefore} before, {shellAfter} after.");
            if (shellAfter > 0) { _failed = true; log.AppendLine($"{Tag} NOT: the shell's brick is still open somewhere (listed under AFTER)."); }
            if (Picture(scene) != picture) { _failed = true; log.AppendLine($"{Tag} NOT: the shell's picture changed."); }
            else log.AppendLine($"{Tag} the shell's picture is untouched ({picture}).");

            if (_failed) { log.AppendLine($"{Tag} A MEASURE FAILED: nothing saved."); return log.ToString(); }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            log.AppendLine($"{Tag} LANDED and saved.");
            return log.ToString();
        }

        // ---------------------------------------------------------------------------------------------- the survey

        /// <summary>Seen-but-not-solid rays from the garden, by the drawn object they met (its path in the house). Prints
        /// the largest.</summary>
        private static Dictionary<string, int> Survey(Scene scene, StringBuilder log, string label)
        {
            var leaks = new Dictionary<string, int>();
            List<Bounds> drops = WaysDown(scene);
            int onPurpose = 0;
            var s = AssetDatabase.LoadAssetAtPath<HouseShellSettings>(HouseShellSettings.AssetPath);
            Transform house = s != null ? Objectives.Resolve(scene, s.houseRoot) : null;
            if (house == null) { _failed = true; log.AppendLine($"{Tag} NOT: no house root."); return leaks; }
            var yard = AssetDatabase.LoadAssetAtPath<GaiaYardSettings>(GaiaYardSettings.AssetPath);
            float ground = yard != null ? yard.groundY : -160.3f;

            // stand-ins: a mesh collider on the seen layer for every drawn mesh of the rooms and the shell
            var standIns = new List<GameObject>();
            var source = new Dictionary<Collider, string>();
            bool any = false; Bounds all = default;
            foreach (Transform room in house)
            {
                bool shell = room.name.StartsWith("House Shell");
                if (!shell && !HouseTiles.IsRoom(room, s)) continue;
                foreach (MeshRenderer mr in room.GetComponentsInChildren<MeshRenderer>(false))
                {
                    if (!mr.enabled) continue;
                    MeshFilter mf = mr.GetComponent<MeshFilter>();
                    if (mf == null || mf.sharedMesh == null) continue;
                    var go = new GameObject("SeenStandIn") { hideFlags = HideFlags.HideAndDontSave, layer = SeenLayer };
                    go.transform.SetPositionAndRotation(mr.transform.position, mr.transform.rotation);
                    go.transform.localScale = mr.transform.lossyScale;
                    var mc = go.AddComponent<MeshCollider>();
                    mc.sharedMesh = mf.sharedMesh;
                    standIns.Add(go);
                    source[mc] = Path(mr.transform, house);
                    if (!any) { all = mr.bounds; any = true; } else all.Encapsulate(mr.bounds);
                }
            }
            Physics.SyncTransforms();
            bool backfaces = Physics.queriesHitBackfaces;
            Physics.queriesHitBackfaces = false;   // only faces turned to the garden are seen from it
            int seenMask = 1 << SeenLayer;
            int solidMask = 0;
            for (int l = 0; l < 32; l++) if (l != SeenLayer && !Physics.GetIgnoreLayerCollision(0, l)) solidMask |= 1 << l;   // what the player (Default) meets
            int rays = 0, seen = 0, open = 0;
            var where = new Dictionary<string, Vector3>();
            var samples = new List<string>();
            try
            {
                float y0 = ground + 0.5f, y1 = all.max.y;
                foreach (Vector3 dir in new[] { Vector3.right, Vector3.left, Vector3.forward, Vector3.back })
                {
                    bool alongX = Mathf.Abs(dir.x) > 0f;   // the ray runs along x: the rows run along z
                    float startAt = alongX ? (dir.x > 0f ? all.min.x - 5f : all.max.x + 5f) : (dir.z > 0f ? all.min.z - 5f : all.max.z + 5f);
                    float length = (alongX ? all.size.x : all.size.z) + 10f;
                    float c0 = alongX ? all.min.z : all.min.x, c1 = alongX ? all.max.z : all.max.x;
                    for (float c = c0; c <= c1; c += Step)
                        for (float y = y0; y <= y1; y += Step)
                        {
                            var from = alongX ? new Vector3(startAt, y, c) : new Vector3(c, y, startAt);
                            rays++;
                            if (!Physics.Raycast(from, dir, out RaycastHit hv, length, seenMask, QueryTriggerInteraction.Ignore)) continue;
                            seen++;
                            if (Physics.Raycast(hv.point - dir * Near, dir, Near * 2f, solidMask, QueryTriggerInteraction.Ignore)) continue;
                            if (drops.Any(d => d.Contains(hv.point))) { onPurpose++; continue; }
                            open++;
                            string key = source.TryGetValue(hv.collider, out string p) ? p : hv.collider.name;
                            leaks[key] = leaks.TryGetValue(key, out int n) ? n + 1 : 1;
                            if (!where.ContainsKey(key)) where[key] = hv.point;
                            if (samples.Count < 16 && key.Contains("House Shell") && open < 60000 && leaks[key] <= 16)
                                samples.Add($"at ({hv.point.x:F2}, {hv.point.y:F2}, {hv.point.z:F2}) going {dir}, face normal {hv.normal}");
                        }
                }
            }
            finally
            {
                Physics.queriesHitBackfaces = backfaces;
                foreach (GameObject go in standIns) Object.DestroyImmediate(go);
                Physics.SyncTransforms();
            }
            log.AppendLine($"{Tag} {label}: {rays} rays from the garden (every {Step} across and up, y {ground + 0.5f:F0}..{all.max.y:F0}, over x {all.min.x:F0}..{all.max.x:F0}, z {all.min.z:F0}..{all.max.z:F0}); {seen} met a face of the house; {open} of those met nothing solid within {Near} of it{(onPurpose > 0 ? $" ({onPurpose} more open on purpose: across a way down, D-0390)" : "")}.");
            foreach (var p in leaks.OrderByDescending(p => p.Value).Take(40))
                log.AppendLine($"{Tag}   {p.Value,6} through {p.Key} (first at {where[p.Key].x:F0}, {where[p.Key].y:F0}, {where[p.Key].z:F0})");
            if (open < 1000) foreach (string sm in samples) log.AppendLine($"{Tag}     shell open {sm}");
            if (leaks.Count > 40) log.AppendLine($"{Tag}   ... and {leaks.Count - 40} more object(s), {leaks.OrderByDescending(p => p.Value).Skip(40).Sum(p => p.Value)} rays.");
            return leaks;
        }

        // ---------------------------------------------------------------------------------------------- what the boxes touch

        /// <summary>Every solid thing a new box reaches into (a hair inside its faces), by name: a room's own wall or floor
        /// is expected; anything of the tracks, the rides or the porches is not, and fails the landing.</summary>
        private static void Overlaps(Scene scene, StringBuilder log)
        {
            var s = AssetDatabase.LoadAssetAtPath<HouseShellSettings>(HouseShellSettings.AssetPath);
            Transform house = Objectives.Resolve(scene, s.houseRoot);
            Transform holder = house != null ? house.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Walls Solid (D-0419)") : null;
            if (holder == null) { if (s.wallsSolid) { _failed = true; log.AppendLine($"{Tag} NOT: no Walls Solid (D-0419) after landing."); } return; }
            var hits = new Dictionary<string, int>();
            var buffer = new Collider[64];
            foreach (BoxCollider box in holder.GetComponents<BoxCollider>())
            {
                Bounds bb = box.bounds;
                int n = Physics.OverlapBoxNonAlloc(bb.center, Vector3.Max(bb.extents - Vector3.one * 0.02f, Vector3.one * 0.005f), buffer, Quaternion.identity, Physics.AllLayers, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < n; i++)
                {
                    if (buffer[i].transform == holder) continue;
                    string key = Path(buffer[i].transform, house);
                    hits[key] = hits.TryGetValue(key, out int k) ? k + 1 : 1;
                }
            }
            log.AppendLine($"{Tag} the {holder.GetComponents<BoxCollider>().Length} new boxes reach into {hits.Count} solid thing(s):");
            foreach (var p in hits.OrderByDescending(p => p.Value)) log.AppendLine($"{Tag}   {p.Value,4} x {p.Key}");
            foreach (string kept in s.keepClear)
                if (!string.IsNullOrEmpty(kept) && hits.Keys.Any(k => ("Environment/Zones/" + k).StartsWith(kept) || k.Contains("/Track/") || k.EndsWith("/Track")))
                { _failed = true; log.AppendLine($"{Tag} NOT: a box reaches into what is kept clear ({kept})."); break; }
        }

        // ---------------------------------------------------------------------------------------------- helpers

        /// <summary>Each way down's drop box a body's width round, from its top to Drop Depth under it (as the shell leaves
        /// it open, D-0390), a hair wider for the measure.</summary>
        private static List<Bounds> WaysDown(Scene scene)
        {
            var list = new List<Bounds>();
            var s = AssetDatabase.LoadAssetAtPath<HouseShellSettings>(HouseShellSettings.AssetPath);
            if (s == null || s.waysDown == null) return list;
            foreach (HouseShellSettings.WayDown way in s.waysDown)
            {
                Transform t = way != null ? Objectives.Resolve(scene, way.box) : null;
                BoxCollider box = t != null ? t.GetComponent<BoxCollider>() : null;
                if (box == null) continue;
                Bounds d = box.bounds;
                var b = new Bounds();
                b.SetMinMax(new Vector3(d.min.x - 1.1f, d.min.y - Mathf.Max(0f, s.dropDepth) - 0.1f, d.min.z - 1.1f), new Vector3(d.max.x + 1.1f, d.max.y + 0.1f, d.max.z + 1.1f));
                list.Add(b);
            }
            return list;
        }

        private static string Picture(Scene scene)
        {
            var parts = new List<string>();
            foreach (GameObject root in scene.GetRootGameObjects())
                foreach (MeshFilter mf in root.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (mf.sharedMesh == null || mf.transform.parent == null || !mf.transform.parent.name.StartsWith("House Shell")) continue;
                    double sum = 0; Vector3[] v = mf.sharedMesh.vertices;
                    for (int i = 0; i < v.Length; i++) sum += (v[i].x * 3.0 + v[i].y * 5.0 + v[i].z * 7.0) * (1 + i % 13);
                    parts.Add($"{mf.name} {v.Length} corners, sum {sum:F1}");
                }
            return parts.Count == 0 ? "no shell" : string.Join("; ", parts);
        }

        private static string Path(Transform t, Transform house)
        {
            var names = new List<string>();
            for (Transform p = t; p != null && p != house; p = p.parent) names.Add(p.name);
            names.Reverse();
            return string.Join("/", names);
        }
    }
}
#endif
