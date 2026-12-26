#if UNITY_EDITOR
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
    /// <summary>What every mini game's lander (D-0421 on) needs: open Greybox safely, replace its own root, set private fields
    /// by name (a wrong name is a failure, never silence), add a gold star once, take a picture, save and report.</summary>
    public sealed class MiniGameLanding
    {
        public const string ScenePath = "Assets/_Game/Scenes/Greybox.unity";
        public readonly StringBuilder Log = new StringBuilder();
        public readonly string Tag;
        public Scene Scene { get; private set; }
        public Transform Root { get; private set; }
        public List<Transform> All { get; private set; }
        public bool Ok { get; private set; } = true;
        private static bool Chained, Failed;
        private MiniGamePlaces _places;

        /// <summary>Several landers in one headless run, one after the other: -landers HoopLander,ArcadeLander. Each opens and saves
        /// the scene by itself, so one that fails does not stop the rest; the run then ends with an error.</summary>
        public static void RunSeveral()
        {
            Chained = true; Failed = false;
            string[] args = System.Environment.GetCommandLineArgs();
            int at = System.Array.IndexOf(args, "-landers");
            foreach (string name in at < 0 ? new string[0] : args[at + 1].Split(','))
            {
                var land = name == "Flat" ? typeof(MiniGameLanding).GetMethod(nameof(FlatAll)) : name == "Far" ? typeof(MiniGameLanding).GetMethod(nameof(FarAll)) : typeof(MiniGameLanding).Assembly.GetType("ShiftJam." + name)?.GetMethod("Land");
                if (land == null) { Debug.Log("[Landers] FAILED: no " + name + ".Land"); Failed = true; continue; }
                try { land.Invoke(null, null); } catch (System.Exception e) { Debug.Log("[Landers] FAILED: " + name + ": " + (e.InnerException ?? e)); Failed = true; }
            }
            EditorApplication.Exit(Failed ? 1 : 0);
        }

        public MiniGameLanding(string tag) { Tag = "[" + tag + "]"; }

        public bool Open(string rootName)
        {
            Scene open = SceneManager.GetActiveScene();
            if (!Application.isBatchMode && open.isDirty)
            {
                Debug.LogWarning(Tag + " NOT done: the open scene has unsaved changes (save or revert them first).");
                return false;
            }
            // a lander that failed leaves its half-built scene open: without this the next one would save it
            if (Application.isBatchMode && open.isDirty) EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            foreach (GameObject old in Scene.GetRootGameObjects().Where(g => g.name == rootName).ToList()) Object.DestroyImmediate(old);
            Root = new GameObject(rootName).transform;
            All = Scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToList();
            Physics.SyncTransforms(); _places = MiniGamePlaces.Load();
            return true;
        }

        public void Say(string line) => Log.AppendLine(Tag + " " + line);
        public void Fail(string line) { Ok = false; Log.AppendLine(Tag + " FAILED: " + line); }
        public bool Check(bool good, string what) { if (good) Say("ok: " + what); else Fail(what); return good; }

        /// <summary>Is this root object one of the mini games? Their names end in their decision, D-0421 and up.</summary>
        public static bool IsGame(string root) => root.Contains("(D-04") || root.Contains("(D-05");

        public Transform Find(string name) => All.FirstOrDefault(t => t != null && t.name == name);
        public T FindPart<T>() where T : Component => All.Where(t => t != null).Select(t => t.GetComponent<T>()).FirstOrDefault(c => c != null);

        public GameObject Place(string prefabPath, Transform parent, string name = null)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null) { Fail("no prefab at " + prefabPath); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            if (name != null) go.name = name;
            return go;
        }

        public Transform Child(string name, Transform parent, Vector3 at, Quaternion turn)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.SetPositionAndRotation(at, turn);
            return t;
        }

        /// <summary>Sets serialized fields by name: objects, numbers, words, vectors, arrays of objects.</summary>
        public void Set(Object target, params (string field, object value)[] values)
        {
            var so = new SerializedObject(target);
            foreach (var (field, value) in values)
            {
                SerializedProperty p = so.FindProperty(field);
                if (p == null) { Fail(target.GetType().Name + " has no field '" + field + "'"); continue; }
                switch (value)
                {
                    case null: p.objectReferenceValue = null; break;
                    case Object o: p.objectReferenceValue = o; break;
                    case bool b: p.boolValue = b; break;
                    case int i: p.intValue = i; break;
                    case float f: p.floatValue = f; break;
                    case string s: p.stringValue = s; break;
                    case Vector2 v2: p.vector2Value = v2; break;
                    case Vector3 v3: p.vector3Value = v3; break;
                    case Vector4 v4: p.vector4Value = v4; break;
                    case Color c: p.colorValue = c; break;
                    case System.Enum e: p.intValue = System.Convert.ToInt32(e); break;
                    case Vector3[] vs:
                        p.arraySize = vs.Length;
                        for (int i = 0; i < vs.Length; i++) p.GetArrayElementAtIndex(i).vector3Value = vs[i];
                        break;
                    case float[] fs:
                        p.arraySize = fs.Length;
                        for (int i = 0; i < fs.Length; i++) p.GetArrayElementAtIndex(i).floatValue = fs[i];
                        break;
                    case Object[] os:
                        p.arraySize = os.Length;
                        for (int i = 0; i < os.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = os[i];
                        break;
                    default: Fail("cannot set " + field + " to a " + value.GetType().Name); break;
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(target);
        }

        /// <summary>Fills a sound cue only when it has no clip yet (his own choice is kept).</summary>
        public void Cue(Object settings, string field, string clipPath)
        {
            var so = new SerializedObject(settings);
            SerializedProperty p = so.FindProperty(field + ".clip");
            if (p == null) { Fail(settings.name + " has no cue '" + field + "'"); return; }
            if (p.objectReferenceValue != null) return;
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(clipPath);
            if (clip == null) { Fail("no sound at " + clipPath); return; }
            p.objectReferenceValue = clip;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(settings);
        }

        public T Settings<T>(string resourceName) where T : ScriptableObject
        {
            string path = "Assets/_Game/Resources/" + resourceName + ".asset";
            var s = AssetDatabase.LoadAssetAtPath<T>(path);
            if (s == null) { s = ScriptableObject.CreateInstance<T>(); AssetDatabase.CreateAsset(s, path); Say("made " + path); }
            return s;
        }

        /// <summary>Adds the star to Resources/ObjectiveSet once; a title or room he changed is never overwritten.</summary>
        public void Star(string id, string title, string room)
        {
            if (_places != null && Root != null && _places.Of(Root.name, out MiniGamePlaces.Place own)) room = own.room;
            var set = Resources.Load<ObjectiveSet>("ObjectiveSet");
            if (set == null) { Fail("no ObjectiveSet"); return; }
            // a star whose room is no zone is never drawn on the sticker chart
            if (set.zones == null || !set.zones.Any(z => z != null && string.Equals((z.room ?? "").Trim(), room.Trim(), System.StringComparison.OrdinalIgnoreCase))) { Fail($"star '{id}': no zone for the room '{room}'"); return; }
            var so = new SerializedObject(set);
            SerializedProperty stars = so.FindProperty("stars");
            for (int i = 0; i < stars.arraySize; i++) if (stars.GetArrayElementAtIndex(i).FindPropertyRelative("id").stringValue == id)
                {
                    SerializedProperty was = stars.GetArrayElementAtIndex(i).FindPropertyRelative("room"); _room = room; if (was.stringValue == room) return;
                    Say($"star '{id}' moved from '{was.stringValue}' to '{room}'"); was.stringValue = room; so.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(set); return;
                }
            stars.arraySize++; _room = room;
            SerializedProperty e = stars.GetArrayElementAtIndex(stars.arraySize - 1);
            e.FindPropertyRelative("id").stringValue = id;
            e.FindPropertyRelative("title").stringValue = title;
            e.FindPropertyRelative("room").stringValue = room;
            e.FindPropertyRelative("doneWhen").arraySize = 0;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(set);
            Say("star '" + id + "' \"" + title + "\" added; stars now " + stars.arraySize);
        }

        /// <summary>The height of whatever is under a point.</summary>
        public float TopOf(Vector3 from, float reach)
        {
            Physics.SyncTransforms();
            // another mini game may stand at the place that is asked for: the ground under it counts
            float top = Physics.RaycastAll(from, Vector3.down, reach, ~0, QueryTriggerInteraction.Ignore).Where(h => !IsGame(h.collider.transform.root.name)).Select(h => h.point.y).DefaultIfEmpty(float.MinValue).Max(); if (top > float.MinValue) return top;
            Fail("nothing under " + from);
            return from.y - reach;
        }

        /// <summary>A see-through unlit colour for lit squares and marks; made once.</summary>
        public Material Glow(string path)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null) return m;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            m = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f); m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        /// <summary>The framed view of a game that is played sitting down (its serialized "view"), or null.</summary>
        public static Transform Seat(Transform game)
        {
            foreach (MonoBehaviour m in game.GetComponentsInChildren<MonoBehaviour>(true)) { if (m == null) continue; SerializedProperty v = new SerializedObject(m).FindProperty("view"); if (v != null && v.propertyType == SerializedPropertyType.ObjectReference && v.objectReferenceValue is Transform t) return t; }
            return null;
        }

        public static Bounds Box(Transform t)
        {
            Renderer[] rs = t.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(t.position, Vector3.zero);
            Bounds b = rs[0].bounds;
            foreach (Renderer r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        // ---- parts several games are made of

        /// <summary>The pack's wooden cube made one unit in every direction, its pivot in its middle, nothing solid on it.</summary>
        public Transform Block(string name, Transform parent)
        {
            Transform block = Child(name, parent, parent.position, parent.rotation);
            return Fit("Assets/_Imports/ithappy/Playroom/Prefabs/Wooden_Toys/Wooden_Cube_01.prefab", block, Vector3.one) == null ? null : block;
        }

        /// <summary>A pack prefab as looks only (no colliders, no bodies), stretched to a size, its middle on the parent.</summary>
        public GameObject Fit(string prefabPath, Transform parent, Vector3 size)
        {
            GameObject go = Place(prefabPath, parent);
            if (go == null) return null;
            foreach (Component c in go.GetComponentsInChildren<Component>().Where(c => c is Collider || c is Rigidbody).OrderBy(c => c is Rigidbody ? 1 : 0)) Object.DestroyImmediate(c);
            Vector3 b = Box(go.transform).size, s = go.transform.localScale;
            go.transform.localScale = new Vector3(s.x * size.x / b.x, s.y * size.y / b.y, s.z * size.z / b.z);
            go.transform.position += parent.position - Box(go.transform).center;
            return go;
        }

        /// <summary>A post that fills from below to show a strength, red from a share of it up. Scale the returned part's y.</summary>
        public Transform Gauge(Transform parent, Vector3 foot, Quaternion facing, float tall, float red, out GameObject post)
        {
            Transform gauge = Child("Gauge", parent, foot, facing); post = gauge.gameObject;
            void Part(Transform on, string name, Vector3 at, Vector3 size, Material m) { Transform t = Block(name, on); t.localPosition = at; t.localScale = size; t.GetComponentInChildren<Renderer>().sharedMaterial = m; }
            Part(gauge, "Back", new Vector3(0f, tall * 0.5f, 0.35f), new Vector3(1.3f, tall + 0.4f, 0.2f), Paint("JamGround", new Color(0.3f, 0.32f, 0.36f), 0.15f));
            Part(gauge, "Too much", new Vector3(0f, tall * (red + 1f) * 0.5f, 0.2f), new Vector3(1.3f, tall * (1f - red), 0.2f), Paint("DominoA", new Color(0.93f, 0.3f, 0.27f), 0.35f));
            Transform fill = Child("Strength", gauge, foot, facing); Part(fill, "Fill", new Vector3(0f, 0.5f, 0f), Vector3.one, Glow("Assets/_Game/Art/MiniGames/AimLight.mat")); fill.localScale = new Vector3(0.8f, tall, 0.25f);
            return fill;
        }

        public Material Paint(string name, Color c, float smooth)
        {
            string path = "Assets/_Game/Art/MiniGames/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null) return m;
            m = new Material(Shader.Find("Universal Render Pipeline/Lit")); m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", smooth);
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        /// <summary>Open floor for a game, as near as it goes to a wished place: level, nothing solid over it, and clear of every
        /// other mini game's parts (their roots are named "(D-04..)").</summary>
        public Vector3 Free(Vector3 wish, Vector2 half, float height, float within, bool must = true)
        {
            Physics.SyncTransforms(); if (Root != null && GameHomes.Has(Root.name, out GameHomes.Home home)) return home.position;   // it has a home: no looking for open floor (D-0568)
            if (_places != null && Root != null && _places.Of(Root.name, out MiniGamePlaces.Place own)) { wish = own.wish; within = Mathf.Max(within, own.within); }
            List<Vector3> stops = GameStops.All().Where(g => g.transform.root != Root).Select(g => g.transform.position).Where(p => Mathf.Abs(p.y - wish.y) < 30f).ToList();
            var taken = new List<Bounds>();
            foreach (GameObject g in Scene.GetRootGameObjects())
                if (g.transform != Root && IsGame(g.name))
                {
                    foreach (Renderer r in g.GetComponentsInChildren<Renderer>()) taken.Add(r.bounds);
                    foreach (Collider c in g.GetComponentsInChildren<Collider>()) if (c.isTrigger) taken.Add(c.bounds);   // where its E works
                }
            // nor where anything else in the house answers E: a ruler to pick up, a switch, a car
            foreach (GameObject g in Scene.GetRootGameObjects())
                if (g.transform != Root && !IsGame(g.name))
                    foreach (IInteractable other in g.GetComponentsInChildren<IInteractable>())
                        foreach (Collider c in ((Component)other).GetComponentsInChildren<Collider>()) if (c.bounds.min.y < wish.y + 10f && c.bounds.max.y > wish.y - 1f) taken.Add(c.bounds);
            // nor inside something that is only drawn: the physics below would not notice it (a pedestal in the playroom)
            foreach (MeshRenderer r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                Bounds b = r.bounds; if (!r.enabled || b.size.magnitude > 160f || b.max.y < wish.y + 0.3f || b.min.y > wish.y + height || IsGame(r.transform.root.name) || r.GetComponentInParent<Collider>() != null || r.GetComponentInChildren<Collider>() != null) continue;
                taken.Add(b);
            }
            bool Open(Vector3 p)
            {
                for (int x = -2; x <= 2; x++) for (int z = -2; z <= 2; z++)
                    if (!Physics.Raycast(p + new Vector3(x * half.x / 2f, height, z * half.y / 2f), Vector3.down, out RaycastHit hit, height + 1f, ~0, QueryTriggerInteraction.Ignore) || Mathf.Abs(hit.point.y - wish.y) > 0.3f) return false;
                var box = new Bounds(p + Vector3.up * (height * 0.5f), new Vector3(half.x * 2f, height, half.y * 2f));
                foreach (Bounds b in taken) if (b.Intersects(box)) return false;
                return !Physics.CheckBox(p + Vector3.up * (height * 0.5f + 0.35f), new Vector3(half.x, height * 0.5f, half.y), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
            }
            // far from the other games first; a full room takes them closer, and says so
            foreach (float gap in (_places != null ? _places.apart : new float[0]).Append(0f))
                for (float r = 0f; r <= within; r += 5f)
                    for (int i = 0, n = Mathf.Max(1, Mathf.CeilToInt(r * 2f * Mathf.PI / 5f)); i < n; i++)
                    {
                        float a = i * 2f * Mathf.PI / n; Vector3 p = wish + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
                        if (stops.Any(q => new Vector2(q.x - p.x, q.z - p.z).sqrMagnitude < gap * gap) || !Open(p)) continue;
                        if (_places != null && gap < _places.apart[0]) Say($"CLOSE: no place {_places.apart[0]:F0} from the other games, this one keeps {gap:F0}");
                        Say($"ok: open floor at {p}, {r:F0} from the wished place");
                        return p;
                    }
            if (must) Fail($"no open floor of {half * 2f} within {within} of {wish}");
            return must ? wish : Vector3.one * float.NaN;
        }

        /// <summary>Every place a toy can walk to from a start, step by step over the real ground (the start first). Flat stretches
        /// only, no more than <paramref name="rise"/> above or below the start, with <paramref name="wide"/> free round each.</summary>
        public List<Vector3> Walk(Vector3 from, float step, float within, float rise, float wide)
        {
            Physics.SyncTransforms(); var seen = new Dictionary<Vector2Int, Vector3> { [Vector2Int.zero] = from }; var open = new Queue<Vector2Int>(); open.Enqueue(Vector2Int.zero); var all = new List<Vector3> { from }; int far = Mathf.RoundToInt(within / step);
            while (open.Count > 0)
            {
                Vector2Int at = open.Dequeue(); Vector3 was = seen[at];
                foreach (Vector2Int way in new[] { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down })
                {
                    Vector2Int to = at + way; if (seen.ContainsKey(to) || to.sqrMagnitude > far * far) continue;
                    var top = new Vector3(from.x + to.x * step, was.y + 1.6f, from.z + to.y * step); if (!Physics.Raycast(top, Vector3.down, out RaycastHit hit, 3.2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || hit.normal.y < 0.85f) continue;
                    if (Mathf.Abs(hit.point.y - was.y) > 0.9f || Mathf.Abs(hit.point.y - from.y) > rise || Physics.CheckCapsule(hit.point + Vector3.up * (wide + 0.1f), hit.point + Vector3.up * 1.5f, wide, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                    seen[to] = hit.point; open.Enqueue(to); all.Add(hit.point);
                }
            }
            return all;
        }

        /// <summary>A picture of the place in its own light, for looking at what was landed: Logs/minigames/(name).png.</summary>
        public void Picture(string name, Vector3 eye, Vector3 at, float fov = 50f)
        {
            if (!Application.isBatchMode) return;
            var go = new GameObject("picture");
            var c = go.AddComponent<Camera>();
            c.transform.position = eye; c.transform.LookAt(at);
            c.fieldOfView = fov; c.nearClipPlane = 0.05f; c.farClipPlane = 2000f;
            var d = go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            d.volumeLayerMask = 0; d.renderPostProcessing = false;
            var rt = new RenderTexture(1100, 700, 24);
            c.targetTexture = rt; c.Render(); c.Render();
            RenderTexture.active = rt;
            var t = new Texture2D(1100, 700, TextureFormat.RGB24, false);
            t.ReadPixels(new Rect(0, 0, 1100, 700), 0, 0); t.Apply();
            Directory.CreateDirectory("Logs/minigames");
            File.WriteAllBytes("Logs/minigames/" + name + ".png", t.EncodeToPNG());
            RenderTexture.active = null; c.targetTexture = null;
            Object.DestroyImmediate(go); Object.DestroyImmediate(rt); Object.DestroyImmediate(t);
        }

        /// <summary>Saves only when nothing failed, prints the report, and ends a batch run.</summary>
        private string _room;

        /// <summary>For a game whose script sits on top of its whole board: E lights up nothing instead of bits of it.</summary>
        public void NoOutline(GameObject on) => Set(on.AddComponent<InteractionVisualTarget>(), ("visual", Child("No outline", on.transform, on.transform.position, Quaternion.identity)));

        /// <summary>How many things light up when E points at this.</summary>
        public static int Outlined(MonoBehaviour b) => b.TryGetComponent(out InteractionVisualTarget v) && v.Visual != null ? v.Visual.GetComponentsInChildren<MeshRenderer>().Length : b.GetComponentsInChildren<MeshRenderer>().Length;

        /// <summary>The room on the sticker chart that this place counts as, as the game itself would say it.</summary>
        public static string RoomAt(Vector3 at)
        {
            foreach (ZoneBox z in Object.FindObjectsByType<ZoneBox>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) ZoneBox.Track(z, z.Id, z.GetComponent<BoxCollider>());
            foreach (ArrivalCard a in Object.FindObjectsByType<ArrivalCard>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) ZoneBox.Track(a, new SerializedObject(a).FindProperty("id").stringValue, a.GetComponent<BoxCollider>());
            ChartZone[] zones = Resources.Load<ObjectiveSet>("ObjectiveSet").zones; int scene = SceneManager.GetActiveScene().handle, i = ZoneBox.ZoneAt(at, scene, zones); if (i < 0) i = ZoneBox.Nearest(at, scene, zones);
            return i < 0 ? "nowhere" : zones[i].room;
        }

        /// <summary>A game must be found by the console's `game` command, and stand in the room its star is filed under.</summary>
        private void Guard()
        {
            if (Root == null || !IsGame(Root.name) || !Root.GetComponentsInChildren<MonoBehaviour>().Any(b => b is IInteractable)) return;
            Physics.SyncTransforms(); Component game = GameStops.All().FirstOrDefault(g => g.transform.root == Root);
            if (game == null) { Fail("the console's `game` command does not find it: it needs a MiniGameSession or the mark IMiniGameSpot"); return; }
            // the gold outline is drawn round everything under the thing E works on: a whole board under it lights up in bits
            foreach (MonoBehaviour b in Root.GetComponentsInChildren<MonoBehaviour>()) if (b is IInteractable && Outlined(b) > 12) { Fail($"{b.GetType().Name} on '{b.name}' has {Outlined(b)} things under it, all of them outlined when E works: put it on an empty child"); return; }
            if (_room == null) return;
            string here = RoomAt(game.transform.position + Vector3.up * 0.9f); if (!string.Equals(here.Trim(), _room.Trim(), System.StringComparison.OrdinalIgnoreCase)) Fail($"it stands in '{here}' but its star is filed under '{_room}'");
        }

        /// <summary>Lines, pads and lit squares lie flat on something: their shadows are never seen, so they cast none.</summary>
        public static int Flat(Transform root)
        {
            int n = 0; if (root != null) foreach (MeshRenderer r in root.GetComponentsInChildren<MeshRenderer>(true)) if (r.bounds.size.y < 0.12f && r.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off) { r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; n++; }
            return n;
        }

        /// <summary>The same for every mini game landed before.</summary>
        [MenuItem("Shift Jam/Mini Games/Flat parts cast no shadows")]
        public static void FlatAll()
        {
            var l = new MiniGameLanding("Flat"); Scene open = SceneManager.GetActiveScene(); if (!Application.isBatchMode && open.isDirty) { Debug.LogWarning("[Flat] NOT done: the open scene has unsaved changes."); return; }
            l.Scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single); int n = 0; foreach (GameObject g in l.Scene.GetRootGameObjects()) if (IsGame(g.name)) n += Flat(g.transform);
            l.Say(n + " flat parts cast no shadow any more"); l.Finish();
        }

        /// <summary>Every mini game gets the part that stops drawing it from far away, and says what that saves from some places.</summary>
        [MenuItem("Shift Jam/Mini Games/Not drawn from far away (D-0479)")]
        public static void FarAll()
        {
            var l = new MiniGameLanding("Far"); Scene open = SceneManager.GetActiveScene(); if (!Application.isBatchMode && open.isDirty) { Debug.LogWarning("[Far] NOT done: the open scene has unsaved changes."); return; }
            l.Scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single); var s = l.Settings<MiniGameFarSettings>(MiniGameFarSettings.ResourceName); var all = new List<MiniGameFar>();
            foreach (GameObject g in l.Scene.GetRootGameObjects()) if (IsGame(g.name)) { var far = g.GetComponent<MiniGameFar>(); all.Add(far != null ? far : g.AddComponent<MiniGameFar>()); }
            int whole = all.Sum(f => f.GetComponentsInChildren<Renderer>().Count(r => r.enabled)); l.Say($"{all.Count} games, {whole} parts drawn at once before");
            foreach (var (where, eye) in new[] { ("bedroom", new Vector3(0f, 20f, 0f)), ("hallway", new Vector3(110f, 10f, -165f)), ("playroom", new Vector3(480f, 20f, -140f)), ("living room", new Vector3(260f, -140f, -135f)), ("kitchen", new Vector3(590f, -140f, -135f)), ("garden", new Vector3(500f, -140f, 250f)), ("bedroom window", new Vector3(0f, 60f, 125f)) }) l.Say($"from the {where}: {all.Sum(f => f.Count(eye, s))}");
            foreach (MiniGameFar f in all) { Transform t = GameStops.All().Where(g => g.transform.root == f.transform).Select(g => g.transform).FirstOrDefault(); if (t != null && f.Count(t.position + Vector3.up * 6f, s) == 0 && f.GetComponentsInChildren<Renderer>().Length > 0) l.Fail(f.name + " would not be drawn while it is played"); }
            l.Finish();
        }

        public void Finish()
        {
            if (Ok && Root != null && IsGame(Root.name) && GameHomesLander.Home(Root)) Say("back in its home (D-0568)");
            if (Ok) Guard();
            if (Ok)
            {
                if (Root != null && Root.name.StartsWith("House ")) HouseFlickerLander.Apart(this, Root);   // the house's builders: no two faces in one plane (D-0567)
                Flat(Root); if (Root != null && IsGame(Root.name) && Root.GetComponent<MiniGameFar>() == null) Root.gameObject.AddComponent<MiniGameFar>();   // games only: the upstairs and the garage had it too, and were not drawn from the lawn (D-0562)
                EditorSceneManager.MarkSceneDirty(Scene);
                EditorSceneManager.SaveScene(Scene);
                AssetDatabase.SaveAssets();
            }
            Debug.Log(Tag + (Ok ? " LANDED and saved.\n" : " FAILED, nothing in the scene was saved.\n") + Log);
            if (!Ok) Failed = true;
            if (Application.isBatchMode && !Chained) EditorApplication.Exit(Ok ? 0 : 1);
        }
    }
}
#endif
