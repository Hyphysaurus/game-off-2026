using UnityEngine;

namespace ShiftJam
{
    /// <summary>The sum run's numbers, words and sounds (D-0491). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Sum Run Settings")]
    public sealed class SumSettings : ScriptableObject
    {
        public const string ResourceName = "SumSettings";
        [Tooltip("The off switch: it only lies there.")] public bool on = true;
        public bool online;
        public string star = "sum-run";
        [Min(1)] public int sums = 10;
        public float seconds = 45f;
        [Tooltip("A wrong answer costs this many seconds.")] public float wrongCosts = 4f;
        [Tooltip("Plus and minus up to this; times up to this times this.")] public int upTo = 30, times = 9;

        [Header("Words")]
        public string prompt = "Run the sums";
        public string title = "{0}";
        public string keys = "Run to the right answer.  {0} of {1}";
        public string won = "All {0} sums, with {1} seconds left.";
        public string late = "{0} of {1} sums. All of them win a star.";

        [Header("Sounds")]
        public CourseSounds.Cue start = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue right = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue wrong = new CourseSounds.Cue(null, 0.5f);
        public CourseSounds.Cue win = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue lose = new CourseSounds.Cue(null, 0.6f);

        private static SumSettings _loaded;
        public static SumSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<SumSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<SumSettings>();
            return _loaded;
        }
    }
}
