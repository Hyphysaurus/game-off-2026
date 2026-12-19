using UnityEngine;

namespace ShiftJam
{
    /// <summary>Cross the road's numbers, words and sounds (D-0500). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Cross The Road Settings")]
    public sealed class TrafficSettings : ScriptableObject
    {
        public const string ResourceName = "TrafficSettings";
        [Tooltip("The off switch: the cars stand still.")] public bool on = true;
        public bool online;
        public string star = "cross-the-traffic";
        [Min(1)] public int crossings = 4, lives = 3;
        [Tooltip("Lane by lane: how fast (world units a second, minus is to the left). The safe strip lies after the third.")] public float[] lanes = { 5f, -6.5f, 8f, -7.5f, 9.5f };
        [Tooltip("How many cars each lane has.")] public int[] cars = { 2, 2, 2, 2, 2 };
        [Tooltip("Each crossing is so much faster than the last.")] public float faster = 1.12f;

        [Header("Words")]
        public string prompt = "Cross the traffic";
        public string title = "Crossed: {0} of {1}   Lives: {2}";
        public string keys = "To the other side and back again. The strip in the middle is safe.";
        public string hit = "Watch the traffic";
        public string won = "All {0} crossings, with {1} lives left.";
        public string lost = "{0} of {1} crossings. All of them win a star.";

        [Header("Sounds")]
        public CourseSounds.Cue start = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue over = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue bump = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue win = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue lose = new CourseSounds.Cue(null, 0.6f);

        private static TrafficSettings _loaded;
        public static TrafficSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<TrafficSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<TrafficSettings>();
            return _loaded;
        }
    }
}
