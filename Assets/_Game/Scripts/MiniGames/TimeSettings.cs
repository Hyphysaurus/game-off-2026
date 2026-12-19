using UnityEngine;

namespace ShiftJam
{
    /// <summary>Set the Clock's numbers, words and sounds (D-0486). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Set the Clock Settings")]
    public sealed class TimeSettings : ScriptableObject
    {
        public const string ResourceName = "TimeSettings";
        [Tooltip("The off switch: it only stands there.")] public bool on = true;
        public bool online;
        public string star = "set-the-clock";
        [Min(1)] public int times = 8;
        public float seconds = 50f;
        [Tooltip("A wrong answer costs this many seconds.")] public float wrongCosts = 3f;
        public float fieldOfView = 42f;

        [Header("Words")]
        public string prompt = "Set the clock";
        public string title = "{0}";
        public string keys = "<color=#8FE3FF>A/D</color> five minutes  <color=#8FE3FF>W/S</color> an hour  <color=#8FE3FF>E/Space</color> set  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: stick, A, B)</color>";
        public string againKeys = "<color=#8FE3FF>E/Space</color> again  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: A, B)</color>";
        public string how = "Turn the hands to {0} times, one after the other, in {1} seconds.";
        public string won = "All {0} times, with {1} seconds left.";
        public string late = "{0} of {1} times. All of them win a star.";
        public string[] hours = { "twelve", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine", "ten", "eleven" };
        [Tooltip("From the full hour on, every five minutes. {0} the hour, {1} the next one.")]
        public string[] minutes = { "{0} o'clock", "Five past {0}", "Ten past {0}", "Quarter past {0}", "Twenty past {0}", "Twenty-five past {0}", "Half past {0}", "Twenty-five to {1}", "Twenty to {1}", "Quarter to {1}", "Ten to {1}", "Five to {1}" };

        [Header("Sounds")]
        public CourseSounds.Cue tick = new CourseSounds.Cue(null, 0.35f, 0.04f);
        public CourseSounds.Cue right = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue wrong = new CourseSounds.Cue(null, 0.5f);
        public CourseSounds.Cue win = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue lose = new CourseSounds.Cue(null, 0.6f);

        private static TimeSettings _loaded;
        public static TimeSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<TimeSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<TimeSettings>();
            return _loaded;
        }
    }
}
