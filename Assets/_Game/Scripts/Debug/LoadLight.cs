#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ShiftJam
{
    /// <summary>
    /// D-0616, his "optimize performance, especially on loading". Two things that made every load longer:
    /// - Gaia's terrain painting tools stand in the house scene. Starting them took 3.7 s and the game never uses them. They are taken
    ///   out of the copy a build gets, and asleep while Play is on (Unity wakes a scene's things before it hands Play's copy to
    ///   OnProcessScene, so there they are put to sleep before it is made). The saved scene keeps them as they are.
    /// - Sounds were unpacked one by one while the game waited (1.2 s). They load beside it now, and long ones are read as they play.
    ///   The bought packs are not in git, so a fresh import of one loses this: every build sets it again (as BotFloorMeshes does).
    /// What and how: Data/LoadSettings.
    /// </summary>
    public sealed class LoadLight : IProcessSceneWithReport, IPreprocessBuildWithReport
    {
        private const string Tag = "[LoadLight]";
        public int callbackOrder => -100;

        private static LoadSettings Settings()
        {
            string guid = AssetDatabase.FindAssets("t:LoadSettings").FirstOrDefault();
            return guid == null ? null : AssetDatabase.LoadAssetAtPath<LoadSettings>(AssetDatabase.GUIDToAssetPath(guid));
        }

        // ------------------------------------------------------------------ the scene without its tools

        public void OnProcessScene(Scene scene, BuildReport report)
        {
            if (report != null) foreach (GameObject tool in Tools(scene)) Object.DestroyImmediate(tool);
        }

        private static List<GameObject> Tools(Scene scene)
        {
            var found = new List<GameObject>(); LoadSettings s = Settings(); if (s == null || !s.leaveOutTools) return found;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (!s.tools.Contains(root.name)) continue;
                Component own = root.GetComponentsInChildren<Component>(true).FirstOrDefault(NotATool);
                if (own != null) Debug.LogWarning($"{Tag} {root.name} stays: {own.name} has a {own.GetType().Name}, so it is more than a tool.", root); else found.Add(root);
            }
            return found;
        }

        private const string Slept = "ShiftJam.LoadLight.Slept";   // what was put to sleep, by its own id, so that only that wakes again

        [InitializeOnLoadMethod]
        private static void Listen() => EditorApplication.playModeStateChanged += now =>
        {
            if (now == PlayModeStateChange.ExitingEditMode)
            {
                var slept = new List<string>();
                for (int i = 0; i < SceneManager.sceneCount; i++)
                {
                    Scene scene = SceneManager.GetSceneAt(i); if (!scene.isLoaded) continue;
                    foreach (GameObject tool in Tools(scene)) if (tool.activeSelf) { slept.Add(GlobalObjectId.GetGlobalObjectIdSlow(tool).ToString()); tool.SetActive(false); }   // no Undo: the scene does not count as changed
                }
                SessionState.SetString(Slept, string.Join("|", slept));
            }
            else if (now == PlayModeStateChange.EnteredEditMode)
            {
                foreach (string id in SessionState.GetString(Slept, "").Split('|'))
                    if (GlobalObjectId.TryParse(id, out GlobalObjectId was) && GlobalObjectId.GlobalObjectIdentifierToObjectSlow(was) is GameObject tool) tool.SetActive(true);
                SessionState.EraseString(Slept);
            }
        };

        private static bool NotATool(Component c) => c is Renderer or Collider or Light or AudioSource or Camera or Terrain || (c != null && c.GetType().Assembly == typeof(LoadSettingsUser).Assembly);
        private abstract class LoadSettingsUser { }   // stands for the game's own scripts

        // ------------------------------------------------------------------ the sounds

        public void OnPreprocessBuild(BuildReport report) => Sounds();

        [MenuItem("Shift Jam/Performance/Load Sounds In The Background (D-0616)")]
        public static void SoundsMenu() => Sounds();

        /// <summary>Every sound a build takes along gets its way of loading. Returns how many were changed.</summary>
        public static int Sounds()
        {
            LoadSettings s = Settings(); if (s == null || !s.soundsInBackground) return 0;
            var from = new List<string>(EditorBuildSettings.scenes.Where(x => x.enabled).Select(x => x.path));
            from.AddRange(AssetDatabase.GetAllAssetPaths().Where(p => p.StartsWith("Assets/") && p.Contains("/Resources/")));
            string[] sounds = AssetDatabase.GetDependencies(from.ToArray(), true).Where(p => AssetDatabase.GetMainAssetTypeAtPath(p) == typeof(AudioClip)).ToArray();
            var changed = new List<string>(); int streamed = 0;
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (string path in sounds)
                {
                    if (AssetImporter.GetAtPath(path) is not AudioImporter importer) continue;
                    var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path); if (clip == null) continue;
                    AudioImporterSampleSettings how = importer.defaultSampleSettings; bool stream = clip.length >= s.streamFrom;
                    if (stream) streamed++;
                    bool right = stream ? how.loadType == AudioClipLoadType.Streaming : importer.loadInBackground && (how.loadType == AudioClipLoadType.Streaming || how.preloadAudioData);
                    if (right) continue;
                    if (stream) how.loadType = AudioClipLoadType.Streaming; else { importer.loadInBackground = true; how.preloadAudioData = true; }
                    importer.defaultSampleSettings = how; importer.SaveAndReimport(); changed.Add(System.IO.Path.GetFileName(path));
                }
            }
            finally { AssetDatabase.StopAssetEditing(); }
            Debug.Log($"{Tag} {sounds.Length} sounds, {streamed} read as they play, {changed.Count} set now{(changed.Count > 0 ? ": " + string.Join(", ", changed) : "")}.");
            return changed.Count;
        }
    }
}
#endif
