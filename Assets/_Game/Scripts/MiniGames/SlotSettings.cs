using UnityEngine;

namespace ShiftJam
{
    /// <summary>The slot car race's numbers, words and sounds (D-0468). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Slot Race Settings")]
    public sealed class SlotSettings : ScriptableObject
    {
        public const string ResourceName = "SlotSettings";
        [Tooltip("The off switch: the track only lies there.")] public bool on = true;
        public bool online;
        public string star = "slot-race";
        [Min(1)] public int laps = 4;

        [Header("The track (land it again after a change here: its road is a mesh)")]
        [Tooltip("A smooth closed line through these, in world units from the middle. Driven in this order.")]
        public Vector2[] points = { new Vector2(-14f, -10f), new Vector2(0f, -10f), new Vector2(13f, -10f), new Vector2(18f, -5f), new Vector2(14f, 1f), new Vector2(5f, 0f), new Vector2(0f, 5f), new Vector2(-7f, 10f), new Vector2(-15f, 9f), new Vector2(-19f, 1f), new Vector2(-18f, -6f) };
        [Tooltip("Each lane this far from the line.")] public float lane = 0.95f;

        [Header("Cars (world units, seconds)")]
        public float fastest = 24f;
        public float speedsUp = 13f, slows = 15f;
        [Tooltip("How well they hold in a bend: more is faster.")] public float grip = 26f;
        [Tooltip("How soon too much speed throws a car off: more is sooner.")] public float slides = 5f;
        [Tooltip("Seconds until a car that flew off is back.")] public float offFor = 2.2f;
        [Range(0.5f, 1f), Tooltip("How close to its limit the other car drives.")] public float rival = 0.8f;
        public float fieldOfView = 42f;

        [Header("Words")]
        public string prompt = "Race the slot cars";
        public string ready = "Get ready";
        public string title = "Lap {0} of {1}   {2}";
        public string ahead = "You lead", behind = "You are behind";
        public string keys = "hold <color=#8FE3FF>E/Space</color> to drive, let go before a bend  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: A, B)</color>  Yours is the blue car.";
        public string againKeys = "<color=#8FE3FF>E/Space</color> again  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: A, B)</color>";
        public string off = "Too fast for that bend.";
        public string won = "Won in {0} seconds.";
        public string lost = "The red car was first.";

        [Header("Sounds")]
        public CourseSounds.Cue count = new CourseSounds.Cue(null, 0.5f);
        public CourseSounds.Cue go = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue flewOff = new CourseSounds.Cue(null, 0.6f, 0.08f);
        public CourseSounds.Cue lap = new CourseSounds.Cue(null, 0.5f);
        public CourseSounds.Cue win = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue lose = new CourseSounds.Cue(null, 0.6f);

        private static SlotSettings _loaded;
        public static SlotSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<SlotSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<SlotSettings>();
            return _loaded;
        }
    }
}
