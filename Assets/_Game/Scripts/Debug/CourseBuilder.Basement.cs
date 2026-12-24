#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>D-0567: the basement under the living room, a rec room for the big games (floor golf, bowling, the shooting gallery) that filled the
    /// playroom and the living room. Its stairs go down beside the ones that go up; a draught on their wall side carries a toy back up. Both of the yard's terrains have a
    /// hole there, under the house where nobody sees it. Everything is under the scene's root "House Basement"; what it replaces is switched off, not deleted.</summary>
    public static partial class CourseBuilder
    {
        internal const string BasementRoot = "House Basement";
        internal static readonly Rect Basement = Rect.MinMaxRect(70f, -290f, 470f, 5.5f);
        internal const float BasementY = -272f, BasementTop = -170f, GroundY = -160f, BaseRun = 10f; internal const int BaseSteps = 12;
        internal static readonly Rect BasementWell = Rect.MinMaxRect(300f, -25.5f, 398f, 5.5f);   // the opening in the living room's floor
        internal static float BaseRise => (GroundY - BasementY) / BaseSteps;
        internal static float BaseFoot => BasementWell.xMin + (BaseSteps - 1) * BaseRun;

        internal static void BuildBasement(MiniGameLanding l)
        {
            Log.Clear(); DownMats.Load(); Transform root = l.Root, shell = Child(root, "Shell"), floors = Child(root, "Floors"), dress = Child(root, "Dressing"), lights = Child(root, "Lights");
            GameObject Solid(Transform on, string name, float x0, float x1, float y0, float y1, float z0, float z1, Material m) => x1 - x0 < 0.05f || y1 - y0 < 0.05f || z1 - z0 < 0.05f ? null : Cube(name, on, new Vector3((x0 + x1) / 2f, (y0 + y1) / 2f, (z0 + z1) / 2f), new Vector3(x1 - x0, y1 - y0, z1 - z0), m);
            Material trim = DownMats.Trim, wood = DownMats.Stair, plain = Bright(l.Paint("WingCeiling", new Color(0.95f, 0.93f, 0.88f), 0.1f), 0.13f), wall = Bright(l.Paint("BasementWall", new Color(0.27f, 0.34f, 0.5f), 0.12f), 0.16f), runner = l.Paint("DraughtRunner", new Color(0.2f, 0.45f, 0.86f), 0.15f); Material pink = Neon("NeonPink", new Color(2.4f, 0.5f, 1.4f)), cyan = Neon("NeonCyan", new Color(0.4f, 1.9f, 2.4f));
            var work = new Carpentry(Child(root, "Boards"), "Basement"); Rect b = Basement, w = BasementWell; const float Y = BasementY, T = BasementTop, G = GroundY; Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

            // ---- the living room's floor opened, and the ground under it
            Transform down = Objectives.Resolve(l.Scene, "Environment/Zones/Downstairs"); if (down == null) { l.Fail("no downstairs"); return; } int cut = 0;
            foreach (Transform tile in down.Find("Shell").Cast<Transform>().Where(t => t.name.StartsWith("Floor_")).ToList()) { bool was = tile.gameObject.activeSelf; tile.gameObject.SetActive(true); Physics.SyncTransforms(); Bounds at = B(tile.gameObject); if (at.max.x <= w.xMin + 0.01f || at.min.x >= w.xMax - 0.01f || at.max.z <= w.yMin + 0.01f || at.min.z >= w.yMax - 0.01f) { tile.gameObject.SetActive(was); continue; } CutFloor(root, tile.gameObject, w); cut++; }
            l.Check(cut >= 2, $"{cut} floor tiles opened");
            foreach (Terrain ground in Object.FindObjectsByType<Terrain>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) { float top = ground.SampleHeight(V(w.center.x, 0f, w.center.y)) + ground.transform.position.y; Rect hole = top > T ? Rect.MinMaxRect(w.xMin - 4f, w.yMin - 4f, w.xMax + 4f, w.yMax + 4f) : Rect.MinMaxRect(b.xMin - 4f, b.yMin - 4f, b.xMax + 4f, b.yMax + 4f); l.Say($"{ground.name} at {top:F1}: {Holes(ground, hole)} of its squares open"); }

            // ---- floor, walls, ceiling
            LayTiles(floors, "Floor_01", b, Y, DownMats.Planks); Solid(floors, "Under the floor", b.xMin - 1f, b.xMax + 1f, Y - 3f, Y - 0.2f, b.yMin - 1f, b.yMax + 1f, wood);
            void Wall(float x0, float x1, float z0, float z1, float from, float to) => Carpentry.Slab(shell, "Wall", new Vector3(x0, from, z0), new Vector3(x1, to, z1), wall);
            Wall(b.xMin - 1f, b.xMax + 1f, b.yMin - 1f, b.yMin, Y, T); Wall(b.xMin - 1f, b.xMin, b.yMin, b.yMax, Y, T); Wall(b.xMax, b.xMax + 1f, b.yMin, b.yMax, Y, T); Wall(b.xMin - 1f, w.xMin - 1f, b.yMax, b.yMax + 0.5f, Y, T); Wall(w.xMin - 1f, w.xMax + 1f, b.yMax, b.yMax + 0.5f, Y, G - 0.1f); Wall(w.xMax + 1f, b.xMax + 1f, b.yMax, b.yMax + 0.5f, Y, T);
            void Top(float x0, float x1, float z0, float z1) => Carpentry.Slab(shell, "Ceiling", V(x0, T, z0), V(x1, T + 1f, z1), plain); Top(b.xMin - 1f, b.xMax + 1f, b.yMin - 1f, w.yMin); Top(b.xMin - 1f, w.xMin, w.yMin, b.yMax + 0.5f); Top(w.xMax, b.xMax + 1f, w.yMin, b.yMax + 0.5f);
            foreach (var (x0, x1, z0, z1) in new[] { (w.xMin - 1f, w.xMin, w.yMin - 1f, w.yMax), (w.xMax, w.xMax + 1f, w.yMin - 1f, w.yMax), (w.xMin, w.xMax, w.yMin - 1f, w.yMin) }) Solid(shell, "Shaft", x0, x1, T, G - 0.05f, z0, z1, trim);

            // ---- the stairs down, closed underneath, and the railing round their opening upstairs
            for (int i = 1; i < BaseSteps; i++) { float x0 = w.xMin + (i - 1) * BaseRun, x1 = x0 + BaseRun, y = G - i * BaseRise; Solid(floors, "Step", x0, x1, Y, y, w.yMin, w.yMax, wood); Runner(work, runner, V(x0, y, w.yMax - 13f), V(x1, y, w.yMax - 2f), Vector3.left, BaseRise); }
            Draught(l, root, "Draught to the living room", V(BaseFoot - BaseRun * 0.5f, Y + BaseRise, w.yMax - 7.5f), V(w.xMin - BaseRun * 0.5f, G, w.yMax - 7.5f), 14f);
            work.Rail(V(w.xMin, G, w.yMin - 1f), V(w.xMax + 1f, G, w.yMin - 1f)); work.Rail(V(w.xMax + 1f, G, w.yMin - 1f), V(w.xMax + 1f, G, w.yMax - 0.6f), false, false);
            work.Rail(V(w.xMin + 2f, G - BaseRise, w.yMin + 1.2f), V(BaseFoot - 2f, Y + BaseRise, w.yMin + 1.2f), false);

            // ---- looks: panelling, beams and posts, two lines of neon
            void Panel(Vector3 a, Vector3 c, Vector3 way)
            {
                Vector3 along = (c - a).normalized; float length = (c - a).magnitude; const float High = 34f; work.Box(wood, a, c + way * 0.5f + Vector3.up * High); work.Box(trim, a + Vector3.up * High, c + way * 1.3f + Vector3.up * (High + 2f)); work.Box(trim, a, c + way * 1.1f + Vector3.up * 5f); int n = Mathf.Max(1, Mathf.RoundToInt(length / 20f)); for (int i = 0; i <= n; i++) { Vector3 at = a + along * (length * i / n); work.Box(wood, at - along * 0.9f, at + along * 0.9f + way * 0.95f + Vector3.up * High); }
            }
            Panel(V(b.xMin, Y, b.yMin), V(b.xMax, Y, b.yMin), Vector3.forward); Panel(V(b.xMin, Y, b.yMin), V(b.xMin, Y, b.yMax), Vector3.right); Panel(V(b.xMax, Y, b.yMin), V(b.xMax, Y, b.yMax), Vector3.left); Panel(V(b.xMin, Y, b.yMax), V(w.xMin - 1f, Y, b.yMax), Vector3.back); Panel(V(BaseFoot + 1f, Y, b.yMax), V(b.xMax, Y, b.yMax), Vector3.back);
            for (float x = b.xMin + 57f; x < b.xMax - 20f; x += 57.2f) { bool well = x > w.xMin - 4f && x < w.xMax + 4f; work.Beam(wood, V(x, T - 3f, b.yMin), V(x, T - 3f, well ? w.yMin - 1f : b.yMax), 5f, 6f); }
            foreach (Vector2 at in BasementPosts) { Solid(shell, "Post", at.x - 2.4f, at.x + 2.4f, Y, T - 6f, at.y - 2.4f, at.y + 2.4f, wood); work.Box(trim, V(at.x - 3.2f, Y, at.y - 3.2f), V(at.x + 3.2f, Y + 4f, at.y + 3.2f)); work.Box(trim, V(at.x - 3.2f, T - 9f, at.y - 3.2f), V(at.x + 3.2f, T - 6f, at.y + 3.2f)); }
            foreach (float x in BasementPosts.Select(p => p.x).Distinct()) work.Beam(wood, V(x, T - 3f, b.yMin), V(x, T - 3f, x > w.xMin && x < w.xMax ? w.yMin - 1f : b.yMax), 6f, 6f);
            work.Box(pink, V(BasementArcade, T - 12f, b.yMin), V(b.xMax, T - 10.6f, b.yMin + 0.8f)); work.Box(pink, V(b.xMax - 0.8f, T - 12f, b.yMin), V(b.xMax, T - 10.6f, b.yMax)); work.Box(cyan, V(BasementArcade, T - 16f, b.yMin), V(b.xMax, T - 14.6f, b.yMin + 0.8f)); work.Box(cyan, V(b.xMax - 0.8f, T - 16f, b.yMin), V(b.xMax, T - 14.6f, b.yMax));
            Material rugA = l.Paint("BasementRugA", new Color(0.44f, 0.2f, 0.42f), 0.05f), rugB = l.Paint("BasementRugB", new Color(0.92f, 0.62f, 0.22f), 0.05f); foreach (var (r, edge) in new[] { (Rect.MinMaxRect(334f, -276f, 456f, -104f), rugB) }) { work.Box(edge, V(r.xMin, Y, r.yMin), V(r.xMax, Y + 0.12f, r.yMax)); work.Box(rugA, V(r.xMin + 4f, Y, r.yMin + 4f), V(r.xMax - 4f, Y + 0.16f, r.yMax - 4f)); }

            DressBasement(l, dress);
            // ---- lamps: they shine down only, or the living room's floor would let them through
            foreach (var (x, z, colour) in new[] { (140f, -64f, 0), (262f, -64f, 0), (140f, -224f, 0), (262f, -224f, 0), (394f, -80f, 1), (394f, -220f, 1), (440f, -14f, 0) }) DownLamp(lights, work, V(x, T - 16f, z), T, 175f, 1500f, colour == 0 ? new Color(1f, 0.88f, 0.72f) : new Color(0.86f, 0.8f, 1f), x == 262f && z < -100f);
            work.Lay(); foreach (string line in Log.ToString().Split('\n').Where(x => x.Contains("MISSING"))) l.Fail(line.Trim());
        }

        internal const float BasementArcade = 330f;   // east of here: the arcade
        internal static readonly Vector2[] BasementPosts = { new Vector2(326f, -158f), new Vector2(200f, -158f), new Vector2(326f, -50f) };

        /// <summary>A hanging globe that shines down and not up: point lamps go through the floor of the room above. A little one of its own lights the ceiling round it.</summary>
        internal static void DownLamp(Transform on, Carpentry work, Vector3 at, float ceiling, float range, float bright, Color colour, bool shadows)
        {
            Light lamp = PointLight("Lamp", on, at, range, bright, colour, shadows); lamp.type = LightType.Spot; lamp.spotAngle = 172f; lamp.innerSpotAngle = 162f;   // nearly level: the walls up to just under it
            lamp.transform.rotation = Quaternion.LookRotation(Vector3.down, Vector3.forward); PointLight("Glow", on, at + Vector3.up * 2f, Mathf.Max(14f, (ceiling - at.y) * 1.9f), 110f, colour);
            var globe = GameObject.CreatePrimitive(PrimitiveType.Sphere); globe.name = "Globe"; Object.DestroyImmediate(globe.GetComponent<Collider>()); globe.transform.SetParent(on, false); globe.transform.position = at + Vector3.up * 4f; globe.transform.localScale = Vector3.one * 10f; var look = globe.GetComponent<Renderer>(); look.sharedMaterial = DownMats.LampGlow; look.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            work.Box(DownMats.Trim, new Vector3(at.x - 0.4f, at.y + 8f, at.z - 0.4f), new Vector3(at.x + 0.4f, ceiling, at.z + 0.4f)); work.Box(DownMats.Trim, new Vector3(at.x - 3.6f, ceiling - 1.2f, at.z - 3.6f), new Vector3(at.x + 3.6f, ceiling, at.z + 3.6f));
        }

        /// <summary>A paint that shines a little by itself, by a share of its own colour: the lamps in these rooms shine down only (or they would light the room above through its floor),
        /// and without it their ceilings were black. Set once; his numbers stay.</summary>
        private static Material Bright(Material m, float share)
        {
            if (m == null || m.IsKeywordEnabled("_EMISSION")) return m; m.EnableKeyword("_EMISSION"); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive; m.SetColor("_EmissionColor", m.GetColor("_BaseColor") * share); EditorUtility.SetDirty(m); return m;
        }

        private static Material Neon(string name, Color c)
        {
            string at = "Assets/_Game/Data/House/" + name + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(at); if (m != null) return m;
            m = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = name }; m.SetColor("_BaseColor", c); AssetDatabase.CreateAsset(m, at); return m;
        }

        /// <summary>A floor tile with a hole in it: what is left of it, in up to four pieces.</summary>
        private static void CutFloor(Transform root, GameObject tile, Rect hole)
        {
            Bounds b = B(tile); Transform on = Child(root, "Cut " + tile.name); int n = 0; float x0 = Mathf.Max(b.min.x, hole.xMin), x1 = Mathf.Min(b.max.x, hole.xMax), z0 = Mathf.Max(b.min.z, hole.yMin), z1 = Mathf.Min(b.max.z, hole.yMax);
            foreach (Rect r in new[] { Rect.MinMaxRect(b.min.x - 1f, b.min.z - 1f, x0, b.max.z + 1f), Rect.MinMaxRect(x1, b.min.z - 1f, b.max.x + 1f, b.max.z + 1f), Rect.MinMaxRect(x0, b.min.z - 1f, x1, z0), Rect.MinMaxRect(x0, z1, x1, b.max.z + 1f) })
            {
                var keep = new Bounds(); keep.SetMinMax(new Vector3(r.xMin, b.min.y - 1f, r.yMin), new Vector3(r.xMax, b.max.y + 1f, r.yMax)); if (Mathf.Min(r.xMax, b.max.x) - Mathf.Max(r.xMin, b.min.x) < 0.1f || Mathf.Min(r.yMax, b.max.z) - Mathf.Max(r.yMin, b.min.z) < 0.1f) continue;
                foreach (MeshFilter f in tile.GetComponentsInChildren<MeshFilter>()) { if (f.sharedMesh == null || !f.TryGetComponent(out MeshRenderer look)) continue; UnityEngine.Mesh made = Clipped(f.sharedMesh, f.transform.localToWorldMatrix, keep, b, $"{tile.name}_{++n}"); if (made == null) continue; var g = new GameObject(tile.name + " part") { isStatic = tile.isStatic, layer = tile.layer }; g.transform.SetParent(on, false); g.AddComponent<MeshFilter>().sharedMesh = made; var q = g.AddComponent<MeshRenderer>(); q.sharedMaterials = look.sharedMaterials; q.shadowCastingMode = look.shadowCastingMode; g.AddComponent<MeshCollider>().sharedMesh = made; }
            }
            tile.SetActive(false);
        }

        /// <summary>A terrain's squares under a rectangle of the world taken away. How many.</summary>
        internal static int Holes(Terrain t, Rect r)
        {
            TerrainData d = t.terrainData; int n = d.holesResolution; Vector3 at = t.transform.position, size = d.size; int x0 = Mathf.Clamp(Mathf.FloorToInt((r.xMin - at.x) / size.x * n), 0, n - 1), x1 = Mathf.Clamp(Mathf.FloorToInt((r.xMax - at.x) / size.x * n), 0, n - 1), z0 = Mathf.Clamp(Mathf.FloorToInt((r.yMin - at.z) / size.z * n), 0, n - 1), z1 = Mathf.Clamp(Mathf.FloorToInt((r.yMax - at.z) / size.z * n), 0, n - 1);
            d.SetHoles(x0, z0, new bool[z1 - z0 + 1, x1 - x0 + 1]); EditorUtility.SetDirty(d); return (x1 - x0 + 1) * (z1 - z0 + 1);
        }

        private static void DressBasement(MiniGameLanding l, Transform on)
        {
            const string P = "Assets/_Imports/ithappy/Playroom/Prefabs/", F = "Assets/ithappy/Cute_Furniture_Free/Prefabs/"; Rect b = Basement; const float Y = BasementY;
            GameObject Put(string path, string name, float x, float y, float z, float yaw, float longest, Vector3 way = default, float edge = 0f) => StandAt(l, on, path, name, new Vector3(x, y, z), yaw, longest, way, edge);
            void Hang(string poster, Vector3 at, Vector3 way) { GameObject g = Spawn(poster, "Picture", on, at, Quaternion.LookRotation(way).eulerAngles, 1f); Bounds k = B(g); g.transform.position += Vector3.up * (at.y - k.center.y); Flush(g, -way, Vector3.Dot(at, new Vector3(Mathf.Abs(way.x), 0f, Mathf.Abs(way.z))) + Vector3.Dot(way, Vector3.one) * 0.1f); }
            Put(F + "Furniture/Couch_11.prefab", "Couch", 86f, Y, -110f, 90f, 86f, Vector3.left, b.xMin + 1.6f); Put(F + "Furniture/Coffee_Table_03.prefab", "Table", 126f, Y, -110f, 0f, 32f);
            Put(F + "Kitchen/Fridge_01.prefab", "Fridge", 84f, Y, -20f, 90f, 74f, Vector3.left, b.xMin + 1.4f);
            Hang("Poster_04", new Vector3(b.xMin, Y + 64f, -170f), Vector3.right); Hang("Poster_10", new Vector3(b.xMin, Y + 64f, -70f), Vector3.right); Hang("Poster_01", new Vector3(180f, Y + 64f, b.yMax), Vector3.back); Hang("Poster_05", new Vector3(240f, Y + 64f, b.yMax), Vector3.back); Hang("Poster_15", new Vector3(370f, Y + 62f, b.yMin), Vector3.forward); Hang("Poster_06", new Vector3(430f, Y + 62f, b.yMin), Vector3.forward); Hang("Painting_01", new Vector3(180f, Y + 66f, b.yMin), Vector3.forward);
        }
    }
}
#endif
