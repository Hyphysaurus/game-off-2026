using UnityEngine;

namespace ShiftJam
{
    /// <summary>Colour Belt's numbers, words and sounds (D-0483). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Colour Belt Settings")]
    public sealed class SortSettings : ScriptableObject
    {
        public const string ResourceName = "SortSettings";
        [Tooltip("The off switch: it only lies there.")] public bool on = true;
        public bool online;
        public string star = "colour-belt";
        [Min(1)] public int starPieces = 30;
        [Min(1)] public int lives = 3;
        [Tooltip("Seconds for one piece: at first, this much less with each, never less than the last.")] public float first = 2.4f, less = 0.045f, shortest = 0.85f;
        [Min(1), Tooltip("After so many pieces two boxes change places.")] public int swapAfter = 8;
        [Tooltip("The belt stands still this long when they do.")] public float swapSeconds = 1.5f;
        public float fieldOfView = 42f;

        [Header("Words")]
        public string prompt = "Sort the colours";
        public string title = "Sorted: {0}   Lives: {1}";
        public string keys = "<color=#8FE3FF>A</color> left  <color=#8FE3FF>S</color> near  <color=#8FE3FF>D</color> right  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: stick, B)</color>";
        public string againKeys = "<color=#8FE3FF>E/Space</color> again  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: A, B)</color>";
        public string how = "Into the box with the same colour and the same dots. The shape does not matter.";
        public string swap = "The boxes change places";
        public string over = "{0} sorted. Best: {1}";
        public string starHint = "{0} sorted. {1} win a star.";

        [Header("Sounds")]
        public CourseSounds.Cue right = new CourseSounds.Cue(null, 0.5f, 0.06f);
        public CourseSounds.Cue wrong = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue swapped = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue win = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue done = new CourseSounds.Cue(null, 0.6f);

        private static SortSettings _loaded;
        public static SortSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<SortSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<SortSettings>();
            return _loaded;
        }
    }
}
