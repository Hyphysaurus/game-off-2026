using UnityEngine;

namespace ShiftJam
{
    /// <summary>The statues game's numbers, words and sounds (D-0452). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Statues Settings")]
    public sealed class StatueSettings : ScriptableObject
    {
        public const string ResourceName = "StatueSettings";
        [Tooltip("The off switch: the bear only sits there.")] public bool on = true;
        public bool online;
        public string star = "statues";
        [Min(1), Tooltip("The bear has to be reached this many times for the star; he is quicker each time.")] public int starWins = 2;

        [Header("The bear (seconds)")]
        [Tooltip("How long he looks away, least and most.")] public Vector2 away = new Vector2(1.3f, 3.4f);
        [Tooltip("How long turning round takes: the warning.")] public float turn = 0.6f;
        [Tooltip("How long he looks, least and most.")] public Vector2 look = new Vector2(1.1f, 2.4f);
        [Tooltip("Once he looks, this long to come to a stop.")] public float grace = 0.2f;
        [Range(0.5f, 1f), Tooltip("Looking away and turning get this much shorter each time he is reached.")] public float quicker = 0.85f;

        [Header("The toy (world units)")]
        [Tooltip("Moved further than this while he looks: seen.")] public float still = 0.3f;
        [Tooltip("This near to him is there.")] public float reach = 6f;
        public float seconds = 60f;

        [Header("Words")]
        public string prompt = "Play statues";
        public string title = "Times reached: {0}";
        public string go = "Creep up on the bear while he looks away.";
        public string freeze = "Stand still.";
        public string seen = "He saw you move. Back to the line.";
        public string late = "Out of time. Back to the line.";
        public string won = "You reached him. He is quicker next time.";
        public string starHint = "Reach him {0} times for a star.";

        [Header("Sounds")]
        [Tooltip("Ticks while he looks away, and stops with him.")] public CourseSounds.Cue tick = new CourseSounds.Cue(null, 0.4f);
        public CourseSounds.Cue turnSound = new CourseSounds.Cue(null, 0.8f);
        public CourseSounds.Cue caught = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue win = new CourseSounds.Cue(null, 0.7f);

        private static StatueSettings _loaded;
        public static StatueSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<StatueSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<StatueSettings>();
            return _loaded;
        }
    }
}
