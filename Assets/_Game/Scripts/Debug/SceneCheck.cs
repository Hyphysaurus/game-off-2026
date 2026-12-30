#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ShiftJam
{
    /// <summary>
    /// The safety net for splitting the house scene. Opens it without Play and without saving, and writes to
    /// Logs/scene-check/: every objective path that does not resolve, the counts that must not change, and every
    /// serialized link from one part of the scene to another (a link across two scenes cannot be saved by Unity).
    /// Run it before and after a move and compare the two reports.
    /// </summary>
    public static class SceneCheck
    {
        private const string House = "Assets/_Game/Scenes/Greybox.unity";
        private const string OutFolder = "Logs/scene-check";

        [MenuItem("Shift Jam/House/Check The Scene")]
        public static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Scene scene = EditorSceneManager.OpenScene(House, OpenSceneMode.Single);
            var set = Resources.Load<ObjectiveSet>("ObjectiveSet");
            if (set == null) throw new InvalidOperationException("Resources/ObjectiveSet is missing");

            MergeParts(scene);

            var report = new StringBuilder();
            Objectives(scene, set, report);
            WardrobeRoute(scene, report);
            Counts(scene, set, report);
            Links(scene, report);

            Directory.CreateDirectory(OutFolder);
            File.WriteAllText(OutFolder + "/report.txt", report.ToString());
            Debug.Log("[SceneCheck] written to " + OutFolder + "/report.txt");
            // The merged scene is only for looking at: reopened, so that a save can never undo the split.
            EditorSceneManager.OpenScene(House, OpenSceneMode.Single);
        }

        /// <summary>The house as the game has it: every part brought in, in memory only.</summary>
        internal static void MergeParts(Scene scene)
        {
            foreach (HouseParts parts in scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<HouseParts>(true)).ToArray())
                foreach (string name in parts.Parts)
                    SceneManager.MergeScenes(EditorSceneManager.OpenScene(HouseParts.PathOf(name), OpenSceneMode.Additive), scene);
        }

        private static void Objectives(Scene scene, ObjectiveSet set, StringBuilder report)
        {
            var missing = new List<string>();
            int checkedPaths = 0;

            void Check(string owner, string path)
            {
                if (string.IsNullOrWhiteSpace(path)) return;
                checkedPaths++;
                if (ShiftJam.Objectives.Resolve(scene, path) == null) missing.Add(owner + " -> " + path);
            }

            void Rules(string owner, ObjectiveRule[] rules)
            {
                foreach (ObjectiveRule rule in rules ?? new ObjectiveRule[0])
                {
                    if (rule == null || (!string.IsNullOrEmpty(rule.scene) && rule.scene != scene.name)) continue;
                    if (rule.when == ObjectiveEvent.ZoneEntered) continue;   // names a zone, not an object
                    foreach (string path in rule.objects ?? new string[0]) Check(owner, path);
                }
            }

            foreach (ObjectiveStep step in set.steps)
            {
                Rules("step " + step.id, step.doneWhen);
                bool here = step.doneWhen == null || step.doneWhen.Length == 0 || string.IsNullOrEmpty(step.doneWhen[0].scene) || step.doneWhen[0].scene == scene.name;
                if (here) Check("step target " + step.id, step.target);
            }
            foreach (ObjectiveStar star in set.stars) Rules("star " + star.id, star.doneWhen);

            report.AppendLine($"OBJECTIVE PATHS: {checkedPaths} checked, {missing.Count} missing");
            foreach (string line in missing.OrderBy(x => x, StringComparer.Ordinal)) report.AppendLine("  " + line);
        }

        // A valid target path alone cannot detect a portal skipping the whole climb.
        private static void WardrobeRoute(Scene scene, StringBuilder report)
        {
            const string rooms = "Environment/Zones/", playroom = rooms + "R3_Playroom/";
            const string start = playroom + "Playroom Wardrobe/Start", roof = "House Wardrobe Climb/6 The string of lights/";
            var reveal = ShiftJam.Objectives.Resolve(scene, playroom + "Reveal")?.GetComponent<RoomReveal>();

            void Check(string from, string to, string step, bool showsRoom)
            {
                var door = ShiftJam.Objectives.Resolve(scene, from)?.GetComponent<Portal>();
                var landing = ShiftJam.Objectives.Resolve(scene, to);
                bool valid = door != null && door.isActiveAndEnabled && !door.AnySize && door.RequiredSize == ShiftSize.Toy &&
                    landing != null && landing.gameObject.activeInHierarchy && reveal != null && reveal.isActiveAndEnabled;
                int reveals = 0, hooks = 0;
                if (valid)
                {
                    using var so = new SerializedObject(door);
                    valid = so.FindProperty("target").objectReferenceValue == landing;
                    var calls = so.FindProperty("onUsed.m_PersistentCalls.m_Calls");
                    for (int i = 0; i < calls.arraySize; i++)
                    {
                        var call = calls.GetArrayElementAtIndex(i);
                        if (call.FindPropertyRelative("m_CallState").intValue == 0) continue;
                        var receiver = call.FindPropertyRelative("m_Target").objectReferenceValue;
                        string method = call.FindPropertyRelative("m_MethodName").stringValue;
                        if (receiver == reveal && method == nameof(RoomReveal.Play)) reveals++;
                        if (receiver is ObjectiveHook h && h.isActiveAndEnabled && h.What == ObjectiveHook.Kind.Step &&
                            h.Id == step && method == nameof(ObjectiveHook.Fire)) hooks++;
                    }
                }
                valid &= hooks == 1 && reveals == (showsRoom ? 1 : 0);
                report.AppendLine($"  {(valid ? "OK" : "FAILED")} {from} -> {to} ({step} hooks {hooks}, reveals {reveals})");
            }

            report.AppendLine("WARDROBE ROUTE");
            Check(rooms + "R2_FlatzoneHallway/ExitPortal", start, "wardrobe", false);
            Check(playroom + "WardrobeHole", start, "wardrobe", false);
            Check(roof + "Out on top", roof + "Way out", "core-c", true);
        }

        private static void Counts(Scene scene, ObjectiveSet set, StringBuilder report)
        {
            Transform[] all = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToArray();
            int missingScripts = all.Sum(t => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject));
            string[] ids = set.stars.Select(s => s.id).ToArray();

            report.AppendLine("COUNTS");
            report.AppendLine($"  objects {all.Length}");
            report.AppendLine($"  roots {scene.rootCount}");
            report.AppendLine($"  missing scripts {missingScripts}");
            report.AppendLine($"  stars {ids.Length}, different ids {ids.Distinct().Count()}");
            report.AppendLine($"  map rooms {all.Count(t => t.GetComponent<MapRoom>() != null)}");
            report.AppendLine($"  warp points {all.Count(t => t.GetComponent<WarpPoint>() != null)}");
        }

        /// <summary>The part of the house a thing belongs to: its root, or for the big Environment root the zone under it.</summary>
        private static string Part(Transform t)
        {
            var chain = new List<string>();
            for (; t != null; t = t.parent) chain.Add(t.name);
            chain.Reverse();
            int depth = chain[0] == "Environment" ? Math.Min(3, chain.Count) : 1;
            return string.Join("/", chain.Take(depth));
        }

        private static Transform SceneTransform(UnityEngine.Object value, Scene scene)
        {
            GameObject go = value is GameObject g ? g : value is Component c ? c.gameObject : null;
            return go != null && go.scene == scene ? go.transform : null;
        }

        private static void Links(Scene scene, StringBuilder report)
        {
            var links = new SortedDictionary<string, SortedSet<string>>(StringComparer.Ordinal);
            foreach (GameObject root in scene.GetRootGameObjects())
            foreach (Component component in root.GetComponentsInChildren<Component>(true))
            {
                // Transforms only hold the tree itself, which moves with the object.
                if (component == null || component is Transform) continue;
                string from = Part(component.transform);
                using var serialized = new SerializedObject(component);
                SerializedProperty property = serialized.GetIterator();
                while (property.Next(true))
                {
                    if (property.propertyType != SerializedPropertyType.ObjectReference) continue;
                    Transform target = SceneTransform(property.objectReferenceValue, scene);
                    if (target == null) continue;
                    string to = Part(target);
                    if (to == from) continue;
                    string key = from + "  ->  " + to;
                    if (!links.TryGetValue(key, out SortedSet<string> fields)) links[key] = fields = new SortedSet<string>(StringComparer.Ordinal);
                    fields.Add(component.GetType().Name + "." + property.propertyPath);
                }
            }

            report.AppendLine($"LINKS BETWEEN PARTS: {links.Count}");
            foreach (var link in links) report.AppendLine("  " + link.Key + "  [" + string.Join(", ", link.Value.Take(6)) + (link.Value.Count > 6 ? ", …" : "") + "]");

            var parts = scene.GetRootGameObjects().Select(r => r.name).ToDictionary(n => n, n => 0, StringComparer.Ordinal);
            foreach (string key in links.Keys)
                foreach (string end in key.Split(new[] { "  ->  " }, StringSplitOptions.None))
                    if (parts.ContainsKey(end)) parts[end]++;
            var free = parts.Where(p => p.Value == 0).Select(p => p.Key).OrderBy(x => x, StringComparer.Ordinal).ToArray();
            report.AppendLine($"ROOTS WITH NO LINK IN OR OUT: {free.Length}");
            foreach (string name in free) report.AppendLine("  " + name);
        }
    }
}
#endif
