using UnityEngine;

namespace ShiftJam
{
    /// <summary>The chick line's numbers, words and sounds (D-0512). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Chick Line Settings")]
    public sealed class DuckSettings : ScriptableObject
    {
        public const string ResourceName = "DuckSettings";
        [Tooltip("The off switch: they only stand there.")] public bool on = true;
        public bool online;
        public string star = "chick-line";
        [Tooltip("So many in line at once win the star.")] public int goal = 24;
        public float seconds = 45f;
        [Tooltip("World units between two in the line.")] public float apart = 1.25f;
        [Tooltip("This near to one of them breaks the line there.")] public float touch = 0.8f;

        [Header("Words")]
        public string prompt = "Lead the chicks";
        public string title = "In line: {0} of {1}";
        public string keys = "They follow your way. Do not run through your own line.";
        public string broke = "{0} ran off";
        public string won = "All {0} in line, with {1} seconds left.";
        public string lost = "At most {0} in line. {1} win a star.";

        [Header("Sounds")]
        public CourseSounds.Cue start = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue join = new CourseSounds.Cue(null, 0.5f, 0.06f);
        public CourseSounds.Cue broken = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue win = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue lose = new CourseSounds.Cue(null, 0.6f);

        private static DuckSettings _loaded;
        public static DuckSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<DuckSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<DuckSettings>();
            return _loaded;
        }
    }
}
