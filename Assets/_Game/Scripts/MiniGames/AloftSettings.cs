using UnityEngine;

namespace ShiftJam
{
    /// <summary>Keep It Up's numbers, words and sounds (D-0478). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Keep It Up Settings")]
    public sealed class AloftSettings : ScriptableObject
    {
        public const string ResourceName = "AloftSettings";
        [Tooltip("The off switch: it only lies there.")] public bool on = true;
        public bool online;
        public string star = "keep-it-up";
        [Min(1)] public int starHits = 24;

        [Header("World units, seconds. Changing the size needs a new landing.")]
        public float half = 12f;
        public float ball = 1.1f;
        [Tooltip("How high over the head the ball goes.")] public float high = 7f;
        [Tooltip("The ball's way up and down takes this long at first, this much less with every hit, and never less than the last.")] public float first = 2.4f, less = 0.04f, shortest = 1.15f;
        [Tooltip("How far off it comes down at first, with every hit, and at most.")] public float near = 4f, more = 0.5f, furthest = 12f;
        [Tooltip("This near under the ball counts as a hit.")] public float reach = 1.9f;

        [Header("Words")]
        public string prompt = "Keep the ball up";
        public string title = "Hits: {0}";
        public string keys = "Stand on the gold mark when the ball comes down.";
        public string over = "{0} hits. Best: {1}";
        public string starHint = "{0} hits. {1} win a star.";

        [Header("Sounds")]
        public CourseSounds.Cue hit = new CourseSounds.Cue(null, 0.6f, 0.08f);
        public CourseSounds.Cue fell = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue win = new CourseSounds.Cue(null, 0.7f);

        private static AloftSettings _loaded;
        public static AloftSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<AloftSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<AloftSettings>();
            return _loaded;
        }
    }
}
