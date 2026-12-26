#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ShiftJam
{
    /// <summary>
    /// Finds where every star is: a star's id written on something in the house (a YardStar, a hook), or in the settings
    /// a thing in the house loads (a mini game), or a rule that names an object. Writes Resources/StarPlaces.asset and
    /// Logs/scene-check/stars.txt. It never saves a scene.
    /// </summary>
    public static class StarPlacesTool
    {
        private const string House = "Assets/_Game/Scenes/Greybox.unity";
        private const string AssetPath = "Assets/_Game/Resources/" + StarPlaces.ResourceName + ".asset";

        [MenuItem("Shift Jam/Stars/Gather Star Places")]
        public static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Scene scene = EditorSceneManager.OpenScene(House, OpenSceneMode.Single);
            SceneCheck.MergeParts(scene);
            Physics.SyncTransforms();
            var set = Resources.Load<ObjectiveSet>("ObjectiveSet");
            var ids = new HashSet<string>(set.stars.Select(s => s.id));
            var found = new Dictionary<string, List<(Vector3 at, string source)>>();
            void Add(string id, Vector3 at, string source)
            {
                if (!found.TryGetValue(id, out var list)) found[id] = list = new List<(Vector3, string)>();
                list.Add((at, source));
            }

            var settings = new Dictionary<Type, ScriptableObject>();
            foreach (MonoBehaviour thing in scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<MonoBehaviour>(true)))
            {
                if (thing == null) continue;
                string name = thing.GetType().Name;
                foreach (string id in Strings(thing).Where(ids.Contains)) Add(id, thing.transform.position, name + " on " + thing.name);
                for (Type t = thing.GetType(); t != null && t != typeof(MonoBehaviour); t = t.BaseType)
                    foreach (FieldInfo field in t.GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.DeclaredOnly))
                    {
                        if (!typeof(ScriptableObject).IsAssignableFrom(field.FieldType) || field.FieldType == typeof(ObjectiveSet)) continue;
                        if (!settings.TryGetValue(field.FieldType, out ScriptableObject loaded))
                        {
                            MethodInfo load = field.FieldType.GetMethod("Load", BindingFlags.Static | BindingFlags.Public, null, Type.EmptyTypes, null);
                            settings[field.FieldType] = loaded = load != null ? load.Invoke(null, null) as ScriptableObject : null;
                        }
                        if (loaded != null)
                            foreach (string id in Strings(loaded).Where(ids.Contains)) Add(id, thing.transform.position, name + " (" + loaded.GetType().Name + ") on " + thing.name);
                    }
            }

            foreach (ObjectiveStar star in set.stars)
                foreach (ObjectiveRule rule in star.doneWhen ?? new ObjectiveRule[0])
                    foreach (string path in rule?.objects ?? new string[0])
                    {
                        Transform t = Objectives.Resolve(scene, path);
                        if (t != null) Add(star.id, t.position, "rule " + rule.when + " on " + t.name);
                    }

            var asset = AssetDatabase.LoadAssetAtPath<StarPlaces>(AssetPath);
            if (asset == null) { asset = ScriptableObject.CreateInstance<StarPlaces>(); AssetDatabase.CreateAsset(asset, AssetPath); }
            var byHand = asset.places.Where(p => p.byHand && ids.Contains(p.id)).ToDictionary(p => p.id);
            var places = new List<StarPlaces.Place>();
            foreach (ObjectiveStar star in set.stars)
                if (byHand.TryGetValue(star.id, out var kept)) places.Add(kept);
                else if (found.TryGetValue(star.id, out var list)) places.Add(new StarPlaces.Place { id = star.id, position = list[0].at, source = list[0].source });
            asset.places = places.ToArray();
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();

            // The check: each place's zone box should be the zone the star is listed under.
            foreach (ZoneBox z in UnityEngine.Object.FindObjectsByType<ZoneBox>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) ZoneBox.Track(z, z.Id, z.GetComponent<BoxCollider>());
            foreach (ArrivalCard a in UnityEngine.Object.FindObjectsByType<ArrivalCard>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) ZoneBox.Track(a, a.Id, a.GetComponent<BoxCollider>());
            var report = new StringBuilder();
            report.AppendLine($"STARS {set.stars.Length}, placed {places.Count}, MISSING {set.stars.Length - places.Count}");
            foreach (ObjectiveStar star in set.stars)
            {
                StarPlaces.Place p = places.FirstOrDefault(x => x.id == star.id);
                if (p.id == null) { report.AppendLine($"MISSING\t{star.id}\t{star.room}"); continue; }
                int zone = ZoneBox.ZoneAt(p.position, scene.handle, set.zones);
                int spread = found.TryGetValue(star.id, out var all) ? all.Count(a => Vector3.Distance(a.at, p.position) > 30f) : 0;
                report.AppendLine($"{star.id}\t{star.room}\t{(zone < 0 ? "-" : set.zones[zone].room)}\t{p.position.x:0},{p.position.y:0},{p.position.z:0}\t{p.source}{(spread > 0 ? $"\tALSO {spread} elsewhere" : "")}");
            }
            Directory.CreateDirectory("Logs/scene-check");
            File.WriteAllText("Logs/scene-check/stars.txt", report.ToString());
            Debug.Log("[StarPlaces] " + report.ToString().Split('\n')[0]);
            EditorSceneManager.OpenScene(House, OpenSceneMode.Single);
        }

        private static IEnumerable<string> Strings(UnityEngine.Object of)
        {
            var all = new SerializedObject(of).GetIterator();
            while (all.Next(true))
                if (all.propertyType == SerializedPropertyType.String) yield return all.stringValue;
        }
    }
}
#endif
