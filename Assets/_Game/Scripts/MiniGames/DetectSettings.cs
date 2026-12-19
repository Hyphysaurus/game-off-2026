using UnityEngine;

namespace ShiftJam
{
    /// <summary>The treasure detector's numbers, words and sounds (D-0463). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Treasure Detector Settings")]
    public sealed class DetectSettings : ScriptableObject
    {
        public const string ResourceName = "DetectSettings";
        [Tooltip("The off switch: the post only stands there.")] public bool on = true;
        public bool online;
        public string star = "treasure-detector";
        [Min(1), Tooltip("All of them in time win the star.")] public int treasures = 4;
        public float seconds = 120f;

        [Header("World units, seconds")]
        [Tooltip("Treasures lie at least this far from each other and from the toy.")] public float apart = 12f;
        [Tooltip("From here on the beeps get faster.")] public float hears = 32f;
        [Tooltip("From beep to beep: right on it, and far away.")] public Vector2 beeps = new Vector2(0.1f, 1.2f);
        [Tooltip("Standing this still digs.")] public float still = 0.35f;
        public float digs = 0.7f;
        public float reach = 2.4f;

        [Header("Words")]
        public string prompt = "Look for treasure";
        public string title = "Found: {0} of {1}";
        public string keys = "The beeps get faster near a treasure. Stand still to dig.";
        public string nothing = "Nothing here.";
        public string won = "All found, with {0} seconds left.";
        public string late = "Found: {0} of {1}. All of them in time win a star.";

        [Header("Sounds")]
        public CourseSounds.Cue beep = new CourseSounds.Cue(null, 0.4f);
        public CourseSounds.Cue dig = new CourseSounds.Cue(null, 0.4f, 0.06f);
        public CourseSounds.Cue found = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue win = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue lose = new CourseSounds.Cue(null, 0.6f);

        private static DetectSettings _loaded;
        public static DetectSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<DetectSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<DetectSettings>();
            return _loaded;
        }
    }
}
