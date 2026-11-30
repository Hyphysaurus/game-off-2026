#if UNITY_EDITOR
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ShiftJam
{
    /// <summary>
    /// Lands the mountain backdrop (D-0277) into the open Greybox: one wide terrain under everything, its numbers in
    /// Data/Garden/BackdropSettings. Menu: Shift Jam > House > Land Mountain Backdrop (D-0277); marked changed, not saved.
    /// The play area is the yard terrain (found by its own terrain data, GaiaYardSettings > Ground) and the house (every
    /// renderer under Environment/Zones but the outside). Under the house the ground sits just below its floor; under the
    /// yard terrain it hides; round both it carries on from the yard terrain's own edge heights, settles to a plain and
    /// rises to ridged mountains from Mountain Start. Ground textures by height and slope: grass, earth, stone.
    /// Run it again after the yard changes: the mountains keep their distance from the yard's new edges.
    /// </summary>
    public static class BackdropBuilder
    {
        private const string Tag = "[Backdrop]";
        private const string TerrainFolder = "Assets/_Game/Art/Garden/Terrain";
        private const string HouseRoot = "Environment/Zones", OutsideRoot = "Environment/Zones/R0_Outside";
        private const string GrassLayer = "Assets/Toon Fantasy Nature/Terrain/Layer_TFF_Terrain_Grass_2A_D.terrainlayer";
        private const string EarthLayer = "Assets/Toon Fantasy Nature/Terrain/Layer_TFF_Terrain_Earth_2A_D.terrainlayer";
        private const string StoneLayer = "Assets/Toon Series/Toon Enchanted Meadow/Terrain/Terrain Data/Layer_TEM_Terrain_Stone_01A.terrainlayer";

        [MenuItem("Shift Jam/House/Land Mountain Backdrop (D-0277)")]
        public static void LandMenu() => Debug.Log(Land(SceneManager.GetActiveScene()));

        public static string Land(Scene scene)
        {
            var b = new StringBuilder();
            BackdropSettings s = Settings();
            var yard = AssetDatabase.LoadAssetAtPath<GaiaYardSettings>(GaiaYardSettings.AssetPath);
            Terrain yardGround = yard != null ? Wearing(scene, yard.ground) : null;
            if (yardGround == null) return $"{Tag} NOT landed: no yard terrain (GaiaYardSettings > Ground in the scene): land the backyard first.";
            Transform outside = Objectives.Resolve(scene, OutsideRoot);
            if (outside == null) return $"{Tag} NOT landed: no {OutsideRoot}.";

            Vector3 yp = yardGround.transform.position, ys = yardGround.terrainData.size;
            Rect yardRect = new Rect(yp.x, yp.z, ys.x, ys.z);
            Rect house = HouseRect(scene, outside);
            Rect play = Union(yardRect, house);
            float g = yard.groundY;

            float half = s.size * 0.5f;
            Vector2 origin = play.center - new Vector2(half, half);
            float bottom = g - s.hiddenDepth - 10f, span = s.peakHeight.y + s.hiddenDepth + 200f;
            TerrainData td = Data(s);
            int res = s.heightmapResolution;
            td.heightmapResolution = res;
            td.size = new Vector3(s.size, span, s.size);
            var h = new float[res, res];
            float step = s.size / (res - 1f), top = float.MinValue;
            var rng = new System.Random(s.seed);
            Vector2 seedShift = new Vector2((float)rng.NextDouble() * 1000f, (float)rng.NextDouble() * 1000f);
            for (int iz = 0; iz < res; iz++)
                for (int ix = 0; ix < res; ix++)
                {
                    float x = origin.x + ix * step, z = origin.y + iz * step;
                    float y = HeightAt(s, yardGround, yardRect, house, play, g, x, z, step, seedShift);
                    top = Mathf.Max(top, y);
                    h[iz, ix] = Mathf.Clamp01((y - bottom) / span);
                }
            td.SetHeights(0, 0, h);
            Paint(s, td, g, bottom);
            EditorUtility.SetDirty(td);
            AssetDatabase.SaveAssetIfDirty(td);

            Terrain t = Wearing(scene, td);
            if (t == null)
            {
                GameObject go = Terrain.CreateTerrainGameObject(td);
                go.name = "Mountain Backdrop (D-0277)";
                SceneManager.MoveGameObjectToScene(go, scene);
                go.transform.SetParent(outside, true);
                t = go.GetComponent<Terrain>();
                b.AppendLine($"{Tag} made the backdrop terrain under {OutsideRoot}.");
            }
            t.transform.SetPositionAndRotation(new Vector3(origin.x, bottom, origin.y), Quaternion.identity);
            t.materialTemplate = s.material != null ? s.material : yardGround.materialTemplate;
            t.drawInstanced = true;
            t.heightmapPixelError = 8f;
            t.basemapDistance = 20000f;
            EditorUtility.SetDirty(t);
            EditorSceneManager.MarkSceneDirty(scene);
            b.AppendLine($"{Tag} {s.size:F0} x {s.size:F0} centred on the play area ({play.xMin:F0}..{play.xMax:F0} x {play.yMin:F0}..{play.yMax:F0}); highest peak {top - g:F0} above the lawn; mountains from {s.mountainStart:F0} past the play area, full height {s.mountainStart + s.mountainRise:F0} past it.");
            return b.ToString();
        }

        private static float HeightAt(BackdropSettings s, Terrain yardGround, Rect yardRect, Rect house, Rect play, float g, float x, float z, float step, Vector2 seedShift)
        {
            var p = new Vector2(x, z);
            Rect inner = new Rect(yardRect.xMin + step, yardRect.yMin + step, yardRect.width - 2f * step, yardRect.height - 2f * step);
            if (inner.Contains(p)) return g - s.hiddenDepth;                    // under the yard terrain: out of sight
            if (Grow(house, 4f).Contains(p)) return g - 1.5f;                   // just under the house's floor, no trench by its walls
            float dYard = Distance(yardRect, p), dPlay = Distance(play, p);
            Vector2 edge = new Vector2(Mathf.Clamp(x, yardRect.xMin, yardRect.xMax), Mathf.Clamp(z, yardRect.yMin, yardRect.yMax));
            float border = yardGround.SampleHeight(new Vector3(edge.x, 0f, edge.y)) + yardGround.transform.position.y;
            float plain = g + s.plainBumps * Mathf.PerlinNoise((x + seedShift.x) / s.plainScale, (z + seedShift.y) / s.plainScale) * Smooth(dPlay / 300f);
            float near = Mathf.Lerp(border, plain, Smooth(dYard / s.blendWidth));
            // Round the ring (noise read on a circle, so it closes on itself): the mountains' foot comes nearer or goes
            // further, and the peaks rise higher or dip to passes, so the horizon is no even crater wall.
            Vector2 from = p - play.center;
            float angle = Mathf.Atan2(from.y, from.x);
            float ringA = Mathf.PerlinNoise(Mathf.Cos(angle) * s.ringSwells + seedShift.x * 0.01f + 3.7f, Mathf.Sin(angle) * s.ringSwells + seedShift.y * 0.01f + 1.3f);
            float ringB = Mathf.PerlinNoise(Mathf.Cos(angle) * s.ringSwells * 1.7f + 11.1f, Mathf.Sin(angle) * s.ringSwells * 1.7f + 5.9f);
            float start = s.mountainStart + (ringA * 2f - 1f) * s.startVariation;
            float sector = Mathf.Lerp(1f, ringB, s.sectorVariation);
            float foothills = Smooth((dPlay - s.foothillStart) / s.foothillRise) * Mathf.Lerp(s.foothillHeight.x, s.foothillHeight.y,
                Ridged((x - seedShift.y) / s.foothillScale, (z + seedShift.x) / s.foothillScale, 1.5f)) * Smooth((start - dPlay) / 300f + 1f);
            float rise = Smooth((dPlay - start) / s.mountainRise);
            float mountains = rise <= 0f ? 0f : rise * sector * Mathf.Lerp(s.peakHeight.x, s.peakHeight.y,
                Ridged((x + seedShift.x) / s.ridgeScale, (z + seedShift.y) / s.ridgeScale, s.ridgeSharpness));
            return near + Mathf.Max(foothills, mountains);
        }

        /// <summary>Ridged noise, 0 to 1: four octaves of folded Perlin, sharpened.</summary>
        private static float Ridged(float x, float z, float sharp)
        {
            float sum = 0f, amp = 1f, norm = 0f, f = 1f;
            for (int o = 0; o < 4; o++)
            {
                float n = 1f - Mathf.Abs(Mathf.PerlinNoise(x * f + o * 17.3f, z * f + o * 9.1f) * 2f - 1f);
                sum += Mathf.Pow(n, sharp) * amp; norm += amp;
                amp *= 0.5f; f *= 2.1f;
            }
            return Mathf.Clamp01(sum / norm);
        }

        private static void Paint(BackdropSettings s, TerrainData td, float g, float bottom)
        {
            td.terrainLayers = Layers(s);
            int res = 512;
            td.alphamapResolution = res;
            var a = new float[res, res, 3];
            for (int iz = 0; iz < res; iz++)
                for (int ix = 0; ix < res; ix++)
                {
                    float nx = ix / (res - 1f), nz = iz / (res - 1f);
                    float above = td.GetInterpolatedHeight(nx, nz) + bottom - g;
                    float slope = td.GetSteepness(nx, nz);
                    float stone = Mathf.Max(Smooth((above - s.stoneAbove) / 200f), Smooth((slope - s.stoneSlope) / 8f));
                    float earth = (1f - stone) * Smooth((slope - s.earthSlope) / 8f);
                    a[iz, ix, 0] = Mathf.Max(0f, 1f - stone - earth); a[iz, ix, 1] = earth; a[iz, ix, 2] = stone;
                }
            td.SetAlphamaps(0, 0, a);
        }

        private static TerrainLayer[] Layers(BackdropSettings s)
        {
            if (s.layers != null && s.layers.Length >= 3 && s.layers[0] != null && s.layers[1] != null && s.layers[2] != null) return s.layers;
            string[] from = { GrassLayer, EarthLayer, StoneLayer }, names = { "Backdrop_Grass", "Backdrop_Earth", "Backdrop_Stone" };
            var made = new TerrainLayer[3];
            for (int i = 0; i < 3; i++)
            {
                string path = $"{TerrainFolder}/{names[i]}.terrainlayer";
                var l = AssetDatabase.LoadAssetAtPath<TerrainLayer>(path);
                if (l == null) { l = new TerrainLayer(); AssetDatabase.CreateAsset(l, path); }
                var pack = AssetDatabase.LoadAssetAtPath<TerrainLayer>(from[i]);
                if (pack != null) { l.diffuseTexture = pack.diffuseTexture; l.normalMapTexture = pack.normalMapTexture; l.diffuseRemapMin = pack.diffuseRemapMin; l.diffuseRemapMax = pack.diffuseRemapMax; }
                else Debug.LogWarning($"{Tag} no pack layer at {from[i]}: {path} stays plain.");
                l.tileSize = new Vector2(s.textureTile, s.textureTile);
                EditorUtility.SetDirty(l);
                made[i] = l;
            }
            s.layers = made;
            EditorUtility.SetDirty(s);
            AssetDatabase.SaveAssetIfDirty(s);
            return made;
        }

        private static TerrainData Data(BackdropSettings s)
        {
            if (s.ground != null) return s.ground;
            Directory.CreateDirectory(TerrainFolder);
            string path = TerrainFolder + "/MountainBackdrop.asset";
            var td = AssetDatabase.LoadAssetAtPath<TerrainData>(path);
            if (td == null) { td = new TerrainData(); AssetDatabase.CreateAsset(td, path); }
            s.ground = td;
            EditorUtility.SetDirty(s);
            AssetDatabase.SaveAssetIfDirty(s);
            return td;
        }

        private static BackdropSettings Settings()
        {
            var s = AssetDatabase.LoadAssetAtPath<BackdropSettings>(BackdropSettings.AssetPath);
            if (s != null) return s;
            Directory.CreateDirectory(Path.GetDirectoryName(BackdropSettings.AssetPath));
            s = ScriptableObject.CreateInstance<BackdropSettings>();
            AssetDatabase.CreateAsset(s, BackdropSettings.AssetPath);
            return s;
        }

        /// <summary>The scene's terrain that wears <paramref name="data"/>; null if none does.</summary>
        internal static Terrain Wearing(Scene scene, TerrainData data)
        {
            if (data == null) return null;
            foreach (GameObject root in scene.GetRootGameObjects())
                foreach (Terrain t in root.GetComponentsInChildren<Terrain>(true))
                    if (t.terrainData == data) return t;
            return null;
        }

        /// <summary>The house's footprint: every renderer under the house root but the outside.</summary>
        private static Rect HouseRect(Scene scene, Transform outside)
        {
            Transform house = Objectives.Resolve(scene, HouseRoot);
            bool any = false;
            Bounds all = default;
            if (house != null)
                foreach (Renderer r in house.GetComponentsInChildren<Renderer>(false))
                {
                    if (r is ParticleSystemRenderer || r.transform.IsChildOf(outside)) continue;
                    if (!any) { all = r.bounds; any = true; } else all.Encapsulate(r.bounds);
                }
            return any ? Rect.MinMaxRect(all.min.x, all.min.z, all.max.x, all.max.z) : new Rect();
        }

        private static Rect Union(Rect a, Rect b) => b.width <= 0f ? a : Rect.MinMaxRect(Mathf.Min(a.xMin, b.xMin), Mathf.Min(a.yMin, b.yMin), Mathf.Max(a.xMax, b.xMax), Mathf.Max(a.yMax, b.yMax));
        private static Rect Grow(Rect r, float by) => Rect.MinMaxRect(r.xMin - by, r.yMin - by, r.xMax + by, r.yMax + by);

        private static float Distance(Rect r, Vector2 p)
        {
            float dx = Mathf.Max(Mathf.Max(r.xMin - p.x, p.x - r.xMax), 0f), dz = Mathf.Max(Mathf.Max(r.yMin - p.y, p.y - r.yMax), 0f);   // no params array per sample
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        private static float Smooth(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }
    }
}
#endif
