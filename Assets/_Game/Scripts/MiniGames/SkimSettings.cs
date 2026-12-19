using UnityEngine;

namespace ShiftJam
{
    /// <summary>Stone skipping's numbers, words and sounds (D-0544). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Stone Skipping Settings")]
    public sealed class SkimSettings : ScriptableObject
    {
        public const string ResourceName = "SkimSettings";
        [Tooltip("The off switch: it only stands there.")] public bool on = true;
        public bool online;
        public string star = "stone-skipping";
        public int stones = 5;
        [Tooltip("So many skips with all stones together win the star.")] public int skips = 35;
        [Tooltip("The gold ring on the water counts for so many skips.")] public int ring = 3;
        [Tooltip("Where the ring may lie, from the thrower, and how near a skip has to come.")] public Vector2 ringFar = new Vector2(11f, 34f); public float ringNear = 1.5f;
        [Tooltip("The stone's pace, bar empty and full; under the last number it sinks.")] public Vector2 pace = new Vector2(9f, 15f); public float sinks = 6f;
        [Tooltip("Seconds in which the bar fills; then it empties again.")] public float fill = 1.1f;
        [Tooltip("Pressed so near to the touch, in seconds: clean, and still good enough.")] public float clean = 0.05f, good = 0.12f;
        [Tooltip("The pace kept by a clean skip and by a good one.")] public float keepClean = 0.94f, keepGood = 0.85f;
        [Tooltip("Seconds in the air for each unit of pace, and how far a unit of pace goes.")] public float air = 0.05f, reach = 0.55f;
        public float fieldOfView = 46f;

        [Header("Words")]
        public string prompt = "Skip stones";
        public string title = "Skips: {0} of {1}   Stones: {2}";
        public string keys = "Hold <color=#8FE3FF>E/Space/click</color>, let go to throw. Press again each time the stone touches the water.  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: A, B)</color>";
        public string againKeys = "<color=#8FE3FF>E/Space</color> again  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: A, B)</color>";
        public string won = "{0} skips. A star.";
        public string lost = "{0} skips. {1} win a star.";

        [Header("Sounds")]
        public CourseSounds.Cue toss = new CourseSounds.Cue(null, 0.4f, 0.06f);
        public CourseSounds.Cue skip = new CourseSounds.Cue(null, 0.5f, 0.04f);
        public CourseSounds.Cue gold = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue sink = new CourseSounds.Cue(null, 0.5f, 0.06f);
        public CourseSounds.Cue win = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue lose = new CourseSounds.Cue(null, 0.6f);

        private static SkimSettings _loaded;
        public static SkimSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<SkimSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<SkimSettings>();
            return _loaded;
        }
    }
}
