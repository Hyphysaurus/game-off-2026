using UnityEngine;

namespace ShiftJam
{
    /// <summary>The turning bar's numbers, words and sounds (D-0455). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Skip Bar Settings")]
    public sealed class SkipSettings : ScriptableObject
    {
        public const string ResourceName = "SkipSettings";
        [Tooltip("The off switch: the bar stands still.")] public bool on = true;
        public bool online;
        public string star = "skip-bar";
        [Min(1), Tooltip("Hops over the bar for the star.")] public int starHops = 25;

        [Header("The bar (world units, degrees a second)")]
        public float length = 9f;
        public float hub = 1.4f;
        [Tooltip("Feet below this are hit.")] public float top = 0.9f;
        public float thick = 0.8f;
        public float slowest = 110f, faster = 6f, fastest = 250f;
        [Tooltip("From this many hops on it sometimes slows down and turns the other way.")] public int turnsFrom = 8;
        [Tooltip("Hops between two such turns, least and most.")] public Vector2Int between = new Vector2Int(3, 7);
        [Tooltip("How long slowing down and speeding up take together.")] public float turnTime = 1.2f;

        [Header("Words")]
        public string prompt = "Hop over the bar";
        public string title = "Hops: {0}";
        public string keys = "Jump when the bar comes. It gets faster.  <color=#8FE3FF>Walk off</color> to stop";
        public string over = "Hops: {0}. Best: {1}";
        public string starHint = "Hops: {0}. {1} win a star.";

        [Header("Sounds")]
        public CourseSounds.Cue hop = new CourseSounds.Cue(null, 0.35f);
        public CourseSounds.Cue turn = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue hit = new CourseSounds.Cue(null, 0.8f);
        public CourseSounds.Cue win = new CourseSounds.Cue(null, 0.7f);

        private static SkipSettings _loaded;
        public static SkipSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<SkipSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<SkipSettings>();
            return _loaded;
        }
    }
}
