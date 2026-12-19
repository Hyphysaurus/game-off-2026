using UnityEngine;

namespace ShiftJam
{
    /// <summary>The sinking blocks' numbers, words and sounds (D-0456). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Sinking Blocks Settings")]
    public sealed class SinkSettings : ScriptableObject
    {
        public const string ResourceName = "SinkSettings";
        [Tooltip("The off switch: the blocks only stand there.")] public bool on = true;
        public bool online;
        public string star = "sinking-blocks";
        [Tooltip("Seconds on the blocks for the star.")] public float starSeconds = 40f;

        [Header("Seconds")]
        [Tooltip("From the first step on a block until it sinks: at the start, after Hard After.")] public Vector2 holds = new Vector2(0.8f, 0.5f);
        [Tooltip("How long it stays down.")] public Vector2 gone = new Vector2(3.5f, 5.5f);
        [Tooltip("Blocks also sink by themselves, this far apart.")] public Vector2 others = new Vector2(1.8f, 0.7f);
        public float hardAfter = 40f;
        [Tooltip("A block that will sink by itself shakes this long.")] public float shakes = 1.2f;

        [Header("Words")]
        public string prompt = "Stay on the blocks";
        public string climb = "Jump up on the blocks to begin.";
        public string title = "Seconds: {0}";
        public string keys = "A block sinks soon after you step on it. Keep moving.";
        public string over = "Seconds: {0}. Best: {1}";
        public string starHint = "Seconds: {0}. {1} win a star.";

        [Header("Sounds")]
        public CourseSounds.Cue step = new CourseSounds.Cue(null, 0.35f, 0.08f);
        public CourseSounds.Cue fell = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue win = new CourseSounds.Cue(null, 0.7f);

        private static SinkSettings _loaded;
        public static SinkSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<SinkSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<SinkSettings>();
            return _loaded;
        }
    }
}
