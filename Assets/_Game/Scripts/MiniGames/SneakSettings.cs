using UnityEngine;

namespace ShiftJam
{
    /// <summary>Night Watch's numbers, words and sounds (D-0481). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Night Watch Settings")]
    public sealed class SneakSettings : ScriptableObject
    {
        public const string ResourceName = "SneakSettings";
        [Tooltip("The off switch: it only lies there.")] public bool on = true;
        public bool online;
        public string star = "night-watch";

        [Header("World units, seconds, degrees. Changing the size needs a new landing.")]
        public float length = 13.5f;
        [Tooltip("Half the beam's width.")] public float narrow = 13f;
        [Tooltip("How far the lamps swing to either side, and how long one swing there and back takes, lamp by lamp.")] public float swing = 46f;
        public float[] swings = { 5.5f, 7f, 6f };
        [Tooltip("This long in the light is too long.")] public float seenAfter = 0.22f;
        [Tooltip("This near takes a marble.")] public float reach = 1.5f;

        [Header("Words")]
        public string prompt = "Fetch the marbles";
        public string title = "Marbles: {0} of {1}";
        public string keys = "Stay out of the light. The blocks hide you.";
        public string back = "All of them: now back to the pad.";
        public string seen = "Seen. The marbles roll back.";
        public string won = "All of them, seen {0} times.";
        public string clean = "All of them, and not seen once.";

        [Header("Sounds")]
        public CourseSounds.Cue take = new CourseSounds.Cue(null, 0.6f, 0.04f);
        public CourseSounds.Cue caught = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue win = new CourseSounds.Cue(null, 0.7f);

        private static SneakSettings _loaded;
        public static SneakSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<SneakSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<SneakSettings>();
            return _loaded;
        }
    }
}
