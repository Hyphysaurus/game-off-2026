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
    /// The house and the garden as two places (D-0278). Menu: Shift Jam > Atmosphere > Land House And Garden (D-0278), on
    /// the open Greybox; marked changed, not saved (Ctrl+S keeps it). <see cref="Land"/> returns the report.
    /// - Profiles under Data/Atmosphere, made once and never written again (change them by hand after): House = the house
    ///   as it was before Gaia (no fog, its dim warm ambient, the default sky, a view of 1000); Garden = the scene's sky,
    ///   ambient and fog as Gaia set them when this first ran, with the fog thinned so the mountains show and a view of 6000.
    /// - Zones under the scene's "Atmosphere (D-0278)" (made again each run): House, Everywhere, priority 0, with the
    ///   house's own sun (every directional light that is not the scene's Sun) switched on as before Gaia; Garden, the box
    ///   over the yard and its hills (from GaiaYardSettings: it follows the yard when the yard grows), priority 10, with the
    ///   scene's Sun (Gaia's) and the global volumes beside it.
    /// - The scene's own lighting values are set to House's, so the editor shows the house as the game starts it.
    /// </summary>
    public static class AtmosphereWiring
    {
        private const string Tag = "[Atmosphere]";
        private const string Folder = "Assets/_Game/Data/Atmosphere";
        private const string RootName = "Atmosphere (D-0278)";
        private const string HouseRoot = "Environment/Zones", OutsideRoot = "Environment/Zones/R0_Outside";
        private const float GardenPad = 20f, GardenBeyondGate = 130f;   // the box past the fence's sides, and past the back gate (its pen and Goal)

        [MenuItem("Shift Jam/Atmosphere/Land House And Garden (D-0278)")]
        public static void LandMenu() => Debug.Log(Land(SceneManager.GetActiveScene()));

        public static string Land(Scene scene)
        {
            var b = new StringBuilder();
            var yard = AssetDatabase.LoadAssetAtPath<GaiaYardSettings>(GaiaYardSettings.AssetPath);
            if (yard == null) return $"{Tag} NOT landed: no {GaiaYardSettings.AssetPath} (land the backyard first).";
            Light sun = RenderSettings.sun;
            AtmosphereProfile house = HouseProfile(b), garden = GardenProfile(b);

            foreach (GameObject root in scene.GetRootGameObjects())
                if (root.name == RootName) Object.DestroyImmediate(root);
            var holder = new GameObject(RootName);
            SceneManager.MoveGameObjectToScene(holder, scene);

            // The house's own sun: every directional light that is not the scene's Sun, switched on as it was before Gaia.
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

            AtmosphereZone houseZone = Zone(holder.transform, "House", house, 0, true, Vector3.zero, Vector3.zero, houseLights.ToArray(), new Volume[0]);
            // The garden: the fenced yard and a little more, from just past the house's furthest part over the yard (the
            // back wall, the Stairway tunnel that pokes out of it), so no room of the house is ever lit as the garden.
            float houseNorth = HouseNorthEdge(scene, yard.yardX.x - GardenPad, yard.yardX.y + GardenPad);
            var min = new Vector3(yard.yardX.x - GardenPad, yard.groundY - 200f, Mathf.Max(yard.yardZ.x, houseNorth + 2f));
            var max = new Vector3(yard.yardX.y + GardenPad, yard.groundY + 3000f, yard.yardZ.y + GardenBeyondGate);
            b.AppendLine($"{Tag} the house reaches z {houseNorth:F0} over the yard: the garden starts at z {min.z:F0}.");
            AtmosphereZone gardenZone = Zone(holder.transform, "Garden", garden, 10, false, (min + max) * 0.5f, max - min,
                sun != null ? new[] { sun } : new Light[0], globalVolumes.ToArray());
            b.AppendLine($"{Tag} zones: House (everywhere, priority 0, lights: {Names(houseZone.lights)}); Garden (x {min.x:F0}..{max.x:F0}, z {min.z:F0}..{max.z:F0}, priority 10, lights: {Names(gardenZone.lights)}, volumes: {gardenZone.volumes.Length}).");
            if (sun == null) b.AppendLine($"{Tag} WARNING the scene has no Sun (Lighting > Environment > Sun Source): the garden has no sun of its own.");

            // The editor shows what the game starts with: the house.
            Write(house);
            b.AppendLine($"{Tag} the scene's lighting values are House's now (fog {RenderSettings.fog}, ambient {RenderSettings.ambientMode}).");
            EditorSceneManager.MarkSceneDirty(scene);
            return b.ToString();
        }

        /// <summary>The furthest the house's parts reach north (z) between <paramref name="x0"/> and <paramref name="x1"/>.</summary>
        private static float HouseNorthEdge(Scene scene, float x0, float x1)
        {
            float edge = float.MinValue;
            Transform house = Objectives.Resolve(scene, HouseRoot), outside = Objectives.Resolve(scene, OutsideRoot);
            if (house == null) return edge;
            foreach (Renderer r in house.GetComponentsInChildren<Renderer>(false))
            {
                if (r is ParticleSystemRenderer || (outside != null && r.transform.IsChildOf(outside))) continue;
                Bounds bb = r.bounds;
                if (bb.max.x < x0 || bb.min.x > x1) continue;
                edge = Mathf.Max(edge, bb.max.z);
            }
            return edge;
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
