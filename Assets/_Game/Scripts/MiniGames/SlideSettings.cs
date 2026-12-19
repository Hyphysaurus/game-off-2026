using UnityEngine;

namespace ShiftJam
{
    /// <summary>Sliding Picture: numbers, words and sounds (D-0465). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Sliding Picture Settings")]
    public sealed class SlideSettings : ScriptableObject
    {
        public const string ResourceName = "SlideSettings";
        [Tooltip("The off switch: the picture only stands there.")] public bool on = true;
        public bool online;
        public string star = "sliding-picture";
        [Min(1), Tooltip("Moves made to mix it up.")] public int mix = 60;
        [Tooltip("How fast a piece slides, in pieces a second.")] public float slides = 9f;
        public float fieldOfView = 40f;

        [Header("Words")]
        public string prompt = "Slide the picture together";
        public string title = "Moves: {0}";
        public string keys = "<color=#8FE3FF>W/A/S/D</color> slide a piece into the gap  <color=#8FE3FF>Esc</color> leave, it stays as it is  <color=#7F8C99>(pad: stick, B)</color>";
        public string againKeys = "<color=#8FE3FF>E/Space</color> mix it up again  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: A, B)</color>";
        public string won = "Done in {0} moves.";

        [Header("Sounds")]
        public CourseSounds.Cue slide = new CourseSounds.Cue(null, 0.4f, 0.08f);
        public CourseSounds.Cue win = new CourseSounds.Cue(null, 0.7f);

        private static SlideSettings _loaded;
        public static SlideSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<SlideSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<SlideSettings>();
            return _loaded;
        }
    }
}
