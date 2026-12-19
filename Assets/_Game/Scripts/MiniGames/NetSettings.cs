using UnityEngine;

namespace ShiftJam
{
    /// <summary>The butterfly meadow's numbers, words and sounds (D-0536). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Butterfly Settings")]
    public sealed class NetSettings : ScriptableObject
    {
        public const string ResourceName = "NetSettings";
        [Tooltip("The off switch: it only stands there.")] public bool on = true;
        public bool online;
        public string star = "butterflies";
        [Tooltip("So many points within so many seconds win the star.")] public int points = 20;
        public float seconds = 40f;
        [Tooltip("Points for a white, a blue and a gold one.")] public int[] worth = { 1, 2, 4 };
        [Tooltip("How fast each kind flies, and how fast when it flees.")] public float[] calm = { 2.2f, 3f, 4f }, flees = { 7f, 8.5f, 10f };
        [Tooltip("From how near they see the toy: walking, and sprinting.")] public float seesWalking = 2.8f, seesSprinting = 7.5f;
        [Tooltip("Faster than this is sprinting: they fly up this high, which only a jump reaches.")] public float sprint = 9.5f, up = 4.4f;
        [Tooltip("This near is caught.")] public float reach = 1.1f;

        [Header("Words")]
        public string prompt = "Catch butterflies";
        public string title = "Points: {0} of {1}";
        public string keys = "Walk into them. When you sprint they fly up out of reach. White 1, blue 2, gold 4.";
        public string won = "{0} points with {1} seconds left.";
        public string lost = "{0} of {1} points.";

        [Header("Sounds")]
        public CourseSounds.Cue start = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue caught = new CourseSounds.Cue(null, 0.5f, 0.05f);
        public CourseSounds.Cue win = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue lose = new CourseSounds.Cue(null, 0.6f);

        private static NetSettings _loaded;
        public static NetSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<NetSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<NetSettings>();
            return _loaded;
        }
    }
}
