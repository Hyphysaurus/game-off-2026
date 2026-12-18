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

        /// <summary>Several landers in one headless run, one after the other: -landers HoopLander,ArcadeLander. Each opens and saves
        /// the scene by itself, so one that fails does not stop the rest; the run then ends with an error.</summary>
        public static void RunSeveral()
        {
            Chained = true; Failed = false;
            string[] args = System.Environment.GetCommandLineArgs();
            int at = System.Array.IndexOf(args, "-landers");
            foreach (string name in at < 0 ? new string[0] : args[at + 1].Split(','))
            {
                var land = typeof(MiniGameLanding).Assembly.GetType("ShiftJam." + name)?.GetMethod("Land");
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
            Scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            foreach (GameObject old in Scene.GetRootGameObjects().Where(g => g.name == rootName).ToList()) Object.DestroyImmediate(old);
            Root = new GameObject(rootName).transform;
            All = Scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToList();
            Physics.SyncTransforms();
            return true;
        }

        public void Say(string line) => Log.AppendLine(Tag + " " + line);
        public void Fail(string line) { Ok = false; Log.AppendLine(Tag + " FAILED: " + line); }
        public bool Check(bool good, string what) { if (good) Say("ok: " + what); else Fail(what); return good; }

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
            var set = Resources.Load<ObjectiveSet>("ObjectiveSet");
            if (set == null) { Fail("no ObjectiveSet"); return; }
            var so = new SerializedObject(set);
            SerializedProperty stars = so.FindProperty("stars");
            for (int i = 0; i < stars.arraySize; i++) if (stars.GetArrayElementAtIndex(i).FindPropertyRelative("id").stringValue == id) return;
            stars.arraySize++;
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
            if (Physics.Raycast(from, Vector3.down, out RaycastHit hit, reach, ~0, QueryTriggerInteraction.Ignore)) return hit.point.y;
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

        public static Bounds Box(Transform t)
        {
            Renderer[] rs = t.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(t.position, Vector3.zero);
            Bounds b = rs[0].bounds;
            foreach (Renderer r in rs) b.Encapsulate(r.bounds);
            return b;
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
        public void Finish()
        {
            if (Ok)
            {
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
