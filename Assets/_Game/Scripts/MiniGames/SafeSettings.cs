using UnityEngine;

namespace ShiftJam
{
    /// <summary>The code safe's numbers, words and sounds (D-0438). Words are placeholders; the screen has capitals only.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Safe Settings")]
    public sealed class SafeSettings : ScriptableObject
    {
        public const string ResourceName = "SafeSettings";
        [Tooltip("The off switch: the safe only stands there.")] public bool on = true;
        public bool online;
        public string star = "code-safe";
        [Range(1, 10), Tooltip("Tries for one code (the screen holds ten).")] public int tries = 9;
        [Min(0.05f)] public float swing = 1.1f;
        public float openAngle = 105f;
        public float fieldOfView = 46f;

        [Header("Words")]
        public string prompt = "Crack the safe";
        public string title = "Four different digits. Tries left: {0}";
        public string keys = "<color=#8FE3FF>W/A/S/D or mouse</color> choose  <color=#8FE3FF>E/click</color> press  <color=#8FE3FF>Q</color> clear  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: stick, A, Y, B)</color>";
        public string opened = "The safe is open";
        public string shut = "The code was {0}";
        public string againKeys = "<color=#8FE3FF>E/Space</color> new code  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: A, B)</color>";
        public string screenTop = "CODE";
        public string screenPlace = "IN PLACE";
        public string screenRight = "ELSEWHERE";
        public string screenIdle = "FIND THE CODE";
        public string screenOpen = "OPEN";
        [Tooltip("What the two letter buttons do.")] public string screenFoot = "A: CLEAR   B: ENTER";

        [Header("Sounds")]
        public CourseSounds.Cue press = new CourseSounds.Cue(null, 0.6f, 0.04f);
        public CourseSounds.Cue tried = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue refused = new CourseSounds.Cue(null, 0.5f);
        public CourseSounds.Cue open = new CourseSounds.Cue(null, 0.8f);
        public CourseSounds.Cue close = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue win = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue lose = new CourseSounds.Cue(null, 0.6f);

        private static SafeSettings _loaded;
        public static SafeSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<SafeSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<SafeSettings>();
            return _loaded;
        }
    }
}
