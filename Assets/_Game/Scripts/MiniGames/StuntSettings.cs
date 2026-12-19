using UnityEngine;

namespace ShiftJam
{
    /// <summary>The car jump's numbers, words and sounds (D-0527). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Car Jump Settings")]
    public sealed class StuntSettings : ScriptableObject
    {
        public const string ResourceName = "StuntSettings";
        [Tooltip("The off switch: it only stands there.")] public bool on = true;
        public bool online;
        public string star = "car-jump";
        [Tooltip("Over how many cars, one number for each jump.")] public int[] cars = { 2, 3, 4, 5, 6 };
        [Tooltip("So many crashes end it.")] public int crashes = 3;
        [Tooltip("Speed at the ramp with the bar empty and full, world units a second.")] public Vector2 speed = new Vector2(9f, 24f);
        [Tooltip("Seconds in which the bar fills; then it empties again.")] public float fill = 1.15f;
        public float gravity = 25f;
        [Tooltip("The ramp, degrees.")] public float ramp = 28f;
        [Tooltip("Degrees a second the nose turns with the keys, and at most by itself after the ramp.")] public float tilt = 130f, kick = 55f;
        [Tooltip("The car has to land this level, degrees.")] public float level = 16f;
        public float fieldOfView = 40f;

        [Header("Words")]
        public string prompt = "Car jump";
        public string title = "Over {0} cars   Crashes: {1} of {2}";
        public string keys = "Hold <color=#8FE3FF>E/Space</color> to wind it up, let go to drive. In the air <color=#8FE3FF>A/D</color> nose up, down.  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: A, stick, B)</color>";
        public string againKeys = "<color=#8FE3FF>E/Space</color> again  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: A, B)</color>";
        public string shortOf = "Not far enough", past = "Too far", nose = "Not level";
        public string won = "Over all {0} cars.";
        public string lost = "{0} of {1} jumps.";

        [Header("Sounds")]
        public CourseSounds.Cue go = new CourseSounds.Cue(null, 0.5f);
        public CourseSounds.Cue land = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue crash = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue win = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue lose = new CourseSounds.Cue(null, 0.6f);

        private static StuntSettings _loaded;
        public static StuntSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<StuntSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<StuntSettings>();
            return _loaded;
        }
    }
}
