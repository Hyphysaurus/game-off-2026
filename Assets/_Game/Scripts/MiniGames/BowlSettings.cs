using UnityEngine;

namespace ShiftJam
{
    /// <summary>Bowling's numbers, words and sounds (D-0506). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Bowling Settings")]
    public sealed class BowlSettings : ScriptableObject
    {
        public const string ResourceName = "BowlSettings";
        [Tooltip("The off switch: it only stands there.")] public bool on = true;
        public bool online;
        public string star = "bowling";
        [Range(1, 10)] public int frames = 5;
        public int starPoints = 70;
        [Tooltip("The arrow swings this far to either side, in degrees, once there and back in so many seconds.")] public float swing = 6f, swingSeconds = 2.6f;
        [Tooltip("World units a second.")] public float ballSpeed = 13f, stepAside = 2.2f;
        [Tooltip("How hard the stick bends the ball while it rolls.")] public float bend = 0.5f;
        public float fieldOfView = 45f;

        [Header("Words")]
        public string prompt = "Go bowling";
        public string title = "Frame {0} of {1}   Pins: {2}   Points: {3}";
        public string keys = "<color=#8FE3FF>A D</color> along the line, and a little while it rolls  <color=#8FE3FF>E/Space/click</color> bowl where the arrow points  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: stick, A, B)</color>";
        public string againKeys = "<color=#8FE3FF>E/Space</color> again  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: A, B)</color>";
        public string strike = "Strike";
        public string spare = "Spare";
        public string won = "{0} points.";
        public string lost = "{0} points. {1} win a star.";

        [Header("Sounds")]
        public CourseSounds.Cue roll = new CourseSounds.Cue(null, 0.6f, 0.04f);
        public CourseSounds.Cue hit = new CourseSounds.Cue(null, 0.8f, 0.05f);
        public CourseSounds.Cue good = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue win = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue lose = new CourseSounds.Cue(null, 0.6f);

        private static BowlSettings _loaded;
        public static BowlSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<BowlSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<BowlSettings>();
            return _loaded;
        }
    }
}
