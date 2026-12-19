using UnityEngine;

namespace ShiftJam
{
    /// <summary>Catching the rabbit: numbers, words and sounds (D-0471). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Catch Rabbit Settings")]
    public sealed class ChaseSettings : ScriptableObject
    {
        public const string ResourceName = "ChaseSettings";
        [Tooltip("The off switch: the rabbit only sits there.")] public bool on = true;
        public bool online;
        public string star = "catch-rabbit";
        [Min(1), Tooltip("Caught this often in time wins the star.")] public int catches = 3;
        public float seconds = 60f;

        [Header("World units, seconds (the toy walks 7.75 and sprints 12.2)")]
        public float runs = 10.5f;
        [Tooltip("When it is out of breath.")] public float tired = 5.5f;
        [Tooltip("Runs this long, then is out of breath this long.")] public float breath = 3.2f, rests = 1f;
        [Tooltip("It sits still until the toy is this near.")] public float shy = 14f;
        public float reach = 2f;
        [Tooltip("Caught, it turns up again at least this far away.")] public float away = 24f;

        [Header("Words")]
        public string prompt = "Catch the rabbit";
        public string title = "Caught: {0} of {1}";
        public string keys = "It gets out of breath: that is the moment.";
        public string won = "Caught {0} times, with {1} seconds left.";
        public string late = "Caught: {0} of {1}. All of them in time win a star.";

        [Header("Sounds")]
        public CourseSounds.Cue start = new CourseSounds.Cue(null, 0.5f);
        public CourseSounds.Cue hop = new CourseSounds.Cue(null, 0.25f, 0.1f);
        public CourseSounds.Cue caught = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue win = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue lose = new CourseSounds.Cue(null, 0.6f);

        private static ChaseSettings _loaded;
        public static ChaseSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<ChaseSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<ChaseSettings>();
            return _loaded;
        }
    }
}
