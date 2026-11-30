#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace ShiftJam
{
    /// <summary>
    /// The house and the garden as places (D-0278; D-0280: the garden is the world, the house's rooms are boxes in it).
    /// Menu: Shift Jam > Atmosphere > Land House And Garden (D-0278), on the open Greybox; marked changed, not saved.
    /// <see cref="Land"/> returns the report.
    /// - Profiles under Data/Atmosphere, made once and never written again (change them by hand after): House = the house
    ///   as it was before Gaia (no fog, its dim warm ambient, the default sky, a view of 1000); Garden = the scene's sky,
    ///   ambient and fog as Gaia set them when this first ran, with the fog thinned so the mountains show and a view of 6000.
    /// - Zones under the scene's "Atmosphere (D-0278)" (made again each run): Garden, Everywhere, priority 0, with the
    ///   scene's Sun (Gaia's) and the global volumes beside it; one House box over each room of the house (the rooms are
    ///   the house shell's: HouseShellSettings > House Root, less Not Rooms), priority 10, with the house's own sun (every
    ///   directional light that is not the scene's Sun) switched on as before Gaia. Inside any room it is the house; out
    ///   in the garden, all round the house, it is the garden.
    /// - Grades (D-0285): a place's post-processing (AtmosphereProfile > Grade) rides a global volume "Grade: House" under
    ///   the same root, listed by that place's zones, so the director fades it with them. The house's is made once from the
    ///   garden's volume (Gaia's tonemapping, bloom, colour and white balance, without its sky, clouds and fog).
    /// - The scene's own lighting values are set to House's, so the editor shows the house as the game starts it.
    /// </summary>
    public static class AtmosphereWiring
    {
        private const string Tag = "[Atmosphere]";
        private const string Folder = "Assets/_Game/Data/Atmosphere";
        private const string RootName = "Atmosphere (D-0278)";
        private const float RoomPad = 2f;

        [MenuItem("Shift Jam/Atmosphere/Land House And Garden (D-0278)")]
        public static void LandMenu() => Debug.Log(Land(SceneManager.GetActiveScene()));

        public static string Land(Scene scene)
        {
            var b = new StringBuilder();
            var shell = AssetDatabase.LoadAssetAtPath<HouseShellSettings>(HouseShellSettings.AssetPath);
            if (shell == null) return $"{Tag} NOT landed: no {HouseShellSettings.AssetPath} (it says which children of the house are its rooms).";
            Light sun = RenderSettings.sun;
            AtmosphereProfile house = HouseProfile(b), garden = GardenProfile(b);

            foreach (GameObject root in scene.GetRootGameObjects())
                if (root.name == RootName) Object.DestroyImmediate(root);
            var holder = new GameObject(RootName);
            SceneManager.MoveGameObjectToScene(holder, scene);

            var houseLights = new List<Light>();
            var globalVolumes = new List<Volume>();
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Light l in root.GetComponentsInChildren<Light>(true))
                {
                    if (l.type != LightType.Directional || l == sun) continue;
                    if (!l.gameObject.activeSelf) { l.gameObject.SetActive(true); b.AppendLine($"{Tag} switched the house's sun {l.name} back on (Gaia had switched it off)."); }
                    houseLights.Add(l);
                }
                if (sun != null && sun.transform.parent != null)
                    foreach (Volume v in root.GetComponentsInChildren<Volume>(true))
                        if (v.isGlobal && v.transform.parent == sun.transform.parent) globalVolumes.Add(v);
            }

            AtmosphereZone gardenZone = Zone(holder.transform, "Garden", garden, 0, true, Vector3.zero, Vector3.zero,
                sun != null ? new[] { sun } : new Light[0], globalVolumes.ToArray());
            Volume houseGrade = Grade(holder.transform, house, "House", globalVolumes, b);
            Volume[] houseVolumes = houseGrade != null ? new[] { houseGrade } : new Volume[0];
            var rooms = new List<string>();
            Transform houseRoot = Objectives.Resolve(scene, shell.houseRoot);
            if (houseRoot != null)
                foreach (Transform room in houseRoot)
                {
                    if (!HouseTiles.IsRoom(room, shell)) continue;   // the outside, the rides and the makers' own roots
                    bool any = false; Bounds all = default;
                    foreach (Renderer r in room.GetComponentsInChildren<Renderer>(false))
                    {
                        if (r is ParticleSystemRenderer) continue;
                        if (!any) { all = r.bounds; any = true; } else all.Encapsulate(r.bounds);
                    }
                    if (!any) continue;
                    all.Expand(RoomPad * 2f);
                    Zone(holder.transform, "House: " + room.name, house, 10, false, all.center, all.size, houseLights.ToArray(), houseVolumes);
                    rooms.Add(room.name);
                }
            b.AppendLine($"{Tag} zones: Garden everywhere (priority 0; lights {Names(gardenZone.lights)}, volumes {gardenZone.volumes.Length}); House boxes over {string.Join(", ", rooms)} (priority 10; lights {Names(houseLights.ToArray())}).");
            if (sun == null) b.AppendLine($"{Tag} WARNING the scene has no Sun (Lighting > Environment > Sun Source): the garden has no sun of its own.");

            Write(house);
            b.AppendLine($"{Tag} the scene's lighting values are House's now (fog {RenderSettings.fog}, ambient {RenderSettings.ambientMode}).");
            EditorSceneManager.MarkSceneDirty(scene);
            return b.ToString();
        }

        /// <summary>The global volume that carries a place's grade (AtmosphereProfile > Grade), its weight that place's share
        /// (the director scales it with the zones that list it). A place with no grade yet gets one made once from the
        /// post-processing of <paramref name="from"/> (the garden's volumes): what Gaia's volume laid over the whole scene,
        /// less its sky, clouds and fog. His 30 Nov "it doesn't appear to be as processed as before": the garden's volume
        /// fades out indoors with its sky, and its tonemapping and bloom went with it. Null when there is nothing to wear.</summary>
        private static Volume Grade(Transform holder, AtmosphereProfile place, string name, List<Volume> from, StringBuilder b)
        {
            if (place.grade == null)
            {
                place.grade = MadeGrade(name, from, b);
                if (place.grade != null) { EditorUtility.SetDirty(place); AssetDatabase.SaveAssetIfDirty(place); }
            }
            if (place.grade == null) { b.AppendLine($"{Tag} grade: {name} has none (and no volume to copy one from): the default look only."); return null; }
            float over = 0f;
            foreach (Volume v in from) over = Mathf.Max(over, v.priority);
            var go = new GameObject("Grade: " + name);
            go.transform.SetParent(holder, false);
            var volume = go.AddComponent<Volume>();
            volume.isGlobal = true; volume.priority = over + 1f; volume.weight = 1f; volume.sharedProfile = place.grade;
            var worn = new List<string>();
            foreach (VolumeComponent c in place.grade.components) if (c != null && c.active) worn.Add(c.GetType().Name);
            b.AppendLine($"{Tag} grade: {name} wears {AssetDatabase.GetAssetPath(place.grade)} ({string.Join(", ", worn)}) on \"{go.name}\" (priority {volume.priority}); its weight is the {name.ToLower()}'s share.");
            return volume;
        }

        /// <summary>A grade asset for a place, made once: the render pipeline's own post-processing overrides found on the
        /// given volumes (the first that has each kind), copied. Sky, cloud and fog overrides of other packages stay behind.</summary>
        private static VolumeProfile MadeGrade(string name, List<Volume> from, StringBuilder b)
        {
            string path = $"{Folder}/{name}_Grade.asset";
            var grade = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (grade != null) return grade;
            var copies = new List<VolumeComponent>();
            var kinds = new HashSet<System.Type>();
            foreach (Volume v in from)
            {
                if (v == null || v.sharedProfile == null) continue;
                foreach (VolumeComponent c in v.sharedProfile.components)
                {
                    if (c == null || !c.active || !(c is IPostProcessComponent) || c.GetType().Namespace != typeof(UnityEngine.Rendering.Universal.Bloom).Namespace) continue;
                    if (!kinds.Add(c.GetType())) continue;
                    copies.Add(c);
                }
            }
            if (copies.Count == 0) return null;
            Directory.CreateDirectory(Folder);
            grade = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(grade, path);
            foreach (VolumeComponent c in copies)
            {
                VolumeComponent copy = Object.Instantiate(c);
                copy.name = c.GetType().Name;
                copy.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
                AssetDatabase.AddObjectToAsset(copy, grade);
                grade.components.Add(copy);
            }
            EditorUtility.SetDirty(grade);
            AssetDatabase.SaveAssets();
            b.AppendLine($"{Tag} made {path} from the garden's post-processing ({copies.Count} overrides): tune the house's look there.");
            return grade;
        }

        private static AtmosphereZone Zone(Transform parent, string name, AtmosphereProfile profile, int priority, bool everywhere, Vector3 centre, Vector3 size, Light[] lights, Volume[] volumes)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = centre;
            var z = go.AddComponent<AtmosphereZone>();
            z.profile = profile; z.priority = priority; z.everywhere = everywhere; z.size = size; z.lights = lights; z.volumes = volumes;
            return z;
        }

        private static AtmosphereProfile HouseProfile(StringBuilder b)
        {
            string path = Folder + "/House.asset";
            var p = AssetDatabase.LoadAssetAtPath<AtmosphereProfile>(path);
            if (p != null) return p;
            Directory.CreateDirectory(Folder);
            p = ScriptableObject.CreateInstance<AtmosphereProfile>();
            // The house's own values before Gaia (Greybox at ec2e35f, 27 Nov).
            p.fog = false; p.fogMode = FogMode.ExponentialSquared; p.fogColor = new Color(0.5f, 0.5f, 0.5f); p.fogDensity = 0.01f; p.fogEnd = 300f;
            p.ambientMode = AmbientMode.Trilight;
            p.skyColor = new Color(0.3f, 0.3f, 0.34f); p.equatorColor = new Color(0.24f, 0.22f, 0.2f); p.groundColor = new Color(0.12f, 0.1f, 0.09f);
            p.ambientIntensity = 1f; p.reflectionIntensity = 0.2f; p.viewDistance = 1000f;
            p.skybox = AssetDatabase.GetBuiltinExtraResource<Material>("Default-Skybox.mat");
            AssetDatabase.CreateAsset(p, path);
            b.AppendLine($"{Tag} made {path} (the house before Gaia).");
            return p;
        }

        private static AtmosphereProfile GardenProfile(StringBuilder b)
        {
            string path = Folder + "/Garden.asset";
            var p = AssetDatabase.LoadAssetAtPath<AtmosphereProfile>(path);
            if (p != null) return p;
            Directory.CreateDirectory(Folder);
            p = ScriptableObject.CreateInstance<AtmosphereProfile>();
            p.fog = true; p.fogMode = FogMode.ExponentialSquared; p.fogColor = RenderSettings.fogColor; p.fogDensity = 0.00035f;
            p.fogStart = RenderSettings.fogStartDistance; p.fogEnd = RenderSettings.fogEndDistance;
            p.ambientMode = RenderSettings.ambientMode;
            p.skyColor = RenderSettings.ambientSkyColor; p.equatorColor = RenderSettings.ambientEquatorColor; p.groundColor = RenderSettings.ambientGroundColor;
            p.ambientIntensity = RenderSettings.ambientIntensity; p.reflectionIntensity = RenderSettings.reflectionIntensity; p.viewDistance = 6000f;
            p.skybox = RenderSettings.skybox;
            AssetDatabase.CreateAsset(p, path);
            b.AppendLine($"{Tag} made {path} from the scene's current sky, ambient and fog colour (Gaia's), fog thinned to {p.fogDensity}, view {p.viewDistance}.");
            return p;
        }

        /// <summary>Sets the scene's own lighting values to a profile's (what the editor shows).</summary>
        private static void Write(AtmosphereProfile p)
        {
            RenderSettings.fog = p.fog; RenderSettings.fogMode = p.fogMode; RenderSettings.fogColor = p.fogColor; RenderSettings.fogDensity = p.fogDensity;
            RenderSettings.fogStartDistance = p.fogStart; RenderSettings.fogEndDistance = p.fogEnd;
            RenderSettings.ambientMode = p.ambientMode;
            RenderSettings.ambientSkyColor = p.skyColor; RenderSettings.ambientEquatorColor = p.equatorColor; RenderSettings.ambientGroundColor = p.groundColor;
            RenderSettings.ambientIntensity = p.ambientIntensity; RenderSettings.reflectionIntensity = p.reflectionIntensity;
            if (p.skybox != null) RenderSettings.skybox = p.skybox;
        }

        private static string Names(Light[] lights)
        {
            var n = new List<string>();
            foreach (Light l in lights) if (l != null) n.Add(l.name);
            return n.Count > 0 ? string.Join(", ", n) : "none";
        }
    }
}
#endif
