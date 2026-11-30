#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace ShiftJam
{
    /// <summary>
    /// Wires and checks the game's views (D-0276). Menus under Shift Jam > Views:
    /// - Make View Roles: Data/Views/Gameplay (0) and Title (100), each exclusive; a role that is there is left as it is.
    /// - Make Title Stage: Resources/Titles/TitleStage (a base camera, a listener, a ViewSource of the Title role, a
    ///   TitleStage); made again each run.
    /// - Wire Open Scenes: every ShoulderCamera gets a ViewSource of the Gameplay role and its own listener as ears; a
    ///   scene with a player whose rig is switched off has it switched on. Marked changed, not saved (Ctrl+S keeps it).
    /// - Wire Everything: roles, the title stage, the online hub camera prefab, and every build scene (opened, wired,
    ///   saved and closed; an open scene with unsaved changes of its own is wired and left for Ctrl+S).
    /// - Check Open Scenes: reports, changes nothing.
    /// Every save of a scene is checked too: a scene with a player and no switched-on view of a role, or a camera that
    /// would draw with the game without a ViewSource (a tool's fly camera left on), logs an error.
    /// </summary>
    [InitializeOnLoad]
    public static class ViewWiring
    {
        private const string Tag = "[Views]";
        private const string RolesFolder = "Assets/_Game/Data/Views";
        private const string StagePrefab = "Assets/_Game/Resources/" + TitleStage.PrefabPath + ".prefab";
        private const string HubCameraPrefab = "Assets/_Game/Prefabs/Net/HubCamera.prefab";
        private const string GameplayRole = "Gameplay", TitleRole = "Title";

        static ViewWiring()
        {
            EditorSceneManager.sceneSaving -= OnSaving;
            EditorSceneManager.sceneSaving += OnSaving;
        }

        private static void OnSaving(Scene scene, string path)
        {
            foreach (string line in Check(scene))
                if (line.StartsWith("ERROR")) Debug.LogError($"{Tag} {scene.name}: {line}");
        }

        // ------------------------------------------------------------------ menus

        [MenuItem("Shift Jam/Views/Make View Roles")]
        public static void MakeRolesMenu() { Roles(out string made); Debug.Log($"{Tag} roles: {made}"); }

        [MenuItem("Shift Jam/Views/Make Title Stage")]
        public static void MakeTitleStageMenu() => Debug.Log(MakeTitleStage());

        [MenuItem("Shift Jam/Views/Wire Open Scenes")]
        public static void WireOpenMenu()
        {
            var b = new StringBuilder();
            for (int i = 0; i < SceneManager.sceneCount; i++) b.Append(Wire(SceneManager.GetSceneAt(i)));
            Debug.Log(b.ToString());
        }

        [MenuItem("Shift Jam/Views/Wire Everything")]
        public static void WireEverythingMenu() => Debug.Log(WireEverything());

        [MenuItem("Shift Jam/Views/Check Open Scenes")]
        public static void CheckMenu()
        {
            var b = new StringBuilder();
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene s = SceneManager.GetSceneAt(i);
                foreach (string line in Check(s)) b.AppendLine($"{Tag} {s.name}: {line}");
            }
            Debug.Log(b.Length > 0 ? b.ToString() : $"{Tag} open scenes: all views in order.");
        }

        /// <summary>Roles, the title stage, the hub camera, every build scene. Returns the report.</summary>
        public static string WireEverything()
        {
            var b = new StringBuilder();
            Roles(out string made);
            b.AppendLine($"{Tag} roles: {made}");
            b.AppendLine(MakeTitleStage());
            b.AppendLine(WirePrefab(HubCameraPrefab));
            var loaded = new HashSet<string>();
            for (int i = 0; i < SceneManager.sceneCount; i++) loaded.Add(SceneManager.GetSceneAt(i).path);
            foreach (EditorBuildSettingsScene entry in EditorBuildSettings.scenes)
            {
                if (!entry.enabled || string.IsNullOrEmpty(entry.path)) continue;
                if (loaded.Contains(entry.path))
                {
                    Scene open = SceneManager.GetSceneByPath(entry.path);
                    bool hadOwnChanges = open.isDirty;
                    b.Append(Wire(open));
                    if (hadOwnChanges) b.AppendLine($"{Tag} {open.name}: open with unsaved changes of its own: wired, NOT saved (Ctrl+S keeps it).");
                    else b.AppendLine($"{Tag} {open.name}: saved {EditorSceneManager.SaveScene(open)}.");
                    continue;
                }
                Scene scene = EditorSceneManager.OpenScene(entry.path, OpenSceneMode.Additive);
                b.Append(Wire(scene));
                b.AppendLine($"{Tag} {scene.name}: saved {EditorSceneManager.SaveScene(scene)}.");
                EditorSceneManager.CloseScene(scene, true);
            }
            return b.ToString();
        }

        // ------------------------------------------------------------------ roles and the title stage

        private struct RoleSet { public ViewRole gameplay, title; }

        private static RoleSet Roles(out string made)
        {
            Directory.CreateDirectory(RolesFolder);
            var names = new List<string>();
            RoleSet r;
            r.gameplay = Role(GameplayRole, 0, true, names);
            r.title = Role(TitleRole, 100, true, names);
            made = names.Count == 0 ? "both there (left as they are)" : "made " + string.Join(", ", names);
            return r;
        }

        private static ViewRole Role(string name, int priority, bool exclusive, List<string> made)
        {
            string path = $"{RolesFolder}/{name}.asset";
            var role = AssetDatabase.LoadAssetAtPath<ViewRole>(path);
            if (role != null) return role;
            role = ScriptableObject.CreateInstance<ViewRole>();
            role.SetUp(priority, exclusive);
            AssetDatabase.CreateAsset(role, path);
            AssetDatabase.SaveAssets();
            made.Add($"{name} ({priority}{(exclusive ? ", exclusive" : "")})");
            return role;
        }

        public static string MakeTitleStage()
        {
            RoleSet roles = Roles(out _);
            var go = new GameObject("TitleStage");
            try
            {
                var cam = go.AddComponent<Camera>();
                cam.clearFlags = CameraClearFlags.Skybox;
                cam.fieldOfView = 60f;
                cam.nearClipPlane = 0.3f;
                cam.farClipPlane = 5000f;
                var data = cam.GetUniversalAdditionalCameraData();
                data.renderType = CameraRenderType.Base;
                data.renderPostProcessing = true;
                var ears = go.AddComponent<AudioListener>();
                var source = go.AddComponent<ViewSource>();
                source.Configure(roles.title, ears);
                go.AddComponent<TitleStage>();
                Directory.CreateDirectory(Path.GetDirectoryName(StagePrefab));
                PrefabUtility.SaveAsPrefabAsset(go, StagePrefab, out bool ok);
                return $"{Tag} title stage: {StagePrefab} {(ok ? "made" : "NOT made")} (base camera, listener, Title view, TitleStage; it takes the lens and post of the view it stands in for when it rises).";
            }
            finally { Object.DestroyImmediate(go); }
        }

        // ------------------------------------------------------------------ wiring

        private static string WirePrefab(string path)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) return $"{Tag} {path}: not there, skipped.";
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var b = new StringBuilder();
                RoleSet roles = Roles(out _);
                foreach (ShoulderCamera rig in root.GetComponentsInChildren<ShoulderCamera>(true)) b.Append(WireRig(rig, roles, path));
                PrefabUtility.SaveAsPrefabAsset(root, path);
                return b.Length > 0 ? b.ToString().TrimEnd() : $"{Tag} {path}: no rig in it.";
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        /// <summary>Wires every rig of <paramref name="scene"/>; marks it changed when anything changed. Returns the report.</summary>
        public static string Wire(Scene scene)
        {
            var b = new StringBuilder();
            if (!scene.IsValid() || !scene.isLoaded) return b.ToString();
            RoleSet roles = Roles(out _);
            bool hasPlayer = false;
            var rigs = new List<ShoulderCamera>();
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                rigs.AddRange(root.GetComponentsInChildren<ShoulderCamera>(true));
                if (root.GetComponentInChildren<PlayerMotor>(true) != null) hasPlayer = true;
            }
            foreach (ShoulderCamera rig in rigs)
            {
                b.Append(WireRig(rig, roles, scene.name));
                if (hasPlayer && !rig.gameObject.activeInHierarchy)
                {
                    Undo.RecordObject(rig.gameObject, "Switch the game's camera on");
                    rig.gameObject.SetActive(true);
                    b.AppendLine($"{Tag} {scene.name}: SWITCHED ON the game's camera {PathOf(rig.transform)} (it was off{(rig.gameObject.activeInHierarchy ? "" : "; a parent is still off")}).");
                }
            }
            if (rigs.Count == 0) b.AppendLine($"{Tag} {scene.name}: no camera rig in it.");
            foreach (string line in Check(scene)) b.AppendLine($"{Tag} {scene.name}: {line}");
            EditorSceneManager.MarkSceneDirty(scene);
            return b.ToString();
        }

        private static string WireRig(ShoulderCamera rig, RoleSet roles, string where)
        {
            bool added = false;
            if (!rig.TryGetComponent(out ViewSource source)) { source = Undo.AddComponent<ViewSource>(rig.gameObject); added = true; }
            rig.TryGetComponent(out AudioListener ears);
            var so = new SerializedObject(source);
            SerializedProperty role = so.FindProperty("role"), earsProp = so.FindProperty("ears");
            string was = role.objectReferenceValue != null ? role.objectReferenceValue.name : "none";
            if (role.objectReferenceValue == null) role.objectReferenceValue = roles.gameplay;
            if (earsProp.objectReferenceValue == null && ears != null) earsProp.objectReferenceValue = ears;
            bool changed = so.ApplyModifiedProperties();
            string state = added ? "ViewSource added" : changed ? "ViewSource set" : "already wired";
            return $"{Tag} {where}: {PathOf(rig.transform)}: {state} (role {(source.Role != null ? source.Role.name : "NONE")}{(was != "none" && was != (source.Role != null ? source.Role.name : "") ? ", was " + was : "")}; ears {(source.Ears != null ? "its listener" : "none")}).\n";
        }

        // ------------------------------------------------------------------ checks

        /// <summary>What is wrong with <paramref name="scene"/>'s views: lines starting "ERROR" or "WARNING". Empty: all good.</summary>
        public static List<string> Check(Scene scene)
        {
            var lines = new List<string>();
            if (!scene.IsValid() || !scene.isLoaded) return lines;
            bool hasPlayer = false, liveView = false;
            var cameras = new List<Camera>();
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.GetComponentInChildren<PlayerMotor>(true) != null) hasPlayer = true;
                cameras.AddRange(root.GetComponentsInChildren<Camera>(true));
            }
            foreach (Camera cam in cameras)
            {
                bool on = cam.gameObject.activeInHierarchy;
                cam.TryGetComponent(out ViewSource source);
                var data = cam.GetUniversalAdditionalCameraData();
                bool overlay = data != null && data.renderType == CameraRenderType.Overlay;
                if (source != null)
                {
                    if (source.Role == null) lines.Add($"ERROR {PathOf(cam.transform)} has a ViewSource with no role (Shift Jam > Views > Wire Open Scenes).");
                    else if (on && source.enabled) liveView = true;
                    continue;
                }
                if (overlay || !on || !cam.enabled || cam.targetTexture != null) continue;
                bool editorOnly = false;
                for (Transform t = cam.transform; t != null && !editorOnly; t = t.parent) editorOnly = t.CompareTag("EditorOnly");
                lines.Add($"ERROR {PathOf(cam.transform)} is a camera switched on with no ViewSource: it draws with the game{(editorOnly ? "" : " and ships in a build")}. Switch it off (a tool's camera), or give it a ViewSource and a role.");
            }
            if (hasPlayer && !liveView) lines.Add("ERROR the scene has a player but no switched-on view with a role: nothing shows the game (Shift Jam > Views > Wire Open Scenes).");
            return lines;
        }

        private static string PathOf(Transform t) => t.parent != null ? PathOf(t.parent) + "/" + t.name : t.name;
    }
}
#endif
