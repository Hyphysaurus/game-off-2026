using UnityEngine;

namespace ShiftJam
{
    /// <summary>The tumble course's numbers, words and sounds (D-0488). Words are placeholders. Where its pieces stand is the
    /// lander's.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Tumble Course Settings")]
    public sealed class TumbleSettings : ScriptableObject
    {
        public const string ResourceName = "TumbleSettings";
        [Tooltip("The off switch: it only stands there.")] public bool on = true;
        public bool online;
        public string star = "tumble-course";
        public float starSeconds = 30f;
        [Tooltip("Seconds for one swing there and back, and how far to either side (degrees).")] public float swingSeconds = 2.8f, swing = 58f;
        [Tooltip("Seconds for one whole turn of a spinning bar; it has two arms.")] public float turnSeconds = 3.6f;

        [Header("Words")]
        public string prompt = "Run the tumble course";
        public string title = "Tumble course   Knocks: {0}";
        public string keys = "To the far end, on the mats. Under {0} seconds wins a star.";
        public string knocked = "Knocked back to the last green spot";
        public string off = "Off the mats: back to the last green spot";
        public string done = "{0} seconds. Best: {1}";
        public string starHint = "{0} seconds. Under {1} wins a star.";

        [Header("Sounds")]
        public CourseSounds.Cue start = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue knock = new CourseSounds.Cue(null, 0.7f, 0.05f);
        public CourseSounds.Cue safe = new CourseSounds.Cue(null, 0.5f);
        public CourseSounds.Cue win = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue lose = new CourseSounds.Cue(null, 0.6f);

        private static TumbleSettings _loaded;
        public static TumbleSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<TumbleSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<TumbleSettings>();
            return _loaded;
        }
    }
}
