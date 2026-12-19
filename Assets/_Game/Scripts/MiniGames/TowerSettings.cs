using UnityEngine;

namespace ShiftJam
{
    /// <summary>The ring tower's numbers, words and sounds (D-0461). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Ring Tower Settings")]
    public sealed class TowerSettings : ScriptableObject
    {
        public const string ResourceName = "TowerSettings";
        [Tooltip("The off switch: the tower only stands there.")] public bool on = true;
        public bool online;
        public string star = "ring-tower";
        [Tooltip("World units from a peg within which E works on it.")] public float reach = 3.4f;

        [Header("Words")]
        public string prompt = "Move the ring tower";
        public string take = "Take the ring";
        public string put = "Put it down";
        public string title = "Moves: {0}";
        public string keys = "Move the tower to the gold peg, one ring at a time. Never a big ring on a small one.  <color=#8FE3FF>Walk away</color> to stop";
        public string done = "The tower is moved, with {0} moves. The fewest is {1}.";

        [Header("Sounds")]
        public CourseSounds.Cue lift = new CourseSounds.Cue(null, 0.5f, 0.05f);
        public CourseSounds.Cue drop = new CourseSounds.Cue(null, 0.6f, 0.05f);
        public CourseSounds.Cue win = new CourseSounds.Cue(null, 0.7f);

        private static TowerSettings _loaded;
        public static TowerSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<TowerSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<TowerSettings>();
            return _loaded;
        }
    }
}
