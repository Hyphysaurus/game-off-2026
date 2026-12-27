using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ShiftJam
{
    /// <summary>
    /// A built player started with -smoketest (D-0040) opens every scene in the build for a few seconds each, counts the
    /// errors and exceptions each one logs, writes one "[smoke]" line per scene to the player log, and quits: exit code 0
    /// when nothing went wrong, 1 when anything did. Does nothing without the flag, so it is safe in every build.
    /// Run: SHIFTBOX.exe -batchmode -smoketest -logFile smoke.log
    /// </summary>
    public sealed class SmokeRun : MonoBehaviour
    {
        private const float SecondsPerScene = 6f;
        private int _errors;
        private string _first;

        internal static bool Asked => Array.IndexOf(Environment.GetCommandLineArgs(), "-smoketest") >= 0;

        /// <summary>Silent before the first scene wakes: a hidden check must never play the rooms on his speakers.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Mute()
        {
            if (!Asked) return;
            AudioListener.volume = 0f;
            // D-0616: the first scene comes as neither Single nor Additive (2 in a build, 4 in the editor); the log keeps an eye on it
            SceneManager.sceneLoaded += (scene, mode) => Debug.Log($"[smoke] '{scene.name}' loaded as {mode} ({(int)mode})");
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Begin()
        {
            if (!Asked) return;
            var go = new GameObject("Smoke run");
            DontDestroyOnLoad(go);
            go.AddComponent<SmokeRun>();
        }

        private void OnEnable() => Application.logMessageReceived += Count;
        private void OnDisable() => Application.logMessageReceived -= Count;

        private void Count(string text, string trace, LogType type)
        {
            if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
            _errors++;
            if (_first == null) _first = text.Split('\n')[0];
        }

        private IEnumerator Start()
        {
            int total = 0;
            // D-0616: how long the first scene took to come up and its longest frame after, to hold one version against another
            float ready = Time.realtimeSinceStartup, longest = 0f;
            for (int f = 0; f < 60; f++) { yield return null; longest = Mathf.Max(longest, Time.unscaledDeltaTime); }
            Debug.Log($"[smoke] load: first scene up {ready:0.0} s after the start, longest frame after it {longest:0.00} s");
            for (int i = 0; i < SceneManager.sceneCountInBuildSettings; i++)
            {
                if (i > 0)
                {
                    if (SceneUtility.GetScenePathByBuildIndex(i).Contains(HouseParts.Folder)) continue;   // a part of the house: loaded with it, never alone
                    AsyncOperation load = SceneManager.LoadSceneAsync(i);
                    while (load != null && !load.isDone) yield return null;
                }
                float until = Time.realtimeSinceStartup + SecondsPerScene;
                int frames = 0;
                while (Time.realtimeSinceStartup < until) { frames++; yield return null; }
                Debug.Log($"[smoke] scene {i} '{SceneManager.GetActiveScene().name}': {frames} frames, {_errors} errors" +
                          (_first != null ? $", first: {_first}" : ""));
                total += _errors;
                _errors = 0;
                _first = null;
            }
            Debug.Log($"[smoke] DONE: {SceneManager.sceneCountInBuildSettings} scenes, {total} errors");
            Application.Quit(total > 0 ? 1 : 0);
        }
    }
}
