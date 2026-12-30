#if UNITY_EDITOR
using Playtest;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ShiftJam
{
    /// <summary>
    /// The Device Lab's moves in the main game, to try them there (his "can i test this in the main game now", D-0624). A tick in the menu, off until it
    /// is set: Shift Jam / Device Lab / Try The Moves In The Game. Only in the editor, never in a build, and the player's prefab stays as it is. The
    /// rooms were laid out for a jump 2 high and walls nobody can climb, so with this on there are short cuts past locked routes.
    /// </summary>
    public static class LabMoves
    {
        private const string Item = "Shift Jam/Device Lab/Try The Moves In The Game", Key = "ShiftJam.LabMovesInGame";

        [MenuItem(Item, priority = 22)]
        private static void Toggle()
        {
            bool on = !EditorPrefs.GetBool(Key, false); EditorPrefs.SetBool(Key, on);
            if (EditorApplication.isPlaying) { if (on) Give(); else Debug.Log("Lab moves: off from the next Play."); }
        }

        [MenuItem(Item, true)]
        private static bool Ticked() { Menu.SetChecked(Item, EditorPrefs.GetBool(Key, false)); return true; }

        private const string Wear = "Shift Jam/Device Lab/Jetpack On Or Off (In Play)";

        /// <summary>The lab has a stand for it; anywhere else this puts it on.</summary>
        [MenuItem(Wear, priority = 23)]
        private static void WearIt()
        {
            foreach (PlayerMotor motor in Object.FindObjectsByType<PlayerMotor>(FindObjectsSortMode.None)) { if (!motor.TryGetComponent(out Jetpack pack)) pack = motor.gameObject.AddComponent<Jetpack>(); pack.Wear(!pack.Worn); }
        }

        [MenuItem(Wear, true)]
        private static bool MayWear() => EditorApplication.isPlaying;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Begin() { SceneManager.sceneLoaded -= Loaded; if (!Application.isBatchMode) SceneManager.sceneLoaded += Loaded; }

        private static void Loaded(Scene scene, LoadSceneMode mode) { if (scene.name != DeviceLab.SceneName) Give(); }   // the lab has its own ticks

        private static void Give()
        {
            if (!EditorPrefs.GetBool(Key, false)) return;
            foreach (PlayerMotor motor in Object.FindObjectsByType<PlayerMotor>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (motor.TryGetComponent(out Acrobat _) && motor.TryGetComponent(out Jetpack _)) continue;   // D-0659: the game gives them itself now
                DeviceLab.Give(motor.gameObject); PlayLog.Tell("lab moves on: triple jump, long jump, backflip, side flip, spin, rolling ball, wall run (marked walls), climbing, rails, monkey bars, trellis, ground pound, dive, jetpack (not worn)");
            }
        }
    }
}
#endif
