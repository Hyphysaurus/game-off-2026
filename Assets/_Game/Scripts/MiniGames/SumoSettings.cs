using UnityEngine;

namespace ShiftJam
{
    /// <summary>The sumo ring's numbers, words and sounds (D-0508). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Sumo Ring Settings")]
    public sealed class SumoSettings : ScriptableObject
    {
        public const string ResourceName = "SumoSettings";
        [Tooltip("The off switch: it only stands there.")] public bool on = true;
        public bool online;
        public string star = "sumo-ring";
        [Tooltip("Round by round, how many stand against the toy.")] public int[] rounds = { 1, 2, 3 };
        [Min(1)] public int lives = 3;
        [Tooltip("World units a second.")] public float walks = 5f, charges = 13f;
        [Tooltip("Seconds it leans back before it charges, how long a charge is, and how long it rests after.")] public float leans = 0.5f, runs = 0.55f, rests = 0.9f;
        [Tooltip("How fast a push wears off them.")] public float stops = 14f;
        [Tooltip("How hard they brake when a charge takes them to the edge.")] public float brakes = 60f;
        [Tooltip("What they get of the toy's speed, and the toy of theirs.")] public float toThem = 0.75f, toToy = 1.2f;

        [Header("Words")]
        public string prompt = "Step into the ring";
        public string title = "Round {0} of {1}   Lives: {2}";
        public string keys = "Run into them to push them off. One that leans back is about to charge.";
        public string off = "Out of the ring";
        public string round = "Round {0}";
        public string won = "All {0} rounds, with {1} lives left.";
        public string lost = "{0} of {1} rounds. All of them win a star.";

        [Header("Sounds")]
        public CourseSounds.Cue start = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue bump = new CourseSounds.Cue(null, 0.6f, 0.06f);
        public CourseSounds.Cue gone = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue fall = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue win = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue lose = new CourseSounds.Cue(null, 0.6f);

        private static SumoSettings _loaded;
        public static SumoSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<SumoSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<SumoSettings>();
            return _loaded;
        }
    }
}
