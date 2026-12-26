#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>The picture checks with the editor closed: Unity.exe -batchmode -executeMethod ShiftJam.CheckRun.FeetAndMenu (with graphics).
    /// Opens the game's scene, takes the pictures, saves nothing. Exit code 1 when one of them threw.</summary>
    internal static class CheckRun
    {
        private const string Game = "Assets/_Game/Scenes/Greybox.unity";

        internal static void FeetAndMenu()
        {
            int code = 0;
            EditorSceneManager.OpenScene(Game);
            foreach (Action check in new Action[] { FeetCheck.Run, MenuCheck.Run }) try { check(); } catch (Exception e) { Debug.LogException(e); code = 1; }
            EditorApplication.Exit(code);
        }
    }
}
#endif
