#if UNITY_EDITOR
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

namespace ShiftJam
{
    /// <summary>
    /// D-0359 (see Trapdoor): in Greybox, the hallway's sprint gap (measured: where the floor at the lane drops away) shut
    /// by two floorboard doors in the hallway floor's own material, hinged at the gap's two edges, opening down; the drop
    /// box under them; FlatZone_Hall's On All Found also opens them. And the teaser star 'peek-star' "Out of reach": a copy
    /// of the way-back star on the living room fireplace's mantel, in full view of the drop (a sharp glide may just make
    /// it; a kid reaches it later). Re-run safe (its own root; the listener and the
    /// star entry replaced). Shift Jam > Build Up > Land Hallway Trapdoor (D-0359).
    /// </summary>
    public static class TrapdoorLander
    {
        private const string Tag = "[Trapdoor]";
        private const string RootName = "Hallway Trapdoor (D-0359)";
        private const float LaneZ = -150f;

        [MenuItem("Shift Jam/Build Up/Land Hallway Trapdoor (D-0359)")]
        public static void Land()
        {
            var log = new StringBuilder();
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != "Assets/_Game/Scenes/Greybox.unity") scene = EditorSceneManager.OpenScene("Assets/_Game/Scenes/Greybox.unity", OpenSceneMode.Single);
            else if (scene.isDirty && !Application.isBatchMode) { Debug.LogWarning($"{Tag} Greybox has unsaved changes: nothing done."); return; }
            bool ok = true;

            FlatZone zone = Object.FindObjectsByType<FlatZone>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(z => z.name == "FlatZone_Hall");
            if (zone == null) { Debug.LogWarning($"{Tag} NOT: no FlatZone_Hall"); return; }
            GameObject old = scene.GetRootGameObjects().FirstOrDefault(g => g.name == RootName);
            if (old != null) Object.DestroyImmediate(old);
            Physics.SyncTransforms();

            // the gap: along the lane, where the floor drops more than 2 below y 0
            float gx0 = float.NaN, gx1 = float.NaN;
            Renderer floorLook = null;
            for (float x = 60f; x <= 84f; x += 0.1f)
            {
                bool hole = !Physics.Raycast(new Vector3(x, 8f, LaneZ), Vector3.down, out RaycastHit h, 200f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || h.point.y < -2f;
                if (!hole && floorLook == null && h.collider != null) { if (!h.collider.TryGetComponent(out floorLook)) floorLook = h.collider.GetComponentInParent<Renderer>(); }
                if (hole && float.IsNaN(gx0)) gx0 = x;
                if (hole) gx1 = x;
            }
            if (float.IsNaN(gx0)) { Debug.LogWarning($"{Tag} NOT: no gap found at the lane between x 60 and 84"); return; }
            gx0 -= 0.35f; gx1 += 0.35f;   // D-0374: the doors overlap the floor's edges, no seam line shows
            float mid = (gx0 + gx1) * 0.5f;
            float gz0 = LaneZ, gz1 = LaneZ;
            for (float z = LaneZ; z >= LaneZ - 30f; z -= 0.1f) { if (Hole(mid, z)) gz0 = z; else break; }
            for (float z = LaneZ; z <= LaneZ + 30f; z += 0.1f) { if (Hole(mid, z)) gz1 = z; else break; }
            gz0 -= 0.05f; gz1 += 0.05f;
            float wide = gx1 - gx0, deep = gz1 - gz0, zMid = (gz0 + gz1) * 0.5f;
            log.AppendLine($"{Tag} the gap: x {gx0:F2}..{gx1:F2}, z {gz0:F2}..{gz1:F2} ({wide:F2} x {deep:F2}); the floor's look from '{(floorLook != null ? floorLook.name : "none")}'");

            var root = new GameObject(RootName).transform;
            root.position = Vector3.zero;
            const float Thick = 0.3f;
            Material mat = floorLook != null ? floorLook.sharedMaterial : null;
            var doors = new Transform[2];
            var angles = new[] { -100f, 100f };
            for (int i = 0; i < 2; i++)
            {
                float hinge = i == 0 ? gx0 : gx1, toward = i == 0 ? 1f : -1f;
                var pivot = new GameObject(i == 0 ? "Door West (hinge)" : "Door East (hinge)").transform;
                pivot.SetParent(root, false);
                pivot.position = new Vector3(hinge, -Thick * 0.5f, zMid);
                var board = GameObject.CreatePrimitive(PrimitiveType.Cube);
                board.name = "Board";
                board.transform.SetParent(pivot, false);
                board.transform.localScale = new Vector3(wide * 0.5f, Thick, deep);
                board.transform.localPosition = new Vector3(toward * wide * 0.25f, 0f, 0f);
                if (mat != null) board.GetComponent<MeshRenderer>().sharedMaterial = mat;
                doors[i] = pivot;
            }
            var drop = root.gameObject.AddComponent<BoxCollider>();
            drop.isTrigger = true;
            drop.center = new Vector3(mid, -6f, zMid);
            drop.size = new Vector3(wide, 8f, deep);
            root.gameObject.layer = 2;
            var trap = root.gameObject.AddComponent<Trapdoor>();
            var creak = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Procedural Worlds/Packages - Install/Book of The Dead/Audio/FX/FX_woodscreak/woodscreak_a2.wav")
                        ?? AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/Props/Bed_Creak_v1.wav");
            trap.Setup(zone, doors, angles, creak);
            EditorUtility.SetDirty(trap);
            log.AppendLine($"{Tag} two doors ({wide * 0.5f:F2} x {deep:F2} each) hinged at x {gx0:F2} and {gx1:F2}, opening down; the creak {(creak != null ? creak.name : "NONE")}");

            // On All Found opens them too (any old listener of ours taken off first)
            FieldInfo f = typeof(FlatZone).GetField("onAllFound", BindingFlags.Instance | BindingFlags.NonPublic);
            var ev = f != null ? (UnityEvent)f.GetValue(zone) : null;
            if (ev == null) { ev = new UnityEvent(); f?.SetValue(zone, ev); }
            for (int i = ev.GetPersistentEventCount() - 1; i >= 0; i--) if (ev.GetPersistentTarget(i) is Trapdoor || ev.GetPersistentTarget(i) == null) UnityEventTools.RemovePersistentListener(ev, i);
            UnityEventTools.AddVoidPersistentListener(ev, trap.Open);
            EditorUtility.SetDirty(zone);
            log.AppendLine($"{Tag} FlatZone_Hall's On All Found: {ev.GetPersistentEventCount()} call(s), the trapdoor's Open among them");

            // the teaser star: on the living room fireplace's mantel, in full view of the drop, too high for a toy to climb
            // to (a sharp glide out of the trapdoor might just make it; a kid reaches it later). The mantel: the top-most
            // flat surface under the fireplace's own top, over its footprint.
            Transform template = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(t => t.name == "WayBackStar");
            Transform fire = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(t => t.name == "Fireplace_001");
            Vector3 best = Vector3.zero; float bestY = float.NegativeInfinity; string on = "";
            if (fire != null)
            {
                Bounds fb = default; bool any = false;
                foreach (Renderer r in fire.GetComponentsInChildren<Renderer>(true)) { if (!any) { fb = r.bounds; any = true; } else fb.Encapsulate(r.bounds); }
                Vector3 sum = Vector3.zero; int n = 0; float shelf = float.NegativeInfinity, bestD = 0f;
                for (float x = fb.min.x; x <= fb.max.x; x += 1f)
                    for (float z = fb.min.z; z <= fb.max.z; z += 1f)
                        if (Physics.Raycast(new Vector3(x, fb.max.y - 4f, z), Vector3.down, out RaycastHit h, fb.size.y, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                            && h.normal.y > 0.9f && h.point.y > fb.min.y + 20f) shelf = Mathf.Max(shelf, Mathf.Round(h.point.y));
                MeshFilter drawn = fire.GetComponentInChildren<MeshFilter>(true);
                MeshCollider shape = drawn != null && drawn.sharedMesh != null ? drawn.gameObject.AddComponent<MeshCollider>() : null;
                if (shape != null) shape.sharedMesh = drawn.sharedMesh;
                Physics.SyncTransforms();
                for (float x = fb.min.x; x <= fb.max.x; x += 1f)
                    for (float z = fb.min.z; z <= fb.max.z; z += 1f)
                        if (Physics.Raycast(new Vector3(x, fb.max.y - 4f, z), Vector3.down, out RaycastHit h, fb.size.y, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                            && h.normal.y > 0.9f && Mathf.Abs(h.point.y - shelf) < 0.6f && Open(shape, h.point, shelf))
                        {
                            // the open part of the mantel nearest the drop: in front of the chimney, facing the fall
                            float d = (new Vector2(h.point.x, h.point.z) - new Vector2(mid, zMid)).sqrMagnitude;
                            if (n == 0 || d < bestD) { bestD = d; best = h.point; }
                            n++;
                        }
                if (shape != null) Object.DestroyImmediate(shape);
                if (n > 0) { best += (new Vector3(mid, best.y, zMid) - best).normalized * -2.5f; bestY = best.y; on = "Fireplace_001 mantel"; }
            }
            if (template != null && !float.IsNegativeInfinity(bestY))
            {
                var star = Object.Instantiate(template.gameObject, root);
                star.name = "Peek Star";
                star.transform.position = best + Vector3.up * 1.6f;
                var so = new SerializedObject(star.GetComponent<WayBackStar>());
                so.FindProperty("starId").stringValue = "peek-star";
                so.FindProperty("unlockZone").stringValue = "downstairs";
                so.FindProperty("trail").arraySize = 0;
                so.ApplyModifiedPropertiesWithoutUndo();
                AddStar("peek-star", "Out of reach", "Downstairs", log);
                log.AppendLine($"{Tag} the teaser star on '{on}' at {star.transform.position}");
            }
            else { log.AppendLine($"{Tag} NOT: the teaser star (template {template != null}, a ledge {!float.IsNegativeInfinity(bestY)})"); ok = false; }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            log.AppendLine($"{Tag} {(ok ? "LANDED" : "LANDED WITH GAPS")} and saved.");
            Debug.Log(log.ToString());
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }

        /// <summary>Seen from above, the fireplace's own drawn shape is at the mantel's height here (nothing of it, the
        /// chimney, stands on this point). True when there is no shape to ask.</summary>
        private static bool Open(MeshCollider shape, Vector3 p, float shelf)
        {
            if (shape == null) return true;
            if (!shape.Raycast(new Ray(new Vector3(p.x, shelf + 200f, p.z), Vector3.down), out RaycastHit h, 400f)) return true;
            return h.point.y < shelf + 1f;
        }

        private static bool Hole(float x, float z) =>
            !Physics.Raycast(new Vector3(x, 8f, z), Vector3.down, out RaycastHit h, 200f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || h.point.y < -2f;

        private static void AddStar(string id, string title, string room, StringBuilder log)
        {
            var set = AssetDatabase.LoadAssetAtPath<ObjectiveSet>("Assets/_Game/Resources/ObjectiveSet.asset");
            if (set == null) { log.AppendLine($"{Tag} NOT: no ObjectiveSet"); return; }
            var so = new SerializedObject(set);
            SerializedProperty stars = so.FindProperty("stars");
            for (int i = 0; i < stars.arraySize; i++) if (stars.GetArrayElementAtIndex(i).FindPropertyRelative("id").stringValue == id) { log.AppendLine($"{Tag} star '{id}' already listed"); return; }
            stars.arraySize++;
            SerializedProperty e = stars.GetArrayElementAtIndex(stars.arraySize - 1);
            e.FindPropertyRelative("id").stringValue = id;
            e.FindPropertyRelative("title").stringValue = title;
            e.FindPropertyRelative("room").stringValue = room;
            e.FindPropertyRelative("doneWhen").arraySize = 0;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(set);
            log.AppendLine($"{Tag} OBJECTIVESET: star '{id}' \"{title}\" ({room}); stars now {stars.arraySize}");
        }
    }
}
#endif
