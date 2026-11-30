#if UNITY_EDITOR
using System;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace ShiftJam
{
    /// <summary>Additive, repeat-safe course setup. Never saves the user's open scene or rebuilds existing furniture.</summary>
    public static class BedsideBookRunBuilder
    {
        public const string PrefabPath = "Assets/_Game/Prefabs/Flat/BedsideBookRun.prefab";
        private const string Paper = "Assets/_Imports/ithappy/Playroom/Prefabs/Paper/";
        private const string RootName = "Bedside Book Run";
        private static void Set(Object target, string name, object value)
        {
            var so = new SerializedObject(target); var p = so.FindProperty(name);
            if (p == null) throw new InvalidOperationException(target.name + " has no field " + name);
            if (value is Object obj) p.objectReferenceValue = obj;
            else if (value is Vector3 v) p.vector3Value = v;
            else if (value is bool b) p.boolValue = b;
            else if (value is float f) p.floatValue = f;
            else if (value is int i) p.intValue = i;
            else if (value is string s) p.stringValue = s;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        [MenuItem("Shift Jam/Flat/Add Bedside Book Run")]
        public static void Menu() => Debug.Log(Build());

        public static string Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating)
                throw new InvalidOperationException("Wait until the editor is idle and Play Mode is stopped.");
            Scene scene = SceneManager.GetActiveScene();
            if (scene.name != "Greybox") throw new InvalidOperationException("Open Greybox; this builder never switches scenes.");
            var all = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToArray();
            if (all.Any(t => t.name == RootName)) return "Bedside Book Run already exists; left unchanged.";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) != null)
                throw new InvalidOperationException("The saved course prefab already exists. Place that prefab rather than overwrite it.");
            var hall = all.FirstOrDefault(t => t.name == "FlatZone_Hall");
            var templates = hall != null ? hall.GetComponentsInChildren<FlatLetter>(true) : Array.Empty<FlatLetter>();
            if (templates.Length != 5) throw new InvalidOperationException("Expected five existing hallway letter templates.");
            foreach (var path in new[] { Paper + "Book_01.prefab", Paper + "Book_02.prefab", Paper + "Book_03.prefab", FlatPieces.RiftInPath, FlatPieces.RiftOutPath })
                if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) throw new InvalidOperationException("Missing " + path);
            Physics.SyncTransforms();
            var blockers = Physics.OverlapBox(new Vector3(18, 4.6f, 32), new Vector3(36, 4.5f, 3.5f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
            if (blockers.Length > 0) throw new InvalidOperationException("Proposed course overlaps: " + string.Join(", ", blockers.Select(c => c.name).Distinct()));

            int group = Undo.GetCurrentGroup(); Undo.SetCurrentGroupName("Add Bedside Book Run");
            var root = new GameObject(RootName);
            SceneManager.MoveGameObjectToScene(root, scene);
            root.transform.position = new Vector3(50, 0, 32);
            Undo.RegisterCreatedObjectUndo(root, "Add Bedside Book Run");
            var zoneGo = new GameObject("FlatZone_BedsideBooks"); zoneGo.transform.SetParent(root.transform, false);
            var zone = zoneGo.AddComponent<FlatZone>();
            var lane = new GameObject("Lane").transform; lane.SetParent(zoneGo.transform, false);
            Set(zone, "lane", lane); // +Z points to the camera, so screen-right runs west across the bedroom.
            Set(zone, "centre", new Vector3(-31, 5, 0)); Set(zone, "size", new Vector3(66, 14, 7));
            Set(zone, "railStart", 0f); Set(zone, "railEnd", 62f);
            Set(zone, "floor", -0.5f); Set(zone, "ceiling", 13f);
            Set(zone, "requireEntrance", true); Set(zone, "toyOnly", true);
            Set(zone, "card", "BEDSIDE BOOK RUN"); Set(zone, "clearText", "BACK TO THE BEDROOM");
            Set(zone, "allFoundText", ""); Set(zone, "allFoundCharges", 1);
            var fill = new GameObject("Course fill").AddComponent<Light>(); fill.transform.SetParent(zoneGo.transform, false);
            fill.type = LightType.Point; fill.color = new Color(1, 0.86f, 0.68f); fill.range = 25; fill.intensity = 0;
            fill.shadows = LightShadows.None; Set(zone, "fill", fill);

            var props = new GameObject("Books and bridges").transform; props.SetParent(zoneGo.transform, false);
            Piece(props, "Book step 1", Paper + "Book_01.prefab", 5, 1, new Vector3(5, 1, 4));
            Piece(props, "Book step 2", Paper + "Book_02.prefab", 9, 2, new Vector3(4, 2, 4));
            Piece(props, "Book step 3", Paper + "Book_03.prefab", 13, 3.2f, new Vector3(4, 3.2f, 4));
            Piece(props, "Ruler bridge", "Assets/_Imports/ithappy/Playroom/Prefabs/Stationery/Ruler_01.prefab", 20, 3.2f, new Vector3(10, 0.25f, 3.2f));
            Piece(props, "Lower recovery book", Paper + "Book_01.prefab", 21, 0.3f, new Vector3(12, 0.3f, 4));
            Piece(props, "Recovery step 1", Paper + "Book_02.prefab", 25.6f, 1, new Vector3(1.2f, 1, 4));
            Piece(props, "Recovery step 2", Paper + "Book_03.prefab", 26.9f, 2, new Vector3(1.4f, 2, 4));
            Piece(props, "Gap landing book", Paper + "Book_02.prefab", 30, 3.2f, new Vector3(4, 3.2f, 4));
            Piece(props, "Down step", Paper + "Book_01.prefab", 34, 2.1f, new Vector3(4, 2.1f, 4));
            Piece(props, "Bookmark ledge", Paper + "Book_03.prefab", 40, 1, new Vector3(8, 1, 4));
            Piece(props, "Final book", Paper + "Book_02.prefab", 55, 0.7f, new Vector3(8, 0.7f, 4));

            var entrance = Gate(zone, FlatPieces.RiftInPath, "Entrance", -2.5f, Vector3.left, FlatGate.Role.Entrance);
            var exit = Gate(zone, FlatPieces.RiftOutPath, "Exit", 62, Vector3.forward, FlatGate.Role.Exit);
            // No return teleport: walking past this optional branch's exit should not unexpectedly move the player.
            var letters = new[] { new Vector3(-6, 2.1f, 0), new Vector3(-13, 6.1f, 0), new Vector3(-21, 1.25f, 0), new Vector3(-40, 2.1f, 0), new Vector3(-55, 1.8f, 0) };
            for (int i = 0; i < 5; i++)
            {
                var source = templates.First(t => new SerializedObject(t).FindProperty("index").intValue == i);
                var letter = Object.Instantiate(source.gameObject, zoneGo.transform); letter.name = "Letter_" + FlatLetter.Word[i];
                letter.transform.localPosition = letters[i]; letter.transform.localRotation = Quaternion.identity;
                Set(letter.GetComponent<FlatLetter>(), "zone", zone);
            }
            var controller = root.AddComponent<BedsideBookRun>(); Set(controller, "zone", zone);
            var cs = new SerializedObject(controller); var gates = cs.FindProperty("entrances"); gates.arraySize = 2;
            gates.GetArrayElementAtIndex(0).objectReferenceValue = entrance; gates.GetArrayElementAtIndex(1).objectReferenceValue = exit;
            cs.ApplyModifiedPropertiesWithoutUndo();
            // Persist our course independently. The user's current refactor stays unsaved in their open scene.
            PrefabUtility.SaveAsPrefabAssetAndConnect(root, PrefabPath, InteractionMode.AutomatedAction);
            var set = AssetDatabase.LoadAssetAtPath<ObjectiveSet>("Assets/_Game/Resources/ObjectiveSet.asset");
            bool savedStar = false;
            if (set != null && !set.stars.Any(s => s.id == "bedside-books"))
            {
                bool wasDirty = EditorUtility.IsDirty(set); Undo.RecordObject(set, "Add bedside course star");
                set.stars = set.stars.Concat(new[] { new ObjectiveStar { id = "bedside-books", title = "Bedside Book Run", room = "Bedroom", doneWhen = Array.Empty<ObjectiveRule>() } }).ToArray();
                EditorUtility.SetDirty(set); if (!wasDirty) { AssetDatabase.SaveAssetIfDirty(set); savedStar = true; }
            }
            EditorSceneManager.MarkSceneDirty(scene); Undo.CollapseUndoOperations(group);
            return $"Added {RootName} at (50,0,32), westward to (-12,0,32). Saved prefab {PrefabPath}. Five letters, 11 fitted props, two optional rifts. Star asset saved={savedStar}. Open scene NOT saved; existing unsaved edits preserved.";
        }

        private static GameObject Gate(FlatZone zone, string path, string name, float along, Vector3 facing, FlatGate.Role role)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path), zone.transform);
            go.name = name; go.transform.localPosition = new Vector3(-along, 0, 0); go.transform.rotation = Quaternion.LookRotation(facing);
            var gate = go.GetComponent<FlatGate>(); Set(gate, "zone", zone); Set(gate, "role", (int)role);
            var so = new SerializedObject(gate); so.FindProperty("link").objectReferenceValue = null; so.ApplyModifiedPropertiesWithoutUndo();
            var box = go.GetComponent<BoxCollider>(); box.isTrigger = true; box.center = new Vector3(0, 2, 0);
            box.size = role == FlatGate.Role.Entrance ? new Vector3(5, 4, 1.2f) : new Vector3(1.2f, 4, 5);
            return go;
        }
        private static void Piece(Transform parent, string name, string path, float along, float top, Vector3 size)
        {
            var wrapper = new GameObject(name); wrapper.transform.SetParent(parent, false);
            wrapper.transform.localPosition = new Vector3(-along, top - size.y * 0.5f, 0);
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path); if (asset == null) throw new InvalidOperationException(path);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(asset, wrapper.transform);
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            foreach (var c in model.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            foreach (var rb in model.GetComponentsInChildren<Rigidbody>(true)) Object.DestroyImmediate(rb);
            var rr = model.GetComponentsInChildren<Renderer>();
            Bounds b = rr[0].bounds; foreach (var r in rr) b.Encapsulate(r.bounds);
            model.transform.localScale = Vector3.Scale(model.transform.localScale, new Vector3(size.x / b.size.x, size.y / b.size.y, size.z / b.size.z));
            b = rr[0].bounds; foreach (var r in rr) b.Encapsulate(r.bounds);
            model.transform.position += wrapper.transform.position - b.center;
            wrapper.AddComponent<BoxCollider>().size = size;
        }
    }
}
#endif
