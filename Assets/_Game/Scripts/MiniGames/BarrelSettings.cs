using UnityEngine;

namespace ShiftJam
{
    /// <summary>The barrel hill's numbers, words and sounds (D-0539). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Barrel Hill Settings")]
    public sealed class BarrelSettings : ScriptableObject
    {
        public const string ResourceName = "BarrelSettings";
        [Tooltip("The off switch: it only stands there.")] public bool on = true;
        public bool online;
        public string star = "barrel-hill";
        public float seconds = 38f;
        [Tooltip("How fast the barrels roll.")] public float speed = 6.5f;
        [Tooltip("Seconds between two barrels, at least and at most.")] public Vector2 every = new Vector2(1.3f, 2.4f);
        [Tooltip("Seconds after a hit in which no barrel hits again.")] public float safe = 0.6f;

        [Header("Words")]
        public string prompt = "Barrel hill";
        public string title = "Bends: {0} of {1}";
        public string keys = "Run up the road to the flag and jump over the barrels. A barrel sends you back to the last bend.";
        public string won = "Up the hill with {0} seconds left.";
        public string lost = "Time is up. {0} of {1} bends.";

        [Header("Sounds")]
        public CourseSounds.Cue start = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue bend = new CourseSounds.Cue(null, 0.5f);
        public CourseSounds.Cue hit = new CourseSounds.Cue(null, 0.6f, 0.05f);
        public CourseSounds.Cue win = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue lose = new CourseSounds.Cue(null, 0.6f);

        private static BarrelSettings _loaded;
        public static BarrelSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<BarrelSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<BarrelSettings>();
            return _loaded;
        }
    }
}
