#if UNITY_EDITOR
using Playtest;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ShiftJam
{
    /// <summary>
    /// Something to try against the cramped feeling at life size (D-0634): walls the camera looks through. In Play F11 flips it on the spot, so the same
    /// place can be felt both ways; the menu Shift Jam > Try has the same tick. Editor only: a build does not know it. (A smaller life size was tried here
    /// too, and turned down.)
    /// </summary>
    public sealed class RoomTry : MonoBehaviour
    {
        private const string Walls = "Shift Jam/Try/See-Through Walls (F11 in Play)", WallsKey = "ShiftJam.TryThroughWalls";

        [MenuItem(Walls)]
        private static void Flip()
        {
            EditorPrefs.SetBool(WallsKey, !EditorPrefs.GetBool(WallsKey, false)); if (!EditorApplication.isPlaying) return;
            Use(); string now = $"walls {(ShoulderCamera.TryThroughWalls ? "see-through" : "as they were")}"; Toasts.Say(now, SayStyle.Default, "Try"); PlayLog.Tell("try: " + now);
        }
        [MenuItem(Walls, true)] private static bool Tick() { Menu.SetChecked(Walls, EditorPrefs.GetBool(WallsKey, false)); return true; }

        private static void Use() => ShoulderCamera.TryThroughWalls = EditorPrefs.GetBool(WallsKey, false);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Begin()
        {
            EditorApplication.playModeStateChanged -= Changed; if (Application.isBatchMode) return; EditorApplication.playModeStateChanged += Changed; Use();
            var go = new GameObject("Room Try") { hideFlags = HideFlags.HideAndDontSave }; DontDestroyOnLoad(go); go.AddComponent<RoomTry>();
        }

        private static void Changed(PlayModeStateChange to)   // the builders and the next Play start clean
        {
            if (to != PlayModeStateChange.EnteredEditMode) return; ShoulderCamera.TryThroughWalls = false;
            foreach (RoomTry r in Resources.FindObjectsOfTypeAll<RoomTry>()) DestroyImmediate(r.gameObject);
        }

        private void Update()
        {
            Keyboard k = Keyboard.current; if (k == null || DebugConsole.IsOpen) return;
            if (k.f11Key.wasPressedThisFrame) Flip();
        }
    }
}
#endif
