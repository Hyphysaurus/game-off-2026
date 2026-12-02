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
    /// D-0390, a critical fix in Game Off's voting: his play of the v26 build, "dropping thru the trapdoor brought me to
    /// the garden again instead of the living room". D-0389 made the house shell's roofs solid, and the ground floor's
    /// roof lies 30 under the hallway's floor, right across the trapdoor's drop (D-0359): the toy landed on it, between
    /// the floors, and the only way off was over its edge into the garden.
    /// The roofs' collider is now the drawn roofs less an opening round every way down through an upper floor
    /// (HouseShellSettings > Ways Down Through The Roofs; HouseShellBuilder.SolidRoofs makes it on every run of the shell
    /// too). The picture is not touched. Here the shell is NOT rebuilt (nothing drawn changes in voting): only the Roofs
    /// part's collider gets its new mesh, and the drop is measured before and after:
    /// - a ball the toy's width let fall from every spot of the trapdoor's opening, and from every spot a drifting toy
    ///   can reach on the way down (Drift each way along the flat zone's lane, which holds the toy as it drops, and
    ///   Off Lane to its sides), must land lower than where it landed before;
    /// - every spot of roof that stopped being solid must have a floor over it (never an opening under the open sky),
    ///   and no spot may become solid that was not;
    /// - the sky over the drop, top to bottom (the garden counts only under open sky, D-0323).
    /// A measure that fails saves nothing. Re-run safe. Shift Jam > Polish > Land Trapdoor Drop (D-0390).
    /// </summary>
    public static class TrapdoorDropLander
    {
        private const string Tag = "[TrapdoorDrop]";
        private const string ScenePath = "Assets/_Game/Scenes/Greybox.unity";
        /// <summary>How far a toy drifts on the way down to the ground floor's roof: 30 of fall at the toy's gravity is
        /// about 1.5 s; a sprint is 8 a second, a rope's let-go faster. Chosen here, not read from the builder's reach.</summary>
        private const float Drift = 20f;
        /// <summary>How far off the lane a dropping toy can be: the flat zone holds it on the lane (within 0.15).</summary>
        private const float OffLane = 5f;
        private const float BallRadius = 0.45f, StartUnder = 3f, SpotStep = 4f;
        private static bool _failed;

        [MenuItem("Shift Jam/Polish/Land Trapdoor Drop (D-0390)")]
        public static void LandMenu() => Debug.Log(Land());

        /// <summary>Headless: -executeMethod ShiftJam.TrapdoorDropLander.RunBatch</summary>
        public static void RunBatch()
        {
            string report = Land();
            Debug.Log(report);
            EditorApplication.Exit(_failed ? 1 : 0);
        }

        /// <summary>Headless, saves nothing: the whole shell made again by HouseShellBuilder.Land (as the grounds maker
        /// does), to see that a later run keeps the opening and whether it would draw the shell as it stands now.
        /// -executeMethod ShiftJam.TrapdoorDropLander.CheckShellRerunBatch</summary>
        public static void CheckShellRerunBatch()
        {
            _failed = false;
            var log = new StringBuilder();
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Physics.SyncTransforms();
            string before = ShellPicture(scene);
            log.Append(HouseShellBuilder.Land(scene));
            Physics.SyncTransforms();
            string after = ShellPicture(scene);
            log.AppendLine($"{Tag} shell made again: the picture {(before == after ? "is the same" : "CHANGED")} (before {before}; after {after}).");
            if (TryTrapdoor(log, out Bounds box))
            {
                float ceiling = CeilingUnder(box);
                log.AppendLine($"{Tag} the room under the drop: its ceiling at y {ceiling:F1} (the roof over it must not stop a fall).");
                if (float.IsNaN(ceiling)) { _failed = true; log.AppendLine($"{Tag} NOT: no ceiling found under the drop."); }
                else Falls(log, box, ceiling + 5f, out _);
            }
            log.AppendLine($"{Tag} {(_failed ? "RE-RUN CHECK FAILED" : "re-run check passed")}; nothing saved.");
            Debug.Log(log.ToString());
            EditorApplication.Exit(_failed ? 1 : 0);
        }

        public static string Land()
        {
            _failed = false;
            var log = new StringBuilder();
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            else if (scene.isDirty && !Application.isBatchMode) return $"{Tag} Greybox has unsaved changes: nothing done.";
            Physics.SyncTransforms();

            MeshCollider roofs = Roofs(scene);
            if (roofs == null) { _failed = true; return $"{Tag} NOT: no solid House Shell / Roofs in Greybox (D-0389 lands it)."; }
            if (!TryTrapdoor(log, out Bounds box)) return log.ToString();
            string picture = ShellPicture(scene);

            // before: where the drop lands now, and every solid spot of roof
            Dictionary<Vector3Int, Vector3> spotsBefore = RoofSpots(roofs);
            log.AppendLine($"{Tag} BEFORE:");
            Falls(log, box, float.NaN, out float landedBefore);

            log.Append(HouseShellBuilder.LandSolidRoofs(scene));
            Physics.SyncTransforms();
            roofs = Roofs(scene);
            if (roofs == null) { _failed = true; return log + $"{Tag} NOT: the Roofs part lost its collider."; }

            log.AppendLine($"{Tag} AFTER:");
            Falls(log, box, landedBefore, out _);
            Spots(log, spotsBefore, RoofSpots(roofs), roofs, box);
            Sky(log, scene, box);
            string pictureAfter = ShellPicture(scene);
            if (picture != pictureAfter) { _failed = true; log.AppendLine($"{Tag} NOT: the shell's picture changed ({picture} -> {pictureAfter})."); }
            else log.AppendLine($"{Tag} the shell's picture is untouched ({picture}).");

            if (_failed) { log.AppendLine($"{Tag} A MEASURE FAILED: nothing saved."); return log.ToString(); }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            log.AppendLine($"{Tag} LANDED and saved.");
            return log.ToString();
        }

        // ---------------------------------------------------------------------------------------------- the drop

        private static bool TryTrapdoor(StringBuilder log, out Bounds box)
        {
            box = default;
            Trapdoor trap = Object.FindObjectsByType<Trapdoor>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).FirstOrDefault();
            BoxCollider drop = trap != null ? trap.GetComponent<BoxCollider>() : null;
            if (drop == null) { _failed = true; log.AppendLine($"{Tag} NOT: no Trapdoor with its drop box in Greybox."); return false; }
            box = drop.bounds;
            log.AppendLine($"{Tag} the trapdoor's drop box: x {box.min.x:F2}..{box.max.x:F2}, z {box.min.z:F2}..{box.max.z:F2}, y {box.min.y:F1}..{box.max.y:F1}.");
            return true;
        }

        /// <summary>A ball the toy's width let fall (solid things only, as the toy meets them: a face is solid from its
        /// front) from under the hallway's floor: over the opening every 0.5, and over the drift round it every 2.
        /// <paramref name="mustBeLower"/>: the height the drop's middle landed at before (NaN: only measured).</summary>
        private static void Falls(StringBuilder log, Bounds box, float mustBeLower, out float middle)
        {
            float y0 = box.max.y - StartUnder + 2f;   // the box's top lies 2 under the floor: start 3 under the floor
            middle = Fall(new Vector3(box.center.x, y0, box.center.z), out string onMiddle);
            log.AppendLine($"{Tag}   the middle of the opening lands at y {middle:F1} on {onMiddle}.");
            var opening = new List<Vector3>();
            for (float x = box.min.x + BallRadius; x <= box.max.x - BallRadius + 0.001f; x += 0.5f)
                for (float z = box.min.z + BallRadius; z <= box.max.z - BallRadius + 0.001f; z += 0.5f) opening.Add(new Vector3(x, y0, z));
            Tally(log, "the opening", opening, mustBeLower);

            // the lane the flat zone holds the toy on while it drops: through the drop's middle, along the lane's right
            Trapdoor trap = Object.FindObjectsByType<Trapdoor>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).FirstOrDefault();
            var zone = trap != null ? new SerializedObject(trap).FindProperty("zone").objectReferenceValue as FlatZone : null;
            Transform lane = zone != null ? (new SerializedObject(zone).FindProperty("lane").objectReferenceValue as Transform ?? zone.transform) : null;
            if (lane == null) { _failed = true; log.AppendLine($"{Tag}   NOT: the trapdoor's flat zone and its lane were not found: the drift is not measured."); return; }
            Vector3 along = Vector3.ProjectOnPlane(lane.right, Vector3.up).normalized, across = Vector3.ProjectOnPlane(lane.forward, Vector3.up).normalized;
            Vector3 onLane = new Vector3(box.center.x, y0, box.center.z);
            onLane += across * Vector3.Dot(lane.position - onLane, across);
            float half = Mathf.Abs(Vector3.Dot(box.extents, new Vector3(Mathf.Abs(along.x), 0f, Mathf.Abs(along.z))));
            var drift = new List<Vector3>();
            for (float u = -half - Drift; u <= half + Drift + 0.001f; u += 1f)
                for (float w = -OffLane; w <= OffLane + 0.001f; w += 1f) drift.Add(onLane + along * u + across * w);
            Tally(log, $"the drift ({Drift:F0} each way along the lane at z {onLane.z:F1}, {OffLane:F0} to its sides)", drift, mustBeLower);
        }

        private static void Tally(StringBuilder log, string what, List<Vector3> starts, float mustBeLower)
        {
            var on = new Dictionary<string, int>(); var heights = new Dictionary<string, Vector2>();
            int spots = 0, high = 0; var caught = new List<string>(); var overCaught = new Dictionary<string, int>();
            foreach (Vector3 from in starts)
            {
                // only where a toy can be on its way down: a floor (or the doors) right over it, and not inside a wall
                if (!Physics.Raycast(from, Vector3.up, out RaycastHit over, 6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                if (Physics.CheckSphere(from, BallRadius, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                float y = Fall(from, out string name);
                spots++;
                on[name] = on.TryGetValue(name, out int n) ? n + 1 : 1;
                heights[name] = heights.TryGetValue(name, out Vector2 h) ? new Vector2(Mathf.Min(h.x, y), Mathf.Max(h.y, y)) : new Vector2(y, y);
                if (float.IsNaN(mustBeLower) || y <= mustBeLower - 5f) continue;
                high++;
                string roofed = Short(over.collider.transform);
                overCaught[roofed] = overCaught.TryGetValue(roofed, out int m) ? m + 1 : 1;
                if (caught.Count < 4) caught.Add($"({from.x:F1}, {y:F1}, {from.z:F1}) on {name}");
            }
            log.AppendLine($"{Tag}   {what}: {spots} falls; they land on " + string.Join(", ", on.OrderByDescending(p => p.Value).Select(p => $"{p.Key} x{p.Value} (y {heights[p.Key].x:F0}..{heights[p.Key].y:F0})")) + ".");
            if (float.IsNaN(mustBeLower)) return;
            if (spots == 0) { _failed = true; log.AppendLine($"{Tag}   NOT: no fall could be measured over {what}."); }
            else if (high > 0) { _failed = true; log.AppendLine($"{Tag}   NOT: {high} of them still stop within 5 of where the drop stopped before (y {mustBeLower:F1}): {string.Join("; ", caught)}{(high > caught.Count ? " ..." : "")}; over those: {string.Join(", ", overCaught.OrderByDescending(p => p.Value).Select(p => $"{p.Key} x{p.Value}"))}"); }
            else log.AppendLine($"{Tag}   all {spots} land lower than the old stop (y {mustBeLower:F1}).");
        }

        private static float Fall(Vector3 from, out string on)
        {
            if (Physics.SphereCast(from, BallRadius, Vector3.down, out RaycastHit hit, 600f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            { on = Short(hit.collider.transform); return hit.point.y; }
            on = "NOTHING"; return float.NegativeInfinity;
        }

        /// <summary>The ceiling of the room under the drop, seen from inside that room (a ray up from deep under the
        /// drop's middle: a ceiling is solid from below). NaN: none.</summary>
        private static float CeilingUnder(Bounds box)
        {
            var from = new Vector3(box.center.x, box.min.y - 100f, box.center.z);
            return Physics.Raycast(from, Vector3.up, out RaycastHit hit, 100f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? hit.point.y : float.NaN;
        }

        // ---------------------------------------------------------------------------------------------- the roofs

        private static MeshCollider Roofs(Scene scene)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
                foreach (MeshCollider mc in root.GetComponentsInChildren<MeshCollider>(false))
                    if (mc.enabled && mc.name == "Roofs" && mc.transform.parent != null && mc.transform.parent.name.StartsWith("House Shell")) return mc;
            return null;
        }

        /// <summary>Every solid spot of roof on a grid, all the roofs one over another (a ray from above goes on under
        /// each roof it meets).</summary>
        private static Dictionary<Vector3Int, Vector3> RoofSpots(MeshCollider roofs)
        {
            var spots = new Dictionary<Vector3Int, Vector3>();
            Bounds b = roofs.GetComponent<Renderer>().bounds;   // the drawn roofs: the same grid before and after
            for (float x = b.min.x + SpotStep * 0.5f; x < b.max.x; x += SpotStep)
                for (float z = b.min.z + SpotStep * 0.5f; z < b.max.z; z += SpotStep)
                {
                    float top = b.max.y + 5f;
                    for (int guard = 0; guard < 16; guard++)
                    {
                        if (!roofs.Raycast(new Ray(new Vector3(x, top, z), Vector3.down), out RaycastHit hit, top - b.min.y + 5f)) break;
                        spots[new Vector3Int(Mathf.RoundToInt(x * 10f), Mathf.RoundToInt(hit.point.y * 10f), Mathf.RoundToInt(z * 10f))] = hit.point;
                        top = hit.point.y - 0.05f;
                    }
                }
            return spots;
        }

        private static void Spots(StringBuilder log, Dictionary<Vector3Int, Vector3> before, Dictionary<Vector3Int, Vector3> after, MeshCollider roofs, Bounds box)
        {
            var lost = before.Where(p => !after.ContainsKey(p.Key)).Select(p => p.Value).ToList();
            int gained = after.Keys.Count(k => !before.ContainsKey(k));
            int sky = 0; var over = new Dictionary<string, int>(); var open = new List<string>();
            Bounds reach = default; bool any = false;
            foreach (Vector3 p in lost)
            {
                if (!any) { reach = new Bounds(p, Vector3.zero); any = true; } else reach.Encapsulate(p);
                RaycastHit[] hits = Physics.RaycastAll(p + Vector3.up * 0.2f, Vector3.up, 60f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                RaycastHit nearest = default; bool found = false;
                foreach (RaycastHit h in hits) if (h.collider != roofs && (!found || h.distance < nearest.distance)) { nearest = h; found = true; }
                if (!found) { sky++; if (open.Count < 6) open.Add($"({p.x:F0}, {p.y:F0}, {p.z:F0})"); continue; }
                string name = Short(nearest.collider.transform);
                over[name] = over.TryGetValue(name, out int n) ? n + 1 : 1;
            }
            log.AppendLine($"{Tag} roofs, a spot every {SpotStep:F0}: {before.Count} solid before, {after.Count} after; {lost.Count} no longer solid, {gained} newly solid.");
            if (lost.Count > 0)
                log.AppendLine($"{Tag}   the opening: x {reach.min.x:F0}..{reach.max.x:F0}, z {reach.min.z:F0}..{reach.max.z:F0}, y {reach.min.y:F1}..{reach.max.y:F1}; over those spots: " + string.Join(", ", over.OrderByDescending(p => p.Value).Select(p => $"{p.Key} x{p.Value}")) + ".");
            if (lost.Count == 0) { _failed = true; log.AppendLine($"{Tag}   NOT: no roof was opened."); }
            if (sky > 0) { _failed = true; log.AppendLine($"{Tag}   NOT: {sky} opened spot(s) have nothing over them within 60 (open to the sky): {string.Join(" ", open)}"); }
            if (gained > 0) { _failed = true; log.AppendLine($"{Tag}   NOT: {gained} spot(s) of roof became solid that were not."); }
            float far = lost.Count == 0 ? 0f : lost.Max(p => Mathf.Max(Mathf.Max(box.min.x - p.x, p.x - box.max.x), Mathf.Max(box.min.z - p.z, p.z - box.max.z)));
            if (lost.Count > 0) log.AppendLine($"{Tag}   the furthest opened spot is {far:F0} from the drop box.");
        }

        // ---------------------------------------------------------------------------------------------- the sky

        /// <summary>The garden's zone counts only under open sky (ZoneBox.OpenSky, D-0323). Asked down the drop with the
        /// doors open as in play (their colliders off for the asking, then on again).</summary>
        private static void Sky(StringBuilder log, Scene scene, Bounds box)
        {
            Trapdoor trap = Object.FindObjectsByType<Trapdoor>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).FirstOrDefault();
            var doors = new List<Collider>();
            if (trap != null) foreach (Collider c in trap.GetComponentsInChildren<Collider>(false)) if (!c.isTrigger && c.enabled) doors.Add(c);
            foreach (Collider c in doors) c.enabled = false;
            Physics.SyncTransforms();
            try
            {
                var line = new List<string>();
                foreach (float y in new[] { -5f, -15f, -25f, -40f, -80f, -120f, -155f })
                    line.Add($"y {y:F0} {(ZoneBox.OpenSky(new Vector3(box.center.x, y, box.center.z)) ? "OPEN" : "closed")}");
                log.AppendLine($"{Tag} the sky over the drop's middle, {doors.Count} door collider(s) off as in play: {string.Join(", ", line)}.");
            }
            finally
            {
                foreach (Collider c in doors) c.enabled = true;
                Physics.SyncTransforms();
            }
        }

        // ---------------------------------------------------------------------------------------------- helpers

        /// <summary>The shell as drawn: each part's corners, bounds and a sum over its corners (the same picture = the same words).</summary>
        private static string ShellPicture(Scene scene)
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

        private static string Short(Transform t)
        {
            string p = t.name;
            if (t.parent != null) p = t.parent.name + "/" + p;
            if (t.parent != null && t.parent.parent != null) p = t.parent.parent.name + "/" + p;
            return p;
        }
    }
}
#endif
