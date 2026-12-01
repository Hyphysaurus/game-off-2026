#if UNITY_EDITOR
using System.Linq;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// D-0322 (branch build-up): the living room's baby gates become star doors, with a gold star behind each.
    /// - Gate_Kitchen (the kitchen and dining room, x 485..): opens at 6 stars; star 'kitchen-raid' in the kitchen.
    /// - Gate_EntryS + Gate_EntryE (the front-door hall, x 30..140, z -60..): open at 10 stars; star 'front-hall' there.
    /// Each gate gets StarGate, a touch box and a plaque on both faces; each star is a copy of the hallway's way-back star
    /// (WayBackStar, its trail emptied, out once the living room was visited). Re-run safe: its stars are replaced, the
    /// gates' StarGate set again. Run headless: -executeMethod ShiftJam.StarGatesLander.Land
    /// </summary>
    public static class StarGatesLander
    {
        private const string Tag = "[StarGates]";
        private const string StarsRoot = "Star Gates (D-0322)";

        [MenuItem("Shift Jam/Build Up/Land Star Gates (D-0322)")]
        public static void Land()
        {
            var log = new StringBuilder();
            bool ok = true;
            var set = Resources.Load<ObjectiveSet>("ObjectiveSet");
            AddStar(set, "kitchen-raid", "Kitchen raid", "Downstairs", log);
            AddStar(set, "front-hall", "The front hall", "Downstairs", log);

            var scene = EditorSceneManager.OpenScene("Assets/_Game/Scenes/Greybox.unity", OpenSceneMode.Single);
            GameObject old = scene.GetRootGameObjects().FirstOrDefault(g => g.name == StarsRoot);
            if (old != null) Object.DestroyImmediate(old);
            var root = new GameObject(StarsRoot).transform;

            var all = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToList();
            Transform Find(string name) => all.FirstOrDefault(t => t != null && t.name == name);
            var font = Resources.Load<TMP_FontAsset>("HUD/Fredoka SDF");

            ok &= Gate(Find("Gate_Kitchen"), 6, "kitchen", font, log);
            ok &= Gate(Find("Gate_EntryS"), 10, "front hall", font, log);
            ok &= Gate(Find("Gate_EntryE"), 10, "front hall", font, log);

            Transform template = Find("WayBackStar");
            if (template == null) { log.AppendLine($"{Tag} NOT: no WayBackStar to copy (land the world pass first)"); ok = false; }
            else
            {
                ok &= Star(template, root, "Kitchen Star", "kitchen-raid", new Vector2(600f, -150f), log);
                ok &= Star(template, root, "Front Hall Star", "front-hall", new Vector2(85f, 0f), log);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            log.AppendLine($"{Tag} {(ok ? "LANDED" : "LANDED WITH GAPS")} and saved.");
            Debug.Log(log.ToString());
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }

        private static void AddStar(ObjectiveSet set, string id, string title, string room, StringBuilder log)
        {
            if (set == null) { log.AppendLine($"{Tag} NOT: no ObjectiveSet"); return; }
            var so = new SerializedObject(set);
            SerializedProperty stars = so.FindProperty("stars");
            for (int i = 0; i < stars.arraySize; i++) if (stars.GetArrayElementAtIndex(i).FindPropertyRelative("id").stringValue == id) { log.AppendLine($"{Tag} star '{id}' already there"); return; }
            stars.arraySize++;
            SerializedProperty e = stars.GetArrayElementAtIndex(stars.arraySize - 1);
            e.FindPropertyRelative("id").stringValue = id;
            e.FindPropertyRelative("title").stringValue = title;
            e.FindPropertyRelative("room").stringValue = room;
            e.FindPropertyRelative("doneWhen").arraySize = 0;
            so.ApplyModifiedPropertiesWithoutUndo();
            log.AppendLine($"{Tag} OBJECTIVESET: added star '{id}' \"{title}\" ({room}); stars now {stars.arraySize}");
        }

        private static bool Gate(Transform gate, int needed, string name, TMP_FontAsset font, StringBuilder log)
        {
            if (gate == null) { log.AppendLine($"{Tag} NOT: a gate for the {name} is missing"); return false; }
            Bounds b = default; bool any = false;
            foreach (Renderer r in gate.GetComponentsInChildren<Renderer>(true)) { if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds); }
            if (!any) { log.AppendLine($"{Tag} NOT: {gate.name} draws nothing"); return false; }
            var sg = gate.GetComponent<StarGate>() ?? gate.gameObject.AddComponent<StarGate>();
            // its touch box: a trigger round the gate, a little thicker (on the gate itself, so StarGate hears it)
            var touch = gate.GetComponents<BoxCollider>().FirstOrDefault(c => c.isTrigger) ?? gate.gameObject.AddComponent<BoxCollider>();
            touch.isTrigger = true;
            touch.center = gate.InverseTransformPoint(b.center);
            Vector3 size = gate.InverseTransformVector(b.size); size = new Vector3(Mathf.Abs(size.x) + 6f, Mathf.Abs(size.y), Mathf.Abs(size.z) + 6f);
            touch.size = size;
            // the plaque on both faces, over the gate's middle
            foreach (Transform t in gate.Cast<Transform>().Where(t => t.name.StartsWith("Plaque")).ToList()) Object.DestroyImmediate(t.gameObject);
            bool alongX = b.size.x >= b.size.z;
            for (int side = -1; side <= 1; side += 2)
            {
                var go = new GameObject("Plaque" + (side < 0 ? "A" : "B"));
                go.transform.SetParent(gate, true);
                Vector3 normal = alongX ? Vector3.forward * side : Vector3.right * side;
                go.transform.position = new Vector3(b.center.x, b.max.y + 8f, b.center.z) + normal * 1.5f;
                go.transform.rotation = Quaternion.LookRotation(-normal, Vector3.up);
                var tmp = go.AddComponent<TextMeshPro>();
                if (font != null) tmp.font = font;
                tmp.text = needed + " STARS";
                tmp.fontSize = 60f;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.color = new Color(1f, 0.82f, 0.35f);
                tmp.rectTransform.sizeDelta = new Vector2(60f, 14f);
                tmp.outlineWidth = 0.2f;
            }
            sg.Setup(needed, name, null);
            EditorUtility.SetDirty(gate.gameObject);
            log.AppendLine($"{Tag} D-0322 GATE {gate.name}: opens at {needed} stars ('{name}'), {b.size.x:F0} x {b.size.z:F0} at {b.center}");
            return true;
        }

        private static bool Star(Transform template, Transform root, string name, string id, Vector2 at, StringBuilder log)
        {
            if (!Physics.Raycast(new Vector3(at.x, -40f, at.y), Vector3.down, out RaycastHit hit, 200f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            { log.AppendLine($"{Tag} NOT: {name}: no floor under ({at.x}, {at.y})"); return false; }
            var go = Object.Instantiate(template.gameObject, root);
            go.name = name;
            go.transform.position = hit.point + Vector3.up * 1.6f;
            var star = go.GetComponent<WayBackStar>();
            var so = new SerializedObject(star);
            so.FindProperty("starId").stringValue = id;
            so.FindProperty("unlockZone").stringValue = "downstairs";
            so.FindProperty("trail").arraySize = 0;
            so.ApplyModifiedPropertiesWithoutUndo();
            log.AppendLine($"{Tag} D-0322 STAR {name}: '{id}' at {go.transform.position} (on '{hit.collider.name}')");
            return true;
        }
    }
}
#endif
