#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace ShiftJam
{
    /// <summary>
    /// D-0575, his "make sure youre setting up bespoke grappling hook locations": the places in the house and the garden made for the hook.
    /// Each is built round something that hangs or sticks out there anyway, and each has a way to go, something to reach and something nasty on
    /// the way. They stand under "Hook Places (D-0575)", one child a place (what turns with the fan, the coat stand and the balloon is on those).
    /// - Put In What Is Missing: builds the places that are not there and leaves the others as he has them.
    /// - Build Again The Selected Place / All: throws away and builds as written here.
    /// After the builders of the playroom, the downstairs or the fairground have run, Put In What Is Missing brings back what they took along.
    /// </summary>
    public static partial class HookPlacesLander
    {
        private const string Tag = "[HookPlaces]", ScenePath = "Assets/_Game/Scenes/Greybox.unity", RootName = "Hook Places (D-0575)";
        private const string Art = "Assets/_Game/Art/Hookshot/", Dangers = "Assets/_Game/Prefabs/Dangers/", Menu = "Shift Jam/House/Hook Places/";

        private sealed class Place { public string id, name, star, title, room; public Action<Transform> build; }

        private static MiniGameLanding _l;
        internal static Material _brass, _iron, _wood, _cord, _gold;
        private static Mesh _ring;
        private static string _trail; private static int _coin;

        [MenuItem(Menu + "Put In What Is Missing", priority = 1)] public static void Missing() => Debug.Log(Land(false, null));
        [MenuItem(Menu + "Build Again The Selected Place", priority = 2)]
        public static void Again()
        {
            Transform t = Selection.activeTransform; while (t != null && (t.parent == null || t.parent.name != RootName)) t = t.parent;
            Debug.Log(t == null ? Tag + " select a place under '" + RootName + "' first." : Land(true, t.name));
        }
        [MenuItem(Menu + "Build All Again", priority = 3)] public static void All() => Debug.Log(Land(true, null));

        /// <summary>Builds what is missing, or again the one named (part of its name; null = all of them). Saves the scene when nothing failed.</summary>
        public static string Land(bool again, string only)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Tag + " not while playing.";
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath) { if (!Application.isBatchMode) return Tag + " Greybox is not the open scene: nothing done."; scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single); }
            else if (scene.isDirty && !Application.isBatchMode) return Tag + " Greybox has unsaved changes: nothing done (save or revert them first).";
            _l = new MiniGameLanding("HookPlaces");
            Materials();
            GameObject root = scene.GetRootGameObjects().FirstOrDefault(g => g.name == RootName);
            if (root == null) { root = new GameObject(RootName); SceneManager.MoveGameObjectToScene(root, scene); }
            int built = 0;
            foreach (Place place in Places())
            {
                Transform old = root.transform.Find(place.name);
                bool wanted = again && (only == null || place.name.IndexOf(only, StringComparison.OrdinalIgnoreCase) >= 0 || place.id == only);
                if (old != null && !wanted && !Lost(place.id)) continue;
                if (old != null) Object.DestroyImmediate(old.gameObject);
                foreach (Transform t in Elsewhere(place.id).ToList()) Object.DestroyImmediate(t.gameObject);
                var go = new GameObject(place.name); go.transform.SetParent(root.transform, false);
                _trail = "hook_" + place.id; _coin = 0;
                Physics.SyncTransforms();
                try { place.build(go.transform); built++; } catch (Exception e) { _l.Fail(place.name + ": " + e); }
                if (!string.IsNullOrEmpty(place.star)) _l.Star(place.star, place.title, place.room);
                _l.Say($"built {place.name}: {go.GetComponentsInChildren<HookSpot>().Length + Elsewhere(place.id).Sum(t => t.GetComponentsInChildren<HookSpot>().Length)} holds, {_coin} coins");
            }
            Physics.SyncTransforms();
            Check(root.transform);
            if (_l.Ok) { EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets(); }
            return Tag + (_l.Ok ? $" LANDED {built} places and saved.\n" : " FAILED, the scene was not saved.\n") + _l.Log;
        }

        /// <summary>For the other landers that build with the same pieces (D-0581: the treehouse, the street): their log, their coins' trail.</summary>
        internal static void Begin(MiniGameLanding l, string trail) { _l = l; _trail = trail; _coin = 0; Materials(); }
        internal static int CoinsLaid => _coin;
        /// <summary>One part of a place is built again: its coins get the numbers they had. The number is a coin's name in the save, and the other parts' coins keep theirs (D-0633).</summary>
        internal static void SameCoins(Transform had) { Collectible[] old = had.GetComponentsInChildren<Collectible>(true).Where(c => c.name.StartsWith("Coin " + _trail + " ")).ToArray(); if (old.Length > 0) _coin = old.Min(c => new SerializedObject(c).FindProperty("index").intValue); }

        // ---------- what belongs to a place but hangs on something else ----------

        private const string OnThing = "Hook place: ";
        private static IEnumerable<Transform> Elsewhere(string id) => Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(t => t.name == OnThing + id);
        private static bool Lost(string id) => (id == "fan" || id == "hats" || id == "balloon" || id == "pier") && !Elsewhere(id).Any();
        private static Transform On(Transform thing, string id, Vector3 at)
        {
            var go = new GameObject(OnThing + id); go.transform.SetParent(thing, true);
            go.transform.SetPositionAndRotation(at, Quaternion.identity); Unscale(go.transform);
            return go.transform;
        }

        /// <summary>Its own size is one, whatever it hangs on.</summary>
        internal static void Unscale(Transform t) { t.localScale = Vector3.one; Vector3 s = t.lossyScale; t.localScale = new Vector3(1f / s.x, 1f / s.y, 1f / s.z); }

        internal static Transform Thing(string path)
        {
            GameObject g = GameObject.Find(path);
            if (g == null) throw new Exception("there is no " + path);
            return g.transform;
        }

        // ---------- the pieces they are made of ----------

        internal static HookSpot Spot(Transform on, string name, Vector3 at, float reach, float rope)
        {
            var go = new GameObject(name); go.transform.SetParent(on, true); go.transform.SetPositionAndRotation(at, Quaternion.identity); Unscale(go.transform);
            var s = go.AddComponent<HookSpot>();
            _l.Set(s, ("kind", HookSpot.Kind.Swing), ("reach", reach), ("rope", rope));
            return s;
        }

        internal static HookSpot Up(Transform on, string name, Vector3 at, Vector3 land, float reach, bool anySide = false)
        {
            HookSpot s = Spot(on, name, at, reach, 0f);
            var feet = new GameObject("Land").transform; feet.SetParent(s.transform, true); feet.position = OnTop(land);
            // the edge: where that top ends on the ring's side
            Vector3 way = at - feet.position; way.y = 0f; Transform edge = null;
            if (way.sqrMagnitude > 0.04f && !anySide)   // any side: up the side the toy comes from
            {
                way.Normalize(); Vector3 last = feet.position;
                for (float d = 0.2f; d < 12f; d += 0.2f)
                {
                    Vector3 step = feet.position + way * d; step.y = last.y;   // up a bow, down a brim
                    if (!Physics.Raycast(step + Vector3.up * 1.2f, Vector3.down, out RaycastHit top, 1.7f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) break;
                    last = top.point;
                }
                edge = new GameObject("Edge").transform; edge.SetParent(s.transform, true); edge.position = new Vector3(last.x, Mathf.Max(last.y, feet.position.y), last.z) + way * 0.1f;
            }
            _l.Set(s, ("kind", HookSpot.Kind.Up), ("land", feet), ("edge", edge));
            return s;
        }

        internal static void GivesWay(HookSpot s, Transform what, float after, float back) => _l.Set(s, ("givesWay", after), ("falls", what), ("backAfter", back));

        /// <summary>The first solid top under a point (no more than 6 down); the point itself when there is none.</summary>
        internal static Vector3 OnTop(Vector3 at) => Physics.Raycast(at + Vector3.up * 1.5f, Vector3.down, out RaycastHit h, 7.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? h.point : at;

        internal static GameObject Shape(PrimitiveType kind, Transform on, string name, Vector3 at, Quaternion turn, Vector3 size, Material m, bool solid)
        {
            GameObject go = GameObject.CreatePrimitive(kind); go.name = name;
            if (!solid) Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(on, true); go.transform.SetPositionAndRotation(at, turn); Unscale(go.transform); go.transform.localScale = Vector3.Scale(go.transform.localScale, size);
            go.GetComponent<Renderer>().sharedMaterial = m;
            return go;
        }

        internal static GameObject Box(Transform on, string name, Vector3 at, Vector3 size, Material m, bool solid = false, float yaw = 0f) => Shape(PrimitiveType.Cube, on, name, at, Quaternion.Euler(0f, yaw, 0f), size, m, solid);
        internal static GameObject Ball(Transform on, string name, Vector3 at, float size, Material m) => Shape(PrimitiveType.Sphere, on, name, at, Quaternion.identity, Vector3.one * size, m, false);

        /// <summary>A straight rod from a to b.</summary>
        internal static GameObject Rod(Transform on, string name, Vector3 a, Vector3 b, float thick, Material m)
            => Shape(PrimitiveType.Cylinder, on, name, (a + b) * 0.5f, Quaternion.FromToRotation(Vector3.up, (b - a).normalized), new Vector3(thick, (b - a).magnitude * 0.5f, thick), m, false);

        /// <summary>A rope between two things that move.</summary>
        internal static void Cord(Transform on, string name, Transform from, Transform to, float thick, Material m)
        {
            GameObject go = Shape(PrimitiveType.Cylinder, on, name, from.position, Quaternion.identity, Vector3.one, m, false);
            var c = go.AddComponent<HookCord>(); _l.Set(c, ("from", from), ("to", to), ("thick", thick)); c.Fit();
        }

        /// <summary>A brass ring; its hole looks along <paramref name="through"/>.</summary>
        internal static GameObject Ring(Transform on, Vector3 at, float radius, Vector3 through, Material m = null)
        {
            var go = new GameObject("Ring", typeof(MeshFilter), typeof(MeshRenderer)); go.transform.SetParent(on, true);
            go.transform.SetPositionAndRotation(at, Quaternion.LookRotation(through)); Unscale(go.transform); go.transform.localScale *= radius;
            go.GetComponent<MeshFilter>().sharedMesh = _ring; go.GetComponent<MeshRenderer>().sharedMaterial = m != null ? m : _brass;
            return go;
        }

        /// <summary>One of the packs' models, by name.</summary>
        internal static GameObject Model(Transform on, string prefab, Vector3 at, Vector3 turn, float size, bool solid = true)
        {
            string path = AssetDatabase.FindAssets(prefab + " t:Prefab").Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault(p => Path.GetFileNameWithoutExtension(p) == prefab && !p.Contains("_Game/Prefabs"));
            var asset = path != null ? AssetDatabase.LoadAssetAtPath<GameObject>(path) : null;
            if (asset == null) throw new Exception("no model " + prefab);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, on);
            go.transform.SetPositionAndRotation(at, Quaternion.Euler(turn) * asset.transform.rotation); Unscale(go.transform); go.transform.localScale = Vector3.Scale(go.transform.localScale, asset.transform.localScale) * size;
            foreach (Rigidbody r in go.GetComponentsInChildren<Rigidbody>(true)) r.isKinematic = true;
            if (!solid) foreach (Collider c in go.GetComponentsInChildren<Collider>(true)) c.enabled = false;
            Physics.SyncTransforms();
            return go;
        }

        internal static Bounds Seen(GameObject go)
        {
            Renderer[] all = go.GetComponentsInChildren<Renderer>().Where(r => r.enabled && !(r is ParticleSystemRenderer)).ToArray();
            Bounds b = all[0].bounds; foreach (Renderer r in all) b.Encapsulate(r.bounds);
            return b;
        }

        internal static GameObject Trap(Transform on, string prefab, Vector3 at, float yaw, float size = 1f)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Dangers + prefab + ".prefab");
            if (asset == null) throw new Exception("no danger " + prefab);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, on);
            go.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f)); go.transform.localScale = asset.transform.localScale * size;
            return go;
        }

        internal static void Star(Transform on, string id, Vector3 at) => YardQuestLander.Star(on, id, at, YardQuestLander.StarMesh(), _gold);

        internal static void Coins(Transform on, params Vector3[] at)
        {
            foreach (Vector3 p in at)
            {
                var go = new GameObject($"Coin {_trail} {_coin:00}") { layer = 2 }; go.transform.SetParent(on, true); go.transform.position = p;
                go.AddComponent<Collectible>().Setup(_trail, _coin++, 1.5f);
            }
        }

        // ---------- the materials ----------

        private static void Materials()
        {
            Material Lit(string name, Color c, float metal, float smooth, Color glow)
            {
                string path = Art + name + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path); if (m != null) return m;
                m = new Material(Shader.Find("Universal Render Pipeline/Lit")); m.SetColor("_BaseColor", c); m.SetFloat("_Metallic", metal); m.SetFloat("_Smoothness", smooth);
                AssetDatabase.CreateAsset(m, path);
                if (glow != Color.black) { m.SetColor("_EmissionColor", glow); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive; m.EnableKeyword("_EMISSION"); EditorUtility.SetDirty(m); }
                return m;
            }
            _brass = Lit("HookBrass", new Color(0.9f, 0.5f, 0.08f), 0.2f, 0.5f, new Color(0.3f, 0.14f, 0.01f));
            _iron = Lit("HookIron", new Color(0.22f, 0.23f, 0.26f), 0.6f, 0.45f, Color.black);
            _wood = Lit("HookWood", new Color(0.5f, 0.31f, 0.17f), 0f, 0.2f, Color.black);
            _cord = AssetDatabase.LoadAssetAtPath<Material>(Art + "HookCoil.mat");
            _gold = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Art/Garden/Materials/Yard_Gold.mat");
            Lit("BaubleRed", new Color(0.8f, 0.07f, 0.09f), 0.25f, 0.88f, new Color(0.1f, 0.005f, 0.01f));
            Lit("BaubleBlue", new Color(0.08f, 0.3f, 0.85f), 0.25f, 0.88f, new Color(0.005f, 0.03f, 0.1f));
            Lit("BaubleGold", new Color(0.96f, 0.7f, 0.12f), 0.35f, 0.88f, new Color(0.12f, 0.07f, 0.01f));
            Lit("HotPlate", new Color(0.35f, 0.06f, 0.03f), 0f, 0.3f, new Color(1.7f, 0.16f, 0.02f));
            _ring = AssetDatabase.LoadAssetAtPath<Mesh>(Art + "HookRing.asset");
            if (_ring == null) { _ring = Torus(1f, 0.17f, 28, 10); AssetDatabase.CreateAsset(_ring, Art + "HookRing.asset"); }

            // the twinkle: a four-pointed star of light
            string png = Art + "HookGlint.png";
            if (!File.Exists(png))
            {
                const int n = 64; var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
                for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
                {
                    float u = Mathf.Abs((x + 0.5f) / n * 2f - 1f), v = Mathf.Abs((y + 0.5f) / n * 2f - 1f), r = Mathf.Sqrt(u * u + v * v);
                    float ray = Mathf.Clamp01(1f - r) * Mathf.Clamp01(0.035f / (u * v * 9f + 0.02f)), core = Mathf.Exp(-r * r * 26f), a = Mathf.Clamp01(ray * ray * 1.3f + core);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
                File.WriteAllBytes(png, tex.EncodeToPNG()); Object.DestroyImmediate(tex); AssetDatabase.ImportAsset(png);
                var im = (TextureImporter)AssetImporter.GetAtPath(png); im.alphaIsTransparency = true; im.wrapMode = TextureWrapMode.Clamp; im.SaveAndReimport();
            }
            string gp = Art + "HookGlint.mat"; var glint = AssetDatabase.LoadAssetAtPath<Material>(gp);
            if (glint == null)
            {
                glint = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                glint.SetFloat("_Surface", 1f); glint.SetFloat("_Blend", 2f); glint.SetFloat("_Cull", 0f); glint.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha); glint.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One); glint.SetInt("_ZWrite", 0);
                glint.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); glint.SetOverrideTag("RenderType", "Transparent"); glint.renderQueue = 3100;
                glint.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(png)); glint.SetColor("_BaseColor", new Color(2.4f, 1.9f, 0.9f, 1f));
                AssetDatabase.CreateAsset(glint, gp);
            }
            var set = AssetDatabase.LoadAssetAtPath<GrappleSettings>("Assets/_Game/Resources/Grapple.asset");
            if (set != null && set.glintMaterial == null) { set.glintMaterial = glint; EditorUtility.SetDirty(set); }
        }

        internal static Material Mat(string name) => AssetDatabase.LoadAssetAtPath<Material>(Art + name + ".mat");
        internal static AudioClip Sound(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Game/Audio/Hookshot/" + name + ".wav");

        private static Mesh Torus(float wide, float thick, int round, int sides)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>();
            for (int i = 0; i <= round; i++) for (int k = 0; k <= sides; k++)
            {
                float a = i * Mathf.PI * 2f / round, b = k * Mathf.PI * 2f / sides; var ring = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f); Vector3 way = ring * Mathf.Cos(b) + Vector3.forward * Mathf.Sin(b);
                v.Add(ring * wide + way * thick); n.Add(way);
                if (i < round && k < sides) { int p = i * (sides + 1) + k, q = p + sides + 1; t.AddRange(new[] { p, p + 1, q, p + 1, q + 1, q }); }
            }
            var m = new Mesh { name = "HookRing" }; m.SetVertices(v); m.SetNormals(n); m.SetTriangles(t, 0); m.RecalculateBounds(); return m;
        }

        // ---------- looking it over ----------

        /// <summary>Every hold in the open, every landing on something with room to stand on, every star in the open.</summary>
        private static void Check(Transform root)
        {
            foreach (HookSpot s in Object.FindObjectsByType<HookSpot>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                string name = (s.transform.parent != null ? s.transform.parent.name + "/" : "") + s.name;
                if (!s.Stands) continue;
                Vector3 feet = s.Land;
                if (!Physics.Raycast(feet + Vector3.up, Vector3.down, 2.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) _l.Say("LOOK: nothing to stand on at " + name + " " + feet.ToString("F1"));
                Collider[] over = Physics.OverlapCapsule(feet + Vector3.up * 0.5f, feet + Vector3.up * 1.5f, 0.28f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                if (over.Length > 0) _l.Say("LOOK: no room to stand at " + name + " " + feet.ToString("F1") + ": " + string.Join(", ", over.Take(3).Select(c => c.name)));
            }
            foreach (YardStar star in root.GetComponentsInChildren<YardStar>(true))
            {
                Collider[] over = Physics.OverlapSphere(star.transform.position, 0.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                if (over.Length > 0) _l.Say("LOOK: " + star.name + " is inside " + over[0].name);
            }
        }
    }
}
#endif
