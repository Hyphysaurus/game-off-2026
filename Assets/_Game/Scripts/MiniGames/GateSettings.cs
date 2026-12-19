using UnityEngine;

namespace ShiftJam
{
    /// <summary>The hallway run's numbers, words and sounds (D-0474). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Hallway Run Settings")]
    public sealed class GateSettings : ScriptableObject
    {
        public const string ResourceName = "GateSettings";
        [Tooltip("The off switch: only the pad lies there.")] public bool on = true;
        public bool online;
        public string star = "hallway-run";
        [Tooltip("The star's time is the shortest way round divided by this speed. The toy walks 7.75 and sprints 12.2.")] public float starSpeed = 8.2f;
        [Tooltip("This near a gate's middle counts as through it.")] public float reach = 2.6f;
        [Tooltip("The run ends by itself after this many times the star's time.")] public float longest = 2.5f;

        [Header("Words")]
        public string prompt = "Run the hallway";
        public string title = "Gate {0} of {1}";
        public string keys = "Through the gold gates, out and back. {0} seconds or less win a star.";
        public string done = "{0} seconds. Best: {1}";
        public string starHint = "{0} seconds. {1} or less win a star.";
        public string gaveUp = "Run over at gate {0} of {1}.";

        [Header("Sounds")]
        public CourseSounds.Cue start = new CourseSounds.Cue(null, 0.5f);
        public CourseSounds.Cue through = new CourseSounds.Cue(null, 0.6f, 0.04f);
        public CourseSounds.Cue win = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue lose = new CourseSounds.Cue(null, 0.6f);

        private static GateSettings _loaded;
        public static GateSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<GateSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<GateSettings>();
            return _loaded;
        }
    }
}
