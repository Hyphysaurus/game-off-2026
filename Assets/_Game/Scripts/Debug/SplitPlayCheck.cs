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
    /// <summary>Plays the house for a few seconds in a hidden editor and writes what is there to
    /// Logs/scene-check/play.txt: the same before and after a split, or the split broke something. Batch only, without
    /// -quit: it closes the editor itself.</summary>
    [InitializeOnLoad]
    public static class SplitPlayCheck
    {
        private const string Flag = "ShiftJam.SplitPlayCheck";
        private static readonly List<string> Errors = new List<string>();
        private static int _frames;

        static SplitPlayCheck()
        {
            if (!SessionState.GetBool(Flag, false)) return;
            Application.logMessageReceived += Heard;
            EditorApplication.update += Tick;
        }

        public static void Run()
        {
            if (!Application.isBatchMode) return;
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/Greybox.unity", OpenSceneMode.Single);
            SessionState.SetBool(Flag, true);
            Application.logMessageReceived += Heard;
            EditorApplication.update += Tick;
            EditorApplication.isPlaying = true;
        }

        private static void Heard(string message, string stack, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) Errors.Add(message.Split('\n')[0]);
        }

        private static void Tick()
        {
            if (!EditorApplication.isPlaying || Time.realtimeSinceStartup < 1f || ++_frames < 300) return;
            EditorApplication.update -= Tick;
            SessionState.SetBool(Flag, false);

            Scene house = SceneManager.GetActiveScene();
            var report = new StringBuilder();
            report.AppendLine($"active scene {house.name}, loaded scenes {SceneManager.sceneCount}");
            report.AppendLine($"roots {house.GetRootGameObjects().Count(g => g.name != "House Parts")}");
            report.AppendLine($"street root in the house {house.GetRootGameObjects().Any(g => g.name == "Street (D-0583)")}");
            report.AppendLine($"map rooms {MapRoom.All.Count}");
            report.AppendLine($"renderers {Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length}");
            report.AppendLine($"warp points {Object.FindObjectsByType<WarpPoint>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length}");
            int zone = ZoneBox.ZoneAt(new Vector3(1900f, -130f, 300f), house.handle, Objectives.Set.zones);
            report.AppendLine($"zone in the street: {(zone < 0 ? "none" : Objectives.Set.zones[zone].id)}");
            report.AppendLine($"errors {Errors.Count}");
            foreach (IGrouping<string, string> e in Errors.GroupBy(x => x).OrderBy(g => g.Key)) report.AppendLine($"  {e.Count()} x {e.Key}");

            Directory.CreateDirectory("Logs/scene-check");
            File.WriteAllText("Logs/scene-check/play.txt", report.ToString());
            EditorApplication.Exit(0);
        }
    }
}
#endif
