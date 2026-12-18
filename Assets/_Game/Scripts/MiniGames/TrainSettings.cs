using UnityEngine;

namespace ShiftJam
{
    /// <summary>The toy train's numbers, words and sounds (D-0426). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Train Settings")]
    public sealed class TrainSettings : ScriptableObject
    {
        public const string ResourceName = "TrainSettings";
        [Tooltip("The off switch: the train stands at the station.")] public bool on = true;
        public bool online;

        [Header("A run")]
        [Min(10f)] public float seconds = 90f;
        [Min(1), Tooltip("Deliveries in one run for the gold star.")] public int starDeliveries = 6;
        public string star = "train-run";

        [Header("Driving (world units, seconds)")]
        public float power = 9f;
        public float brake = 16f;
        public float drag = 1.2f;
        public float topSpeed = 36f;
        [Tooltip("Faster than this in a bend, it tips off the rails.")] public float bendSpeed = 23f;
        [Min(0.05f), Tooltip("Seconds too fast in a bend before it goes over.")] public float bendGrace = 0.45f;
        [Min(0.1f)] public float tippedSeconds = 2f;
        [Tooltip("The engine may stop this far either side of the mark.")] public float stopWithin = 4.5f;
        [Min(0.1f)] public float loadSeconds = 0.8f;

        [Header("The view")]
        public float behind = 25f;
        public float above = 17f;
        public float fieldOfView = 60f;

        [Header("Words")]
        public string prompt = "Drive the train";
        public string title = "Deliveries: {0}";
        public string keys = "<color=#8FE3FF>W/S</color> faster, brake  stop at the yellow mark  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: stick, B)</color>";
        public string over = "{0} deliveries. Best: {1}";
        public string starHint = "{0} deliveries. {1} in one run wins a star.";
        public string againTitle = "Run over: {0}";
        public string againKeys = "<color=#8FE3FF>E/Space</color> again  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: A, B)</color>";
        public string tipped = "Too fast for the bend.";

        [Header("Sounds")]
        public CourseSounds.Cue rolling = new CourseSounds.Cue(null, 0.5f);
        public CourseSounds.Cue whistle = new CourseSounds.Cue(null, 0.6f, 0.03f);
        public CourseSounds.Cue load = new CourseSounds.Cue(null, 0.6f, 0.04f);
        public CourseSounds.Cue crash = new CourseSounds.Cue(null, 0.7f, 0.05f);
        public CourseSounds.Cue done = new CourseSounds.Cue(null, 0.6f);

        private static TrainSettings _loaded;
        public static TrainSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<TrainSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<TrainSettings>();
            return _loaded;
        }
    }
}
