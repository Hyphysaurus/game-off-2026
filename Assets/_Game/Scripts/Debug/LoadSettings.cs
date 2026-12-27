#if UNITY_EDITOR
using UnityEngine;

namespace ShiftJam
{
    /// <summary>D-0616: what makes the game's load lighter, for LoadLight. Editor only: nothing of it is in a build.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Load Settings", fileName = "LoadSettings")]
    public sealed class LoadSettings : ScriptableObject
    {
        [Header("Tools that only make the scene")]
        [Tooltip("Off: Play and builds get the scene as it is saved.")] public bool leaveOutTools = true;
        [Tooltip("Names of top-level objects that are only for making the scene (Gaia's spawners and stampers). Play and builds go without them; the saved scene keeps them. One that holds anything seen, solid or ours is kept, with a warning.")]
        public string[] tools = new string[0];

        [Header("Sounds")]
        [Tooltip("Off: sounds keep the import settings they have.")] public bool soundsInBackground = true;
        [Tooltip("Seconds. A sound this long or longer is read from disk as it plays; a shorter one is loaded beside the game, so that nothing waits for it.")] [Min(1f)] public float streamFrom = 30f;
    }
}
#endif
