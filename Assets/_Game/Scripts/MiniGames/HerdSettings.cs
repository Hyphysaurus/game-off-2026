using UnityEngine;

namespace ShiftJam
{
    /// <summary>The chicken yard's numbers, words and sounds (D-0458). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Chicken Yard Settings")]
    public sealed class HerdSettings : ScriptableObject
    {
        public const string ResourceName = "HerdSettings";
        [Tooltip("The off switch: the chickens only walk about.")] public bool on = true;
        public bool online;
        public string star = "chicken-yard";
        [Tooltip("All of them have to be in the pen within this time.")] public float seconds = 90f;

        [Header("The yard (world units, from its middle; the pen is on the +z side)")]
        public float half = 15f;
        public float penHalf = 4.5f, penFrom = 7f, gateHalf = 2.4f;

        [Header("The chickens (world units, seconds)")]
        [Tooltip("Nearer than this they run from the toy.")] public float fear = 6f;
        public float run = 6f, walk = 0.9f;
        [Tooltip("Pinned against the fence with the toy this near, one darts past.")] public float pinned = 3f;
        public float dart = 9f, dartTime = 0.7f;
        public float apart = 1.5f;

        [Header("Words")]
        public string prompt = "Round up the chickens";
        public string title = "In the pen: {0} of {1}";
        public string keys = "They run away from you. Drive them through the gate.";
        public string won = "All in the pen, with {0} seconds left.";
        public string late = "In the pen: {0} of {1}. All of them in time win a star.";

        [Header("Sounds")]
        public CourseSounds.Cue scared = new CourseSounds.Cue(null, 0.35f, 0.12f);
        public CourseSounds.Cue home = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue win = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue lose = new CourseSounds.Cue(null, 0.6f);

        private static HerdSettings _loaded;
        public static HerdSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<HerdSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<HerdSettings>();
            return _loaded;
        }
    }
}
