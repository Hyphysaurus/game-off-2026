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
using Object = UnityEngine.Object;
using Random = System.Random;

namespace ShiftJam
{
    /// <summary>
    /// The Gaia backyard (D-0275), landed into Greybox: Environment/Zones/R0_Outside/Backyard (Gaia), made again from nothing
    /// on each run. Menu: Shift Jam / House / Land Gaia Backyard (open scene, not saved: Ctrl+S keeps it); batch:
    /// <see cref="Batch"/> opens Greybox, lands, checks, renders stills to Logs/gaia-yard and saves.
    /// - The Gaia terrain under Gaia Terrains gets our own TerrainData (Art/Garden/Terrain/GaiaBackyard.asset): a flat lawn at
    ///   Ground Y meeting the living room, a pond bowl, berms and hills past the fence; ground layers copied from the Toon
    ///   Fantasy Nature layers at our tiling (the pack's assets untouched).
    /// - Areas: a small pond (water, reeds, lilies, rocks, a log), a picnic area (table, umbrella, benches, blanket, grill), a
    ///   clothesline (two poles, a rope, hanging cloths); a stone path from the landing to the open gate in the back fence;
    ///   trees, bushes, grass and flowers kept out of the areas. SICS pieces wear URP Lit copies of their materials (the
    ///   packs' toon shaders draw some invisible in this renderer), made in Art/Garden/Materials.
    /// - Gameplay, copied from the 25 Nov yard (Assets/_Recovery/0 (4).unity) so their links survive: the window opening
    ///   (rewired to PlayroomWindow/Window), the sill checkpoint that opens it, the step, ramp and spare paper plane, the
    ///   landing / pond / fence checkpoints, the Goal and its balloons past the gate, the garden arrival card.
    /// - Invisible seals keep both sizes in the yard (the kid jumps 70); the gate's pen ends at the Goal.
    /// - ObjectiveSet: the steps/star that pointed into the old yard point here; the garden arrival box covers this yard.
    /// - Gaia Player (its FlyCam) is switched off: the game brings its own camera.
    /// </summary>
    public static class GaiaYardBuilder
    {
        private const string Tag = "[GaiaYard]";
        public const string RootName = "Backyard (Gaia)";
        private const string ScenePath = "Assets/_Game/Scenes/Greybox.unity";
        private const string OldScene = "Assets/_Recovery/0 (4).unity";
        private const string OldYard = "Room/Course/R6_Window/Backyard (D-0239)";
        private const string OutsidePath = "Environment/Zones/R0_Outside";
        private const string WindowPath = "Environment/Zones/R3_Playroom/PlayroomWindow/Window";
        private const string TerrainPath = "Assets/_Game/Art/Garden/Terrain";
        private const string MaterialFolder = "Assets/_Game/Art/Garden/Materials";
        private const string PondMaterial = MaterialFolder + "/Garden_Pond.mat";
        private const string Lit = "Universal Render Pipeline/Lit";
        private static readonly string[] KeepFromOld = { "Window", "Window Step", "Window Ramp", "Glider_Sill", "CP_sill", "CP_landing", "CP_pond", "CP_fence", "Goal", "GoalBalloons", "Arrival garden" };

        private static StringBuilder _log;
        private static GaiaYardSettings _s;
        private static Random _rng;
        private static Transform _root;
        private static Terrain _terrain;
        private static readonly Dictionary<Material, Material> Swaps = new Dictionary<Material, Material>();
        private static readonly List<(Vector2 c, float r)> Keepouts = new List<(Vector2, float)>();

        [MenuItem("Shift Jam/House/Land Gaia Backyard (D-0275)")]
        public static void LandMenu() => Debug.Log(Land(SceneManager.GetActiveScene()));

        /// <summary>Batch: open Greybox, land, check, stills, save.</summary>
        public static void Batch()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            string report = Land(scene);
            AssetDatabase.SaveAssets();
            report += Check(scene);
            Directory.CreateDirectory("Logs/gaia-yard");
            Stills(scene);
            bool saved = !report.Contains(Tag + " NOT") && EditorSceneManager.SaveScene(scene);
            report += $"\nSAVED {saved}\n";
            File.WriteAllText("Logs/gaia-yard/land.txt", report);
            Debug.Log(report);
        }

        public static string Land(Scene scene)
        {
            _log = new StringBuilder();
            Swaps.Clear(); Keepouts.Clear();
            _s = Settings();
            _rng = new Random(_s.seed);
            Transform outside = ShiftJam.Objectives.Resolve(scene, OutsidePath);
            if (outside == null) return $"{Tag} NOT landed: no {OutsidePath} in {scene.path}.";
            _terrain = YardTerrain(scene, outside);

            Transform old = outside.Find(RootName);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            _root = new GameObject(RootName).transform;
            _root.SetParent(outside, false);

            Ground();
            Keepouts.Add((_s.landing, 60f));
            Keepouts.Add((_s.pond, _s.pondRadius + 22f));
            Keepouts.Add((_s.picnic, 70f));
            Vector2 cm = (_s.clothesFrom + _s.clothesTo) * 0.5f;
            Keepouts.Add((cm, Vector2.Distance(_s.clothesFrom, _s.clothesTo) * 0.5f + 25f));
            Keepouts.Add((new Vector2(GateX, _s.yardZ.y), _s.gateWidth));

            Pond();
            Picnic();
            Clothesline();
            Path();
            Fence();
            Greenery();
            Gameplay(scene);
            PointObjectives(scene);
            GaiaPlayerOff(scene);
            EditorSceneManager.MarkSceneDirty(scene);
            return _log.ToString();
        }

        // ---------------------------------------------------------------- ground

        private static float GateX => (_s.yardX.x + _s.yardX.y) * 0.5f;

        /// <summary>The yard's own terrain (D-0277: found by the terrain data it wears, never as "the first terrain"): the one
        /// wearing Settings > Ground; before that was recorded, the one wearing the yard's data file; with neither, a new
        /// terrain under the outside zone.</summary>
        private static Terrain YardTerrain(Scene scene, Transform outside)
        {
            string path = TerrainPath + "/GaiaBackyard.asset";
            TerrainData data = _s.ground != null ? _s.ground : AssetDatabase.LoadAssetAtPath<TerrainData>(path);
            Terrain found = BackdropBuilder.Wearing(scene, data);
            if (found != null) return found;
            Directory.CreateDirectory(TerrainPath);
            if (data == null) { data = new TerrainData(); AssetDatabase.CreateAsset(data, path); }
            GameObject go = Terrain.CreateTerrainGameObject(data);
            go.name = "Yard Ground (D-0275)";
            SceneManager.MoveGameObjectToScene(go, scene);
            go.transform.SetParent(outside, true);
            _log.AppendLine($"{Tag} GROUND: made the yard's own terrain under {OutsidePath}.");
            return go.GetComponent<Terrain>();
        }

        private static void Ground()
        {
            Directory.CreateDirectory(TerrainPath);
            string path = TerrainPath + "/GaiaBackyard.asset";
            var td = AssetDatabase.LoadAssetAtPath<TerrainData>(path);
            if (td == null) { td = new TerrainData(); AssetDatabase.CreateAsset(td, path); }
            float x0 = _s.yardX.x - _s.margin, x1 = _s.yardX.y + _s.margin;
            float z0 = _s.yardZ.x - 20f, z1 = _s.yardZ.y + _s.margin;
            float bottom = _s.groundY - _s.pondDepth - 30f, span = _s.hillHeight + _s.pondDepth + 60f;
            int res = _s.heightmapResolution;
            td.heightmapResolution = res;
            td.size = new Vector3(x1 - x0, span, z1 - z0);
            var h = new float[res, res];
            for (int iz = 0; iz < res; iz++)
                for (int ix = 0; ix < res; ix++)
                {
                    float x = Mathf.Lerp(x0, x1, ix / (res - 1f)), z = Mathf.Lerp(z0, z1, iz / (res - 1f));
                    h[iz, ix] = (HeightAt(x, z) - bottom) / span;
                }
            td.SetHeights(0, 0, h);
            Layers(td, x0, z0, x1, z1);
            EditorUtility.SetDirty(td);
            AssetDatabase.SaveAssetIfDirty(td);
            if (_s.ground != td) { _s.ground = td; EditorUtility.SetDirty(_s); }   // the yard terrain is found by this from now on

            string was = _terrain.terrainData != null ? AssetDatabase.GetAssetPath(_terrain.terrainData) : "none";
            _terrain.terrainData = td;
            var col = _terrain.GetComponent<TerrainCollider>();
            if (col != null) col.terrainData = td;
            _terrain.transform.position = new Vector3(x0, bottom, z0);
            _terrain.transform.rotation = Quaternion.identity;
            _terrain.drawInstanced = true;
            EditorUtility.SetDirty(_terrain);
            _log.AppendLine($"{Tag} GROUND: {_terrain.name} now wears {path} ({td.size.x:F0} x {td.size.z:F0}, x {x0:F0}..{x1:F0}, z {z0:F0}..{z1:F0}, lawn y {_s.groundY}); it wore {was} (kept on disk).");
        }

        /// <summary>The ground's height: flat lawn, a pond bowl, berm then hills past the fence, below the floor under the house.</summary>
        private static float HeightAt(float x, float z)
        {
            float g = _s.groundY;
            if (z < _s.yardZ.x) return g - 1.5f;   // under the house: hidden below the living-room floor
            float dx = Mathf.Max(_s.yardX.x - x, x - _s.yardX.y, 0f), dz = Mathf.Max(z - _s.yardZ.y, 0f);
            float outside = Mathf.Sqrt(dx * dx + dz * dz);
            bool pen = Mathf.Abs(x - GateX) < _s.gateWidth * 0.5f + 30f && z > _s.yardZ.y - 5f && z < _s.yardZ.y + 110f;
            if (outside > 0f && pen) return g;   // the gate's pen and the Goal stand on the lawn's level
            if (outside > 0f)
            {
                float berm = _s.bermHeight * Smooth(outside / 70f);
                float hills = _s.hillHeight * Smooth((outside - 60f) / (_s.margin - 60f)) * (0.55f + 0.45f * Mathf.PerlinNoise(x * 0.006f + 3.1f, z * 0.006f + 7.7f));
                return g + Mathf.Max(berm, hills);
            }
            float r = Vector2.Distance(new Vector2(x, z), _s.pond), bowl = _s.pondRadius + 10f;
            if (r < bowl) return g - _s.pondDepth * (1f - (r / bowl) * (r / bowl));
            float flat = 1f;
            foreach (var k in new[] { (_s.landing, 70f), (_s.picnic, 75f), ((_s.clothesFrom + _s.clothesTo) * 0.5f, 90f) })
                flat = Mathf.Min(flat, Smooth((Vector2.Distance(new Vector2(x, z), k.Item1) - k.Item2) / 40f));
            flat = Mathf.Min(flat, Smooth((z - _s.yardZ.x - 40f) / 40f));          // level at the living-room seam
            flat = Mathf.Min(flat, Smooth((Mathf.Abs(x - GateX) - 20f) / 30f));     // level along the path
            return g + _s.lawnBumps * flat * (Mathf.PerlinNoise(x * 0.02f, z * 0.02f) * 2f - 1f);
        }

        private static float Smooth(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }

        private static void Layers(TerrainData td, float x0, float z0, float x1, float z1)
        {
            string[] src = { "Grass_1A", "Grass_2A", "Dirt_Road_1A", "Earth_1A" };
            if (_s.layers == null || _s.layers.Length < 4 || _s.layers.Any(l => l == null))
            {
                var made = new TerrainLayer[4];
                for (int i = 0; i < 4; i++)
                {
                    var pack = AssetDatabase.LoadAssetAtPath<TerrainLayer>($"Assets/Toon Fantasy Nature/Terrain/Layer_TFF_Terrain_{src[i]}_D.terrainlayer");
                    string p = $"{TerrainPath}/Yard_{src[i]}.terrainlayer";
                    var l = AssetDatabase.LoadAssetAtPath<TerrainLayer>(p);
                    if (l == null) { l = new TerrainLayer(); AssetDatabase.CreateAsset(l, p); }
                    if (pack != null) { l.diffuseTexture = pack.diffuseTexture; l.normalMapTexture = pack.normalMapTexture; l.diffuseRemapMax = pack.diffuseRemapMax; l.diffuseRemapMin = pack.diffuseRemapMin; }
                    else _log.AppendLine($"{Tag} LAYERS: no pack layer {src[i]}: {p} stays plain.");
                    l.tileSize = new Vector2(_s.textureTile, _s.textureTile);
                    EditorUtility.SetDirty(l);
                    made[i] = l;
                }
                _s.layers = made;
                EditorUtility.SetDirty(_s);
            }
            td.terrainLayers = _s.layers;
            int res = 512;
            td.alphamapResolution = res;
            var a = new float[res, res, 4];
            Vector2 cm = (_s.clothesFrom + _s.clothesTo) * 0.5f;
            for (int iz = 0; iz < res; iz++)
                for (int ix = 0; ix < res; ix++)
                {
                    float x = Mathf.Lerp(x0, x1, ix / (res - 1f)), z = Mathf.Lerp(z0, z1, iz / (res - 1f));
                    var p = new Vector2(x, z);
                    float r = Vector2.Distance(p, _s.pond);
                    float bank = 1f - Smooth((r - _s.pondRadius - 4f) / 14f);
                    float path = 1f - Smooth((Mathf.Abs(x - GateX) - 12f) / 10f);
                    if (z < _s.landing.y - 10f || z > _s.yardZ.y + 30f) path = 0f;
                    path = Mathf.Max(path, 1f - Smooth((Vector2.Distance(p, cm) - 75f) / 10f) * 1f);
                    path *= 0.85f;
                    float vary = Smooth((Mathf.PerlinNoise(x * 0.012f + 11f, z * 0.012f + 5f) - 0.45f) * 4f) * 0.6f;
                    float w2 = Mathf.Min(path, 1f - bank), w3 = bank, rest = Mathf.Max(0f, 1f - w2 - w3);
                    a[iz, ix, 0] = rest * (1f - vary); a[iz, ix, 1] = rest * vary; a[iz, ix, 2] = w2; a[iz, ix, 3] = w3;
                }
            td.SetAlphamaps(0, 0, a);
        }

        private static float GroundAt(float x, float z) => _terrain.SampleHeight(new Vector3(x, 0f, z)) + _terrain.transform.position.y;

        // ---------------------------------------------------------------- areas

        private static void Pond()
        {
            var area = Group("Pond");
            var water = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            water.name = "Water";
            Object.DestroyImmediate(water.GetComponent<Collider>());
            water.transform.SetParent(area, false);
            water.transform.position = new Vector3(_s.pond.x, WaterY, _s.pond.y);
            water.transform.localScale = new Vector3(_s.pondRadius * 2f, 0.1f, _s.pondRadius * 2f);
            var mat = AssetDatabase.LoadAssetAtPath<Material>(PondMaterial);
            if (mat != null) water.GetComponent<Renderer>().sharedMaterial = mat;
            else _log.AppendLine($"{Tag} POND: no {PondMaterial}: the water is Unity's default white.");
            for (int i = 0; i < _s.reedCount; i++)
            {
                float a = (float)(_rng.NextDouble() * Math.PI * 2), r = _s.pondRadius + (float)_rng.NextDouble() * 10f - 4f;
                if (Mathf.Repeat(a, Mathf.PI * 2f) > 4.4f && Mathf.Repeat(a, Mathf.PI * 2f) < 5.4f) continue;   // an open bank toward the path
                Put(_s.reeds, area, _s.pond.x + Mathf.Cos(a) * r, _s.pond.y + Mathf.Sin(a) * r, -2f);
            }
            for (int i = 0; i < _s.lilyCount; i++)
            {
                float a = (float)(_rng.NextDouble() * Math.PI * 2), r = (float)_rng.NextDouble() * (_s.pondRadius - 12f);
                Put(_s.lilies, area, _s.pond.x + Mathf.Cos(a) * r, _s.pond.y + Mathf.Sin(a) * r, 0f, fixedY: WaterY + 0.15f);
            }
            for (int i = 0; i < _s.rockCount; i++)
            {
                float a = (float)(i / (double)_s.rockCount * Math.PI * 2 + _rng.NextDouble() * 0.4), r = _s.pondRadius + 6f;
                Put(_s.rocks, area, _s.pond.x + Mathf.Cos(a) * r, _s.pond.y + Mathf.Sin(a) * r, -3f);
            }
            Put(_s.pondLog, area, _s.pond.x + _s.pondRadius * 0.55f, _s.pond.y - _s.pondRadius * 0.6f, -2f, yaw: 35f);
            _log.AppendLine($"{Tag} POND: {_s.pondRadius * 2:F0} across at ({_s.pond.x}, {_s.pond.y}), {_s.pondDepth} deep at its middle; {area.childCount - 1} pieces round it.");
        }

        /// <summary>The water stands just under the bank at its rim, so the disc's edge is hidden in the bank.</summary>
        private static float WaterY { get { float bowl = _s.pondRadius + 10f, f = _s.pondRadius / bowl; return _s.groundY - _s.pondDepth * (1f - f * f) - 0.5f; } }

        private static void Picnic()
        {
            var area = Group("Picnic");
            var c = _s.picnic;
            Put(_s.picnicTable, area, c.x, c.y, 0f, yaw: 90f);
            Put(_s.umbrella, area, c.x, c.y, -1f);
            Put(_s.bench, area, c.x - 34f, c.y, 0f, yaw: 90f);
            Put(_s.bench, area, c.x + 34f, c.y, 0f, yaw: 270f);
            Put(_s.grill, area, c.x + 50f, c.y + 55f, 0f, yaw: 200f);
            var cloth = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cloth.name = "Blanket";
            Object.DestroyImmediate(cloth.GetComponent<Collider>());
            cloth.transform.SetParent(area, false);
            cloth.transform.position = new Vector3(c.x - 20f, GroundAt(c.x - 20f, c.y - 58f) + 0.25f, c.y - 58f);
            cloth.transform.rotation = Quaternion.Euler(0f, 12f, 0f);
            cloth.transform.localScale = new Vector3(60f, 0.4f, 44f);
            cloth.GetComponent<Renderer>().sharedMaterial = Plain("Garden_Blanket", _s.blanket);
            _log.AppendLine($"{Tag} PICNIC: table, umbrella, two benches, a blanket and a grill at ({c.x}, {c.y}).");
        }

        private static void Clothesline()
        {
            var area = Group("Clothesline");
            var a = Put(_s.clothesPole, area, _s.clothesFrom.x, _s.clothesFrom.y, -2f);
            var b = Put(_s.clothesPole, area, _s.clothesTo.x, _s.clothesTo.y, -2f);
            float top = Mathf.Min(Top(a), Top(b)) - 4f;
            Vector3 p0 = new Vector3(_s.clothesFrom.x, top, _s.clothesFrom.y), p1 = new Vector3(_s.clothesTo.x, top, _s.clothesTo.y);
            var rope = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            rope.name = "Rope";
            Object.DestroyImmediate(rope.GetComponent<Collider>());
            rope.transform.SetParent(area, false);
            rope.transform.position = (p0 + p1) * 0.5f;
            rope.transform.rotation = Quaternion.FromToRotation(Vector3.up, (p1 - p0).normalized);
            rope.transform.localScale = new Vector3(0.8f, Vector3.Distance(p0, p1) * 0.5f, 0.8f);
            rope.GetComponent<Renderer>().sharedMaterial = Plain("Garden_Rope", _s.rope);
            int n = _s.laundry != null ? _s.laundry.Length : 0;
            Vector3 along = (p1 - p0).normalized;
            for (int i = 0; i < n; i++)
            {
                float t = (i + 0.6f) / (n + 0.2f);
                Vector3 at = Vector3.Lerp(p0, p1, t);
                float w = Mathf.Lerp(_s.laundryWidth.x, _s.laundryWidth.y, (float)_rng.NextDouble());
                float d = Mathf.Lerp(_s.laundryDrop.x, _s.laundryDrop.y, (float)_rng.NextDouble());
                var piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
                piece.name = "Laundry " + (i + 1);
                Object.DestroyImmediate(piece.GetComponent<Collider>());
                piece.transform.SetParent(area, false);
                piece.transform.rotation = Quaternion.LookRotation(Vector3.Cross(along, Vector3.up)) * Quaternion.Euler(0f, 0f, (float)(_rng.NextDouble() * 4 - 2));
                piece.transform.localScale = new Vector3(w, d, 0.35f);
                piece.transform.position = at + Vector3.down * (d * 0.5f - 0.3f);
                piece.GetComponent<Renderer>().sharedMaterial = Plain("Garden_Laundry_" + (i + 1), _s.laundry[i]);
                for (int k = -1; k <= 1; k += 2)
                {
                    var peg = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    peg.name = "Peg";
                    Object.DestroyImmediate(peg.GetComponent<Collider>());
                    peg.transform.SetParent(piece.transform.parent, false);
                    peg.transform.rotation = piece.transform.rotation;
                    peg.transform.localScale = new Vector3(0.9f, 3.2f, 1.1f);
                    peg.transform.position = at + along * (k * (w * 0.5f - 2f)) + Vector3.down * 0.6f;
                    peg.GetComponent<Renderer>().sharedMaterial = Plain("Garden_Peg", new Color(0.72f, 0.55f, 0.36f));
                }
            }
            _log.AppendLine($"{Tag} CLOTHESLINE: poles at ({_s.clothesFrom.x}, {_s.clothesFrom.y}) and ({_s.clothesTo.x}, {_s.clothesTo.y}), rope at y {top:F1}, {n} pieces of laundry pegged on.");
        }

        private static void Path()
        {
            var area = Group("Path");
            int n = 0;
            for (float z = _s.landing.y + 30f; z < _s.yardZ.y - 10f; z += 28f, n++)
                Put(_s.stones, area, GateX + (float)(_rng.NextDouble() * 6 - 3), z, -0.6f, yaw: (float)_rng.NextDouble() * 360f, width: 22f);
            _log.AppendLine($"{Tag} PATH: {n} stepping stones from the landing to the gate.");
        }

        private static void Fence()
        {
            var area = Group("Fence");
            float zb = _s.yardZ.y, half = _s.gateWidth * 0.5f;
            int n = 0;
            n += Line(area, new Vector2(_s.yardX.x, _s.yardZ.x), new Vector2(_s.yardX.x, zb));
            n += Line(area, new Vector2(_s.yardX.y, _s.yardZ.x), new Vector2(_s.yardX.y, zb));
            n += Line(area, new Vector2(_s.yardX.x, zb), new Vector2(GateX - half, zb));
            n += Line(area, new Vector2(GateX + half, zb), new Vector2(_s.yardX.y, zb));
            Put(_s.fencePost, area, GateX - half, zb, -1f);
            Put(_s.fencePost, area, GateX + half, zb, -1f);
            // invisible seals: the fence is shorter than the kid's jump
            var seals = new GameObject("Seals").transform;
            seals.SetParent(_root, false);
            float h = 400f, y = _s.groundY + h * 0.5f - 20f, pen = 90f;
            Seal(seals, "W", new Vector3(_s.yardX.x - 8f, y, (_s.yardZ.x + zb) * 0.5f), new Vector3(6f, h, zb - _s.yardZ.x + 20f));
            Seal(seals, "E", new Vector3(_s.yardX.y + 8f, y, (_s.yardZ.x + zb) * 0.5f), new Vector3(6f, h, zb - _s.yardZ.x + 20f));
            float lw = GateX - half - _s.yardX.x, rw = _s.yardX.y - GateX - half;
            Seal(seals, "Back W", new Vector3(_s.yardX.x + lw * 0.5f, y, zb + 6f), new Vector3(lw + 20f, h, 6f));
            Seal(seals, "Back E", new Vector3(GateX + half + rw * 0.5f, y, zb + 6f), new Vector3(rw + 20f, h, 6f));
            Seal(seals, "Pen W", new Vector3(GateX - half - 4f, y, zb + pen * 0.5f), new Vector3(6f, h, pen));
            Seal(seals, "Pen E", new Vector3(GateX + half + 4f, y, zb + pen * 0.5f), new Vector3(6f, h, pen));
            Seal(seals, "Pen End", new Vector3(GateX, y, zb + pen), new Vector3(_s.gateWidth + 14f, h, 6f));
            _log.AppendLine($"{Tag} FENCE: {n} panels round the yard, the gate {_s.gateWidth} wide in the back at x {GateX}; seals {h} high behind the fence and round the gate's pen.");
        }

        private static int Line(Transform parent, Vector2 a, Vector2 b)
        {
            var pf = Pick(_s.fence);
            if (pf == null) { _log.AppendLine($"{Tag} FENCE: no fence prefab."); return 0; }
            var probe = Spawn(pf, parent);
            Scale(probe, _s.fence);
            Bounds bb = BoundsOf(probe);
            bool alongX = bb.size.x >= bb.size.z;
            float len = Mathf.Max(alongX ? bb.size.x : bb.size.z, 5f);
            Object.DestroyImmediate(probe);
            float total = Vector2.Distance(a, b);
            int count = Mathf.Max(1, Mathf.CeilToInt(total / len));
            float stretch = total / (count * len);   // a little short of 1: panels squeezed to fit, none past the end
            float step = total / count;
            Vector2 dir = (b - a).normalized;
            float yaw = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg + (alongX ? -90f : 0f);
            for (int i = 0; i < count; i++)
            {
                Vector2 c = a + dir * (step * (i + 0.5f));
                var g = Spawn(pf, parent);
                Scale(g, _s.fence);
                Vector3 ls = g.transform.localScale;
                if (alongX) ls.x *= stretch; else ls.z *= stretch;
                g.transform.localScale = ls;
                g.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                Seat(g, c.x, c.y, -1f);
            }
            return count;
        }

        private static void Seal(Transform parent, string name, Vector3 centre, Vector3 size)
        {
            var g = new GameObject("Seal " + name);
            g.transform.SetParent(parent, false);
            g.transform.position = centre;
            g.AddComponent<BoxCollider>().size = size;
        }

        private static void Greenery()
        {
            var area = Group("Greenery");
            int trees = 0, bushes = 0, grass = 0, flowers = 0;
            // trees: past the fence on the sides and back, a couple inside the back corners for shade
            for (int i = 0; i < _s.treeCount; i++)
            {
                float t = i / (float)_s.treeCount;
                Vector2 p;
                if (t < 0.3f) p = new Vector2(_s.yardX.x - 50f - (float)_rng.NextDouble() * 60f, Mathf.Lerp(_s.yardZ.x + 80f, _s.yardZ.y + 60f, t / 0.3f));
                else if (t < 0.6f) p = new Vector2(_s.yardX.y + 50f + (float)_rng.NextDouble() * 60f, Mathf.Lerp(_s.yardZ.x + 80f, _s.yardZ.y + 60f, (t - 0.3f) / 0.3f));
                else p = new Vector2(Mathf.Lerp(_s.yardX.x - 60f, _s.yardX.y + 60f, (t - 0.6f) / 0.4f), _s.yardZ.y + 60f + (float)_rng.NextDouble() * 90f);
                if (Mathf.Abs(p.x - GateX) < _s.gateWidth && p.y > _s.yardZ.y) p.x += _s.gateWidth * 1.6f * Mathf.Sign(p.x - GateX + 0.01f);
                if (Put(_s.trees, area, p.x, p.y, -3f, yaw: (float)_rng.NextDouble() * 360f) != null) trees++;
            }
            if (Put(_s.trees, area, _s.yardX.x + 40f, _s.yardZ.y - 40f, -3f, yaw: 40f) != null) trees++;
            // bushes along the fence inside
            for (int i = 0; i < _s.bushCount; i++)
            {
                Vector2 p = RandomEdge(18f);
                if (Free(p, 0f)) { Put(_s.bushes, area, p.x, p.y, -2f, yaw: (float)_rng.NextDouble() * 360f); bushes++; }
            }
            for (int i = 0; i < _s.grassCount; i++)
            {
                Vector2 p = RandomInside();
                if (Free(p, 0f) && Mathf.Abs(p.x - GateX) > 22f) { Put(_s.grass, area, p.x, p.y, -0.5f, yaw: (float)_rng.NextDouble() * 360f); grass++; }
            }
            for (int i = 0; i < _s.flowerCount; i++)
            {
                Vector2 p = _rng.NextDouble() < 0.6 ? RandomEdge(30f) : RandomInside();
                if (Free(p, 0f) && Mathf.Abs(p.x - GateX) > 22f) { Put(_s.flowers, area, p.x, p.y, -0.5f, yaw: (float)_rng.NextDouble() * 360f); flowers++; }
            }
            _log.AppendLine($"{Tag} GREENERY: {trees} trees (past the fence, one in the back corner), {bushes} bushes along the fence, {grass} grass tufts, {flowers} flower patches; none in the areas or on the path.");
        }

        private static Vector2 RandomInside() => new Vector2(Mathf.Lerp(_s.yardX.x + 10f, _s.yardX.y - 10f, (float)_rng.NextDouble()), Mathf.Lerp(_s.yardZ.x + 30f, _s.yardZ.y - 10f, (float)_rng.NextDouble()));

        private static Vector2 RandomEdge(float inset)
        {
            int side = _rng.Next(3);
            float t = (float)_rng.NextDouble();
            if (side == 0) return new Vector2(_s.yardX.x + inset, Mathf.Lerp(_s.yardZ.x + 60f, _s.yardZ.y - inset, t));
            if (side == 1) return new Vector2(_s.yardX.y - inset, Mathf.Lerp(_s.yardZ.x + 60f, _s.yardZ.y - inset, t));
            return new Vector2(Mathf.Lerp(_s.yardX.x + inset, _s.yardX.y - inset, t), _s.yardZ.y - inset);
        }

        private static bool Free(Vector2 p, float pad) => Keepouts.All(k => Vector2.Distance(p, k.c) > k.r + pad);

        // ---------------------------------------------------------------- gameplay

        private static void Gameplay(Scene scene)
        {
            Scene old = EditorSceneManager.OpenScene(OldScene, OpenSceneMode.Additive);
            try
            {
                Transform src = ShiftJam.Objectives.Resolve(old, OldYard);
                if (src == null) { _log.AppendLine($"{Tag} GAMEPLAY: NOT copied: no {OldYard} in {OldScene}."); return; }
                // one copy of the whole old yard keeps the links between its parts (the sill's checkpoint opens the window)
                var copy = Object.Instantiate(src.gameObject);
                SceneManager.MoveGameObjectToScene(copy, scene);
                var keep = new GameObject("Gameplay").transform;
                keep.SetParent(_root, false);
                foreach (string n in KeepFromOld)
                {
                    Transform t = copy.transform.Find(n);
                    if (t == null) { _log.AppendLine($"{Tag} GAMEPLAY: the old yard has no {n}."); continue; }
                    t.SetParent(keep, true);
                }
                Object.DestroyImmediate(copy);
                Move(keep, "CP_landing", _s.landing.x, _s.landing.y);
                Move(keep, "CP_pond", _s.pond.x + _s.pondRadius + 30f, _s.pond.y - 30f);
                Move(keep, "CP_fence", GateX, _s.yardZ.y - 70f);
                Move(keep, "Goal", GateX, _s.yardZ.y + 45f);
                Move(keep, "GoalBalloons", GateX, _s.yardZ.y + 45f);
                var arrival = keep.Find("Arrival garden");
                if (arrival != null)
                {
                    float cz = (_s.yardZ.x + _s.yardZ.y) * 0.5f;
                    arrival.position = new Vector3(GateX, _s.groundY + 80f, cz);
                    var box = arrival.GetComponent<BoxCollider>();
                    if (box != null) { box.center = Vector3.zero; box.size = new Vector3(_s.yardX.y - _s.yardX.x, 160f, _s.yardZ.y - _s.yardZ.x); }
                }
                RewireWindow(scene, keep);
                _log.AppendLine($"{Tag} GAMEPLAY: copied from {OldScene}: {string.Join(", ", KeepFromOld.Where(n => keep.Find(n) != null))}; the window, step, ramp, spare plane and sill checkpoint stay where they were (the window has not moved); the others stand on the new lawn.");
            }
            finally { EditorSceneManager.CloseScene(old, true); }
        }

        private static void Move(Transform parent, string name, float x, float z)
        {
            Transform t = parent.Find(name);
            if (t == null) return;
            float lift = t.position.y - OldGround(t);
            t.position = new Vector3(x, GroundAt(x, z) + lift, z);
        }

        // The old yard's lawn was at y 0: each piece keeps its height above it.
        private static float OldGround(Transform t) => 0f;

        private static void RewireWindow(Scene scene, Transform keep)
        {
            Transform w = keep.Find("Window");
            var opening = w != null ? w.GetComponent<WindowOpening>() : null;
            Transform win = ShiftJam.Objectives.Resolve(scene, WindowPath);
            if (opening == null || win == null) { _log.AppendLine($"{Tag} WINDOW: NOT rewired (opening {opening != null}, {WindowPath} {win != null})."); return; }
            Renderer r = win.GetComponentsInChildren<Renderer>(true).FirstOrDefault(x => x.sharedMaterials.Length >= 2) ?? win.GetComponentInChildren<Renderer>(true);
            Collider c = r != null ? r.GetComponent<Collider>() : null;
            if (c == null) c = win.GetComponentInChildren<Collider>(true);
            var so = new SerializedObject(opening);
            so.FindProperty("window").objectReferenceValue = r;
            so.FindProperty("closedCollider").objectReferenceValue = c;
            so.ApplyModifiedPropertiesWithoutUndo();
            string mats = r != null ? string.Join(" | ", r.sharedMaterials.Select(m => m != null ? m.name : "none")) : "none";
            _log.AppendLine($"{Tag} WINDOW: the opening now fades {(r != null ? r.name : "NOTHING")} (materials: {mats}; glass slot {so.FindProperty("glassSlot").intValue}) and switches off {(c != null ? c.name + "'s " + c.GetType().Name : "NO collider")}.");
        }

        private static void PointObjectives(Scene scene)
        {
            var set = AssetDatabase.LoadAssetAtPath<ObjectiveSet>("Assets/_Game/Resources/ObjectiveSet.asset");
            if (set == null) { _log.AppendLine($"{Tag} OBJECTIVES: no ObjectiveSet."); return; }
            string here = OutsidePath + "/" + RootName + "/Gameplay/";
            int n = 0;
            string Fix(string p)
            {
                if (string.IsNullOrEmpty(p) || !p.StartsWith(OldYard + "/")) return p;
                string leaf = p.Substring(OldYard.Length + 1);
                n++;
                return leaf.StartsWith("Boundaries/") ? here + "Goal" : here + leaf;
            }
            foreach (var s in set.steps)
            {
                s.target = Fix(s.target);
                foreach (var r in s.doneWhen) for (int i = 0; i < r.objects.Length; i++) r.objects[i] = Fix(r.objects[i]);
            }
            foreach (var s in set.stars) foreach (var r in s.doneWhen) for (int i = 0; i < r.objects.Length; i++) r.objects[i] = Fix(r.objects[i]);
            var so = new SerializedObject(set);
            var arrivals = so.FindProperty("arrivals");
            for (int i = 0; arrivals != null && i < arrivals.arraySize; i++)
            {
                var a = arrivals.GetArrayElementAtIndex(i);
                if (a.FindPropertyRelative("id").stringValue != "garden") continue;
                a.FindPropertyRelative("centre").vector3Value = new Vector3(GateX, _s.groundY + 80f, (_s.yardZ.x + _s.yardZ.y) * 0.5f);
                a.FindPropertyRelative("size").vector3Value = new Vector3(_s.yardX.y - _s.yardX.x, 160f, _s.yardZ.y - _s.yardZ.x);
                var line = a.FindPropertyRelative("line");
                if (line.stringValue == "Find a way through the back wall") line.stringValue = "Find the gate in the back fence";
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssetIfDirty(set);
            _log.AppendLine($"{Tag} OBJECTIVES: {n} paths moved from the old yard to {here}; the garden's arrival box covers this yard.");
        }

        private static void GaiaPlayerOff(Scene scene)
        {
            foreach (var root in scene.GetRootGameObjects())
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                    if (t.name == "Gaia Player" && t.gameObject.activeSelf)
                    {
                        t.gameObject.SetActive(false);
                        _log.AppendLine($"{Tag} CAMERA: {t.name} (its FlyCam) switched off; switch it on to fly round in the editor.");
                    }
        }

        // ---------------------------------------------------------------- checks + stills

        private static string Check(Scene scene)
        {
            var b = new StringBuilder("\nCHECKS\n");
            var set = AssetDatabase.LoadAssetAtPath<ObjectiveSet>("Assets/_Game/Resources/ObjectiveSet.asset");
            int ok = 0, bad = 0;
            void CheckPath(string where, string scn, string p)
            {
                if (string.IsNullOrEmpty(p) || (!string.IsNullOrEmpty(scn) && scn != ObjectiveSet.House)) return;
                if (ShiftJam.Objectives.Resolve(scene, p) != null) ok++; else { bad++; b.AppendLine($" MISS {where}: {p}"); }
            }
            foreach (var s in set.steps) { CheckPath($"step {s.id} target", "", s.target); foreach (var r in s.doneWhen) foreach (var o in r.objects) CheckPath($"step {s.id}", r.scene, o); }
            foreach (var s in set.stars) foreach (var r in s.doneWhen) foreach (var o in r.objects) CheckPath($"star {s.id}", r.scene, o);
            b.AppendLine($" OBJECTIVE PATHS ok={ok} missing={bad}");
            Physics.SyncTransforms();
            foreach (var p in new (string n, Vector2 at)[] { ("landing", _s.landing), ("picnic", _s.picnic + new Vector2(0, -58)), ("pond middle", _s.pond), ("clothesline", (_s.clothesFrom + _s.clothesTo) * 0.5f), ("gate", new Vector2(GateX, _s.yardZ.y)), ("goal", new Vector2(GateX, _s.yardZ.y + 45f)), ("living-room seam", new Vector2(GateX, _s.yardZ.x + 5f)) })
            {
                bool hit = Physics.Raycast(new Vector3(p.at.x, _s.groundY + 600f, p.at.y), Vector3.down, out RaycastHit h, 2000f, ~0, QueryTriggerInteraction.Ignore);
                b.AppendLine($" GROUND {p.n} ({p.at.x:F0},{p.at.y:F0}): terrain y {GroundAt(p.at.x, p.at.y):F1}; first hit from above {(hit ? h.collider.name + " at y " + h.point.y.ToString("F1") : "nothing")}");
            }
            var house = new Bounds();
            bool any = false;
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (r.gameObject.scene != scene || r is ParticleSystemRenderer) continue;
                string path = Full(r.transform);
                if (!path.StartsWith("Environment/Zones/") || path.StartsWith(OutsidePath)) continue;
                if (!any) { house = r.bounds; any = true; } else house.Encapsulate(r.bounds);
            }
            float worst = float.MinValue;
            for (float x = Mathf.Max(house.min.x, _terrain.transform.position.x); x <= house.max.x; x += 10f)
                for (float z = Mathf.Max(house.min.z, _terrain.transform.position.z); z <= Mathf.Min(house.max.z, _s.yardZ.x); z += 10f)
                    worst = Mathf.Max(worst, GroundAt(x, z));
            b.AppendLine($" HOUSE bounds {house.min:F0}..{house.max:F0}; highest terrain under its part south of the seam: y {worst:F1} (lawn {_s.groundY})");
            var op = Object.FindObjectsByType<WindowOpening>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(w => w.gameObject.scene == scene).ToArray();
            b.AppendLine($" WINDOW OPENINGS in scene: {op.Length}");
            int cams = Object.FindObjectsByType<Camera>(FindObjectsSortMode.None).Count(c => c.gameObject.scene == scene && c.enabled);
            b.AppendLine($" ACTIVE CAMERAS in scene: {cams}");
            int pink = 0;
            foreach (var r in _root.GetComponentsInChildren<Renderer>(true))
                foreach (var m in r.sharedMaterials) if (m == null || m.shader == null || m.shader.name.StartsWith("Hidden/InternalErrorShader")) pink++;
            b.AppendLine($" BROKEN MATERIALS in the yard: {pink}");
            return b.ToString();
        }

        private static void Stills(Scene scene)
        {
            float cz = (_s.yardZ.x + _s.yardZ.y) * 0.5f, g = _s.groundY;
            Shot("01_top", new Vector3(GateX, g + 420f, cz), Quaternion.Euler(90f, 0f, 0f), 300f);
            Shot("02_from_window", new Vector3(480f, 62f, 0f), Quaternion.LookRotation(new Vector3(480f, g, 330f) - new Vector3(480f, 62f, 0f)), 0f);
            Shot("03_kid_eye_landing", new Vector3(_s.landing.x, g + 60f, _s.landing.y - 60f), Quaternion.LookRotation(new Vector3(GateX, g + 30f, _s.yardZ.y) - new Vector3(_s.landing.x, g + 60f, _s.landing.y - 60f)), 0f);
            Vector3 c;
            c = new Vector3(_s.picnic.x - 150f, g + 70f, _s.picnic.y - 120f);
            Shot("04_picnic", c, Quaternion.LookRotation(new Vector3(_s.picnic.x, g + 25f, _s.picnic.y) - c), 0f);
            c = new Vector3(_s.pond.x + 140f, g + 60f, _s.pond.y - 110f);
            Shot("05_pond", c, Quaternion.LookRotation(new Vector3(_s.pond.x, g, _s.pond.y) - c), 0f);
            Vector2 m = (_s.clothesFrom + _s.clothesTo) * 0.5f;
            c = new Vector3(m.x - 40f, g + 55f, m.y - 170f);
            Shot("06_clothesline", c, Quaternion.LookRotation(new Vector3(m.x, g + 55f, m.y) - c), 0f);
            c = new Vector3(_s.pond.x, g + 4f, _s.pond.y - 90f);
            Shot("07_toy_eye_pond", c, Quaternion.LookRotation(new Vector3(_s.pond.x, g, _s.pond.y) - c), 0f);
        }

        private static void Shot(string name, Vector3 pos, Quaternion rot, float ortho)
        {
            var go = new GameObject("ZzShot");
            var cam = go.AddComponent<Camera>();
            go.transform.SetPositionAndRotation(pos, rot);
            cam.orthographic = ortho > 0f; if (ortho > 0f) cam.orthographicSize = ortho; else cam.fieldOfView = 60f;
            cam.nearClipPlane = 0.3f; cam.farClipPlane = 5000f;
            var rt = new RenderTexture(1280, 720, 24);
            cam.targetTexture = rt; cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
            RenderTexture.active = null;
            File.WriteAllBytes($"Logs/gaia-yard/{name}.png", tex.EncodeToPNG());
            cam.targetTexture = null;
            Object.DestroyImmediate(rt); Object.DestroyImmediate(tex); Object.DestroyImmediate(go);
        }

        // ---------------------------------------------------------------- pieces

        private static Transform Group(string name)
        {
            var t = new GameObject(name).transform;
            t.SetParent(_root, false);
            return t;
        }

        private static GameObject Pick(GaiaYardSettings.Piece p) => p.prefabs == null || p.prefabs.Length == 0 ? null : p.prefabs[_rng.Next(p.prefabs.Length)];

        private static GameObject Spawn(GameObject prefab, Transform parent)
        {
            var g = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            g.transform.localScale = Vector3.one;
            return g;
        }

        private static void Scale(GameObject g, GaiaYardSettings.Piece p, float width = 0f)
        {
            Bounds b = BoundsOf(g);
            float target = Mathf.Lerp(p.height.x, p.height.y, (float)_rng.NextDouble());
            float s = width > 0f ? width / Mathf.Max(0.001f, Mathf.Max(b.size.x, b.size.z)) : target / Mathf.Max(0.001f, b.size.y);
            g.transform.localScale = Vector3.one * s;
        }

        /// <summary>A piece of a role at (x, z), scaled to its height (or width), its bottom on the ground plus sink.</summary>
        private static GameObject Put(GaiaYardSettings.Piece p, Transform parent, float x, float z, float sink, float yaw = 0f, float width = 0f, float? fixedY = null)
        {
            var pf = Pick(p);
            if (pf == null) return null;
            var g = Spawn(pf, parent);
            g.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            Scale(g, p, width);
            Seat(g, x, z, sink, fixedY);
            return g;
        }

        private static void Seat(GameObject g, float x, float z, float sink, float? fixedY = null)
        {
            Swap(g);
            g.transform.position = new Vector3(x, 0f, z);
            Bounds b = BoundsOf(g);
            float floor = fixedY ?? GroundAt(x, z);
            g.transform.position += new Vector3(x - b.center.x, floor + sink - b.min.y, z - b.center.z);
        }

        private static float Top(GameObject g) => g != null ? BoundsOf(g).max.y : _s.groundY + 90f;

        private static Bounds BoundsOf(GameObject g)
        {
            var rs = g.GetComponentsInChildren<Renderer>(true).Where(r => !(r is ParticleSystemRenderer)).ToArray();
            if (rs.Length == 0) return new Bounds(g.transform.position, Vector3.one);
            Bounds b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        // ---------------------------------------------------------------- materials

        private static void Swap(GameObject g)
        {
            Shader lit = Shader.Find(Lit);
            foreach (var r in g.GetComponentsInChildren<Renderer>(true))
            {
                if (r is ParticleSystemRenderer) continue;
                var mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = mats[i];
                    if (m == null || m.shader == lit || (m.shader != null && m.shader.name.StartsWith("Universal Render Pipeline"))) continue;
                    if (!Swaps.TryGetValue(m, out var to)) { to = LitCopy(m, lit); Swaps[m] = to; }
                    mats[i] = to; changed = true;
                }
                if (changed) r.sharedMaterials = mats;
            }
        }

        private static readonly string[] Leafy = { "Vegetation", "Grass", "Flower", "Lilly", "Lily", "Leaf", "Reed", "Fern", "Plant", "Bush", "Nettle", "Vine", "Lotus" };

        private static Material LitCopy(Material src, Shader lit)
        {
            Directory.CreateDirectory(MaterialFolder);
            string path = MaterialFolder + "/" + src.name + "_Lit.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            bool made = m == null;
            if (made) m = new Material(lit) { name = src.name + "_Lit" };
            else if (m.shader != lit) m.shader = lit;
            Texture tex = Saved(src, "_MainTex") ?? Saved(src, "_Texture") ?? Saved(src, "_BaseMap") ?? Saved(src, "_TextureSample");
            m.SetTexture("_BaseMap", tex);
            bool grassy = src.name.IndexOf("Grass", StringComparison.OrdinalIgnoreCase) >= 0;
            m.SetColor("_BaseColor", grassy ? _s.grassTint : SavedColor(src, "_Color", Color.white));
            m.SetFloat("_Smoothness", _s.swapSmoothness);
            m.SetFloat("_Metallic", 0f);
            bool leaves = Leafy.Any(w => src.name.IndexOf(w, StringComparison.OrdinalIgnoreCase) >= 0);
            if (leaves)
            {
                m.SetFloat("_AlphaClip", 1f); m.EnableKeyword("_ALPHATEST_ON"); m.SetFloat("_Cutoff", 0.5f);
                m.SetFloat("_Cull", 0f); m.renderQueue = 2450;
            }
            else { m.SetFloat("_AlphaClip", 0f); m.DisableKeyword("_ALPHATEST_ON"); m.SetFloat("_Cull", 2f); m.renderQueue = -1; }
            if (made) AssetDatabase.CreateAsset(m, path); else EditorUtility.SetDirty(m);
            if (tex == null) _log.AppendLine($"{Tag} MATERIALS: {src.name} has no saved texture: its copy is plain.");
            return m;
        }

        private static Material Plain(string name, Color c)
        {
            string path = MaterialFolder + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find(Lit)) { name = name }; AssetDatabase.CreateAsset(m, path); }
            m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", 0.1f);
            EditorUtility.SetDirty(m);
            return m;
        }

        private static Texture Saved(Material m, string name)
        {
            var list = new SerializedObject(m).FindProperty("m_SavedProperties.m_TexEnvs");
            for (int i = 0; list != null && i < list.arraySize; i++)
            {
                var pair = list.GetArrayElementAtIndex(i);
                if (pair.FindPropertyRelative("first").stringValue == name) return pair.FindPropertyRelative("second.m_Texture").objectReferenceValue as Texture;
            }
            return null;
        }

        private static Color SavedColor(Material m, string name, Color fallback)
        {
            var list = new SerializedObject(m).FindProperty("m_SavedProperties.m_Colors");
            for (int i = 0; list != null && i < list.arraySize; i++)
            {
                var pair = list.GetArrayElementAtIndex(i);
                if (pair.FindPropertyRelative("first").stringValue == name) return pair.FindPropertyRelative("second").colorValue;
            }
            return fallback;
        }

        // ---------------------------------------------------------------- settings

        private static GaiaYardSettings Settings()
        {
            var s = AssetDatabase.LoadAssetAtPath<GaiaYardSettings>(GaiaYardSettings.AssetPath);
            if (s == null) { s = ScriptableObject.CreateInstance<GaiaYardSettings>(); AssetDatabase.CreateAsset(s, GaiaYardSettings.AssetPath); }
            const string FN = "Assets/Toon Fantasy Nature/Prefabs/", SP = "Assets/Toon Suburban Pack/Prefabs/Exterior Props/";
            Fill(s.trees, FN + "Vegetation/Trees/", "TFF_Oak_Tree_01A", "TFF_Oak_Tree_01B", "TFF_Oak_Tree_01C", "TFF_Aspen_Tree_01A", "TFF_Aspen_Tree_02B", "TFF_Birch_Tree_01A", "TFF_Birch_Tree_02A");
            Fill(s.bushes, FN + "Vegetation/Plants/", "TFF_Bush_01A", "TFF_Bush_01B", "TFF_Bush_02A", "TFF_Bush_03A", "TFF_Bush_03C");
            Fill(s.grass, FN + "Vegetation/Plants/", "TFF_Grass_Patch_01A", "TFF_Grass_Patch_01B", "TFF_Grass_Patch_02A", "TFF_Grass_Patch_02B");
            Fill(s.flowers, FN + "Vegetation/Plants/", "TFF_Flower_Patch_01A", "TFF_Flower_Patch_01B", "TFF_Flower_Patch_01C", "TFF_Flower_Patch_01D", "TFF_Flower_Patch_02A");
            Fill(s.reeds, FN + "Vegetation/Plants/", "TFF_Reed_01A", "TFF_Reed_02A", "TFF_Reed_03A");
            Fill(s.lilies, FN + "Vegetation/Water Plants/", "TFF_Water_LillY_Leaf_01A", "TFF_Water_LillY_Leaf_02A", "TFF_Lotus_Flower_01A", "TFF_Lotus_Leaf_01A");
            Fill(s.rocks, SP, "TSP_Rock_Small_01A", "TSP_Rock_Small_02A", "TSP_Rock_Small_03A");
            Fill(s.pondLog, FN + "Vegetation/Trees/", "TFF_Tree_Log_01A");
            Fill(s.fence, SP, "TSP_Fence_Wood_01A");
            Fill(s.fencePost, SP, "TSP_Fence_Wood_01A_Pole");
            Fill(s.stones, SP, "TSP_Pavement_01A_Round");
            Fill(s.picnicTable, SP, "TSP_Wood_Table_01A");
            Fill(s.umbrella, SP, "TSP_Umbrella_01A");
            Fill(s.bench, SP, "TSP_Bench_01A");
            Fill(s.grill, SP, "TSP_Grill_01A");
            Fill(s.clothesPole, FN + "Structures/", "TFF_Wooden_Pole_01A");
            EditorUtility.SetDirty(s);
            AssetDatabase.SaveAssetIfDirty(s);
            return s;
        }

        private static void Fill(GaiaYardSettings.Piece p, string folder, params string[] names)
        {
            if (p.prefabs != null && p.prefabs.Length > 0 && p.prefabs.All(x => x != null)) return;
            p.prefabs = names.Select(n => AssetDatabase.LoadAssetAtPath<GameObject>(folder + n + ".prefab")).Where(x => x != null).ToArray();
            if (p.prefabs.Length < names.Length) Debug.LogWarning($"{Tag} only {p.prefabs.Length} of {names.Length} prefabs found in {folder}");
        }

        private static string Full(Transform t) => t.parent ? Full(t.parent) + "/" + t.name : t.name;
    }
}
#endif
