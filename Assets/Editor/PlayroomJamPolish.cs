using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ShiftJam.EditorTools
{
    /// <summary>A focused, repeatable landing pass; never rebuilds the house or the source Raceway.</summary>
    public static class PlayroomJamPolish
    {
        const string House = "Assets/_Game/Scenes/Greybox.unity";
        const string Raceway = "Assets/_Game/Scenes/Raceway.unity";
        const string Playroom = "Room/Course/R4_Playroom";

        public static string AuditOpenHouse()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Exit Play Mode first.");
            var report = new StringBuilder();
            Transform room = GameObject.Find(Playroom)?.transform;
            if (room == null) throw new InvalidOperationException("Open Greybox first.");
            Describe(room, report, 0, 2);
            Scene source = EditorSceneManager.OpenPreviewScene(Raceway);
            try
            {
                foreach (var root in source.GetRootGameObjects()) Describe(root.transform, report, 0, root.name == "Raceway" ? 2 : 0);
            }
            finally { EditorSceneManager.ClosePreviewScene(source); }
            Directory.CreateDirectory("Logs");
            File.WriteAllText("Logs/JamPolish-audit.txt", report.ToString());
            return "Audit saved to Logs/JamPolish-audit.txt";
        }

        public static string CheckPlacement()
        {
            Transform room = GameObject.Find(Playroom)?.transform;
            if (room == null) throw new InvalidOperationException("Open Greybox first.");
            var report = new StringBuilder();
            var overlaps = new Collider[128];
            Scene source = EditorSceneManager.OpenPreviewScene(Raceway);
            try
            {
                RacePath path = source.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<RacePath>()).Single();
                Physics.SyncTransforms();
                foreach (float x in new[] { 470f, 480f, 490f })
                foreach (float z in new[] { -130f, -145f, -160f })
                {
                    Vector3 offset = new Vector3(x, 0f, z);
                    var blocked = new Dictionary<string, int>();
                    for (int i = 0; i < path.Count; i += 2)
                    {
                        float along = i * path.Spacing;
                        path.Sample(along, out Vector3 at, out Vector3 up, out Vector3 forward);
                        int count = Physics.OverlapBoxNonAlloc(at + offset + up * 1.4f,
                            new Vector3(path.HalfWidthAt(along) - 0.5f, 1.2f, 2f), overlaps,
                            Quaternion.LookRotation(forward, up), ~0, QueryTriggerInteraction.Ignore);
                        var seen = new HashSet<string>();
                        for (int hit = 0; hit < count; hit++)
                        {
                            Transform t = overlaps[hit].transform;
                            if (!t.IsChildOf(room)) continue;
                            while (t.parent != room) t = t.parent;
                            if (OldTrack(t.name)) continue;
                            seen.Add(t.name);
                        }
                        foreach (string name in seen) blocked[name] = blocked.TryGetValue(name, out int n) ? n + 1 : 1;
                    }
                    report.AppendLine(offset.ToString() + ": " + string.Join(", ", blocked.OrderByDescending(p => p.Value).Select(p => p.Key + "=" + p.Value)));
                }
            }
            finally { EditorSceneManager.ClosePreviewScene(source); }
            File.WriteAllText("Logs/JamPolish-placement.txt", report.ToString());
            return report.ToString();
        }

        static bool OldTrack(string name) => name == "Expressway" || name == "CarCourse" || name == "RaceTrack" || name == "RoadLoop_01";

        [MenuItem("Shift Jam/House/Land Playroom Raceway and Interaction Polish")]
        public static void Land()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Exit Play Mode first.");
            var room = GameObject.Find(Playroom)?.transform;
            if (room == null || room.gameObject.scene.path != House) throw new InvalidOperationException("Open Greybox first.");
            Scene house = room.gameObject.scene;
            if (house.GetRootGameObjects().Any(g => g.name == "Playroom Raceway")) throw new InvalidOperationException("Raceway is already placed; use ValidatePlaced to inspect it.");
            Directory.CreateDirectory("Logs");
            File.Copy(House, "Logs/Greybox-before-jam-polish.unity", true);
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Place playroom Raceway");
            Scene source = EditorSceneManager.OpenPreviewScene(Raceway);
            GameObject copy = null;
            try
            {
                var original = source.GetRootGameObjects().Single(g => g.name == "Raceway");
                copy = UnityEngine.Object.Instantiate(original);
                copy.name = "Playroom Raceway";
                SceneManager.MoveGameObjectToScene(copy, house);
                Undo.RegisterCreatedObjectUndo(copy, "Place Raceway");
                foreach (string name in new[] { "Shell", "Scenery" })
                    UnityEngine.Object.DestroyImmediate(copy.transform.Find(name).gameObject);
                Vector3 offset = new Vector3(480f, 0f, -130f);
                copy.transform.position += offset;
                foreach (RacePath path in copy.GetComponentsInChildren<RacePath>())
                {
                    var so = new SerializedObject(path);
                    var points = so.FindProperty("points");
                    for (int i = 0; i < points.arraySize; i++) points.GetArrayElementAtIndex(i).vector3Value += offset;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
                foreach (RaceGrid grid in copy.GetComponentsInChildren<RaceGrid>()) Set(grid, "startWithin", 28f);
                foreach (RaceLoop loop in copy.GetComponentsInChildren<RaceLoop>())
                {
                    Set(loop, "gateRoot", copy.transform);
                    Set(loop, "objectiveScene", "Raceway");
                }
                foreach (Transform child in room) if (OldTrack(child.name)) Disable(child.gameObject);
                foreach (string name in new[] { "PillowPickup (D-0258)", "BaseballBatPickup (D-0258)" })
                {
                    var weapon = GameObject.Find("Room/Bedroom/" + name);
                    if (weapon != null) Disable(weapon);
                }
                // Keep the old return ID for existing saves and the standalone room, without a second scene-loading entrance.
                var door = room.Find("Hub_Doors/Hub_RACEWAY");
                if (door != null)
                {
                    foreach (var collider in door.GetComponentsInChildren<Collider>()) { Undo.RecordObject(collider, "Retire old Raceway entrance"); collider.enabled = false; }
                    foreach (var renderer in door.GetComponentsInChildren<Renderer>()) { Undo.RecordObject(renderer, "Retire old Raceway sign"); renderer.enabled = false; }
                    foreach (var hub in door.GetComponentsInChildren<HubDoor>())
                        if (hub.ArrivePoint != null) { Undo.RecordObject(hub.ArrivePoint, "Move Raceway arrival"); hub.ArrivePoint.SetPositionAndRotation(new Vector3(417f, 0.3f, -262f), Quaternion.identity); }
                }
                // Three props intersected the driving lane. Keep the fan and its wind column together.
                Move(room.Find("Basketball_Ball_01"), new Vector3(320f, 7.47f, -170f));
                Move(room.Find("Toy_Pyramid_01"), new Vector3(380f, 0f, -248f));
                foreach (string name in new[] { "BrokenFan", "FanProp", "Column" })
                {
                    var part = room.Find(name);
                    if (part != null) Move(part, part.position + new Vector3(-55f, 0f, 0f));
                }
                WireProxyOutlines(house);
                Physics.SyncTransforms();
                EditorSceneManager.MarkSceneDirty(house);
                Undo.CollapseUndoOperations(group);
            }
            catch { Undo.RevertAllDownToGroup(group); throw; }
            finally { EditorSceneManager.ClosePreviewScene(source); }
            Debug.Log(ValidatePlaced());
        }

        static void Set(UnityEngine.Object target, string field, object value)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(field) ?? throw new InvalidOperationException("Compile the scripts first: missing " + field);
            if (value is float f) p.floatValue = f;
            else if (value is string s) p.stringValue = s;
            else p.objectReferenceValue = (UnityEngine.Object)value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void Disable(GameObject go) { Undo.RecordObject(go, "Retire old prop"); go.SetActive(false); }
        static void Move(Transform t, Vector3 position) { if (t == null) return; Undo.RecordObject(t, "Clear Raceway lane"); t.position = position; }

        static void WireProxyOutlines(Scene scene)
        {
            foreach (var root in scene.GetRootGameObjects())
            foreach (var part in root.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (part == null || !(part is IInteractable) || part.GetComponentsInChildren<Renderer>().Length > 0 || part.transform.parent == null) continue;
                if (!(part is ClawGamePlaySpot) && !(part is StuntLaunchPlaySpot) && part.GetType().Name != "HouseSkittles") continue;
                var visual = part.transform.parent.GetComponentsInChildren<MeshRenderer>().Where(r => r.enabled && r.sharedMaterial != null && r.sharedMaterial.renderQueue < 3000)
                    .OrderBy(r => r.bounds.SqrDistance(part.transform.position)).FirstOrDefault();
                if (visual == null) continue;
                var proxy = part.GetComponent<InteractionVisualTarget>() ?? Undo.AddComponent<InteractionVisualTarget>(part.gameObject);
                Set(proxy, "visual", visual.transform);
            }
        }

        public static string ValidatePlaced()
        {
            var copy = GameObject.Find("Playroom Raceway") ?? throw new InvalidOperationException("Raceway not placed.");
            var path = copy.GetComponentInChildren<RacePath>();
            var room = GameObject.Find(Playroom).transform;
            var report = new StringBuilder();
            var overlaps = new Collider[128];
            var blockers = new Dictionary<string, int>();
            int roadMisses = 0;
            Physics.SyncTransforms();
            for (int i = 0; i < path.Count; i++)
            {
                float along = i * path.Spacing;
                path.Sample(along, out Vector3 at, out Vector3 up, out Vector3 forward);
                bool road = Physics.RaycastAll(at + up * 0.7f, -up, 1.4f, ~0, QueryTriggerInteraction.Ignore)
                    .Any(h => h.collider.transform.IsChildOf(copy.transform.Find("Track")));
                if (!road) roadMisses++;
                int n = Physics.OverlapBoxNonAlloc(at + up * 1.4f, new Vector3(path.HalfWidthAt(along) - 0.5f, 1.2f, 2f), overlaps,
                    Quaternion.LookRotation(forward, up), ~0, QueryTriggerInteraction.Ignore);
                for (int j = 0; j < n; j++)
                {
                    Transform t = overlaps[j].transform;
                    if (!t.IsChildOf(room)) continue;
                    while (t.parent != room) t = t.parent;
                    blockers[t.name] = blockers.TryGetValue(t.name, out int count) ? count + 1 : 1;
                }
            }
            report.AppendLine($"Road samples: {path.Count}; missing road: {roadMisses}; cars: {copy.GetComponentsInChildren<ArcadeCar>().Length}; gates: {copy.GetComponentsInChildren<RaceGate>().Length}; grids: {copy.GetComponentsInChildren<RaceGrid>().Length}");
            report.AppendLine("Lane obstructions: " + string.Join(", ", blockers.Select(p => p.Key + "=" + p.Value)));
            foreach (var c in copy.GetComponentsInChildren<Component>(true))
            {
                if (c == null) throw new InvalidOperationException("Missing component on copied Raceway.");
                var it = new SerializedObject(c).GetIterator();
                while (it.Next(true))
                    if (it.propertyType == SerializedPropertyType.ObjectReference && it.objectReferenceValue is Component linked && linked.gameObject.scene != copy.scene && !EditorUtility.IsPersistent(linked))
                        throw new InvalidOperationException("External scene reference: " + c.name + "." + it.propertyPath);
            }
            File.WriteAllText("Logs/JamPolish-validation.txt", report.ToString());
            return report.ToString();
        }

        public static string SavePlaced()
        {
            string result = ValidatePlaced();
            if (!result.Contains("missing road: 0") || !result.Contains("Lane obstructions: \r\n"))
                throw new InvalidOperationException("Resolve placement checks before saving: " + result);
            EditorSceneManager.SaveScene(GameObject.Find(Playroom).scene);
            return result + "Greybox saved.";
        }

        public static string AddInstructions()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Exit Play Mode first.");
            var raceway = GameObject.Find("Playroom Raceway") ?? throw new InvalidOperationException("Place the Raceway first.");
            var old = raceway.transform.Find("Raceway Instructions");
            if (old != null) return "Instructions already placed.";
            var root = new GameObject("Raceway Instructions");
            Undo.RegisterCreatedObjectUndo(root, "Add Raceway instructions");
            root.transform.SetParent(raceway.transform, false);
            root.transform.position = new Vector3(444f, 9f, -254f);
            var panel = GameObject.CreatePrimitive(PrimitiveType.Cube);
            panel.name = "Sign board";
            panel.transform.SetParent(root.transform, false);
            panel.transform.localScale = new Vector3(34f, 16f, 0.3f);
            UnityEngine.Object.DestroyImmediate(panel.GetComponent<Collider>());
            const string materialPath = "Assets/_Game/Art/RacewayInstructions.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                material.SetColor("_BaseColor", new Color(0.035f, 0.055f, 0.11f));
                AssetDatabase.CreateAsset(material, materialPath);
            }
            panel.GetComponent<Renderer>().sharedMaterial = material;
            var label = new GameObject("Instructions", typeof(TMPro.TextMeshPro)).GetComponent<TMPro.TextMeshPro>();
            label.transform.SetParent(root.transform, false);
            label.transform.localPosition = new Vector3(0f, 0f, -0.2f);
            label.rectTransform.sizeDelta = new Vector2(32f, 14f);
            var template = GameObject.Find(Playroom).GetComponentsInChildren<TMPro.TMP_Text>(true).FirstOrDefault(t => t.font != null);
            label.font = template != null ? template.font : TMPro.TMP_Settings.defaultFontAsset;
            label.fontSize = 13f;
            label.enableAutoSizing = true;
            label.fontSizeMin = 5f;
            label.fontSizeMax = 13f;
            label.alignment = TMPro.TextAlignmentOptions.Center;
            label.color = new Color(1f, 0.86f, 0.44f);
            label.text = "<b>RACEWAY</b>\n<size=75%>Shift to toy size\nE / Interact: enter a car\nR / LB: race the rivals\nHold R / LB: recover during a race</size>";
            label.ForceMeshUpdate();
            EditorSceneManager.MarkSceneDirty(raceway.scene);
            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(raceway.scene);
            return "Raceway instructions saved beside the starting steps; no collision added.";
        }

        public static void AuditBatch()
        {
            try
            {
                var report = new StringBuilder();
                foreach (string path in new[] { House, Raceway })
                {
                    Scene scene = EditorSceneManager.OpenScene(path);
                    report.AppendLine(path);
                    foreach (GameObject root in scene.GetRootGameObjects())
                        Describe(root.transform, report, 0, root.name == "Raceway" ? 3 : 0);
                    if (path == House)
                    {
                        Transform room = GameObject.Find(Playroom)?.transform;
                        if (room != null) Describe(room, report, 0, 3);
                    }
                }
                Directory.CreateDirectory("Logs");
                File.WriteAllText("Logs/JamPolish-audit.txt", report.ToString());
                Debug.Log("[Jam polish] Audit saved to Logs/JamPolish-audit.txt");
                EditorApplication.Exit(0);
            }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }

        static void Describe(Transform t, StringBuilder report, int level, int depth)
        {
            Renderer[] renderers = t.GetComponentsInChildren<Renderer>(true);
            Bounds bounds = new Bounds(t.position, Vector3.zero);
            bool any = false;
            foreach (Renderer r in renderers)
            {
                if (r is ParticleSystemRenderer || !r.enabled || !r.gameObject.activeInHierarchy) continue;
                if (!any) { bounds = r.bounds; any = true; } else bounds.Encapsulate(r.bounds);
            }
            report.AppendLine(new string(' ', level * 2) + t.name + " active=" + t.gameObject.activeSelf
                + " position=" + t.position.ToString("F2") + " scale=" + t.lossyScale.ToString("F2")
                + " min=" + bounds.min.ToString("F2") + " max=" + bounds.max.ToString("F2")
                + " components=" + string.Join(",", t.GetComponents<Component>().Where(c => c != null).Select(c => c.GetType().Name)));
            if (level < depth) foreach (Transform child in t) Describe(child, report, level + 1, depth);
        }
    }
}
