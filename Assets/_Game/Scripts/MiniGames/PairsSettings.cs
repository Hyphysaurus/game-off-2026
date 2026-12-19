using UnityEngine;

namespace ShiftJam
{
    /// <summary>The drawing pairs' numbers, words and sounds (D-0434). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Pairs Settings")]
    public sealed class PairsSettings : ScriptableObject
    {
        public const string ResourceName = "PairsSettings";
        [Tooltip("The off switch: the cards only lie there.")] public bool on = true;
        public bool online;
        public string star = "drawing-pairs";
        [Min(0), Tooltip("All pairs found with at most this many misses win the star.")] public int starMisses = 10;
        [Min(0.1f), Tooltip("Seconds two different cards stay open.")] public float look = 1.1f;
        [Min(0.05f)] public float flip = 0.28f;
        public float fieldOfView = 42f;

        [Header("Words")]
        public string sitPrompt = "Play pairs";
        public string turnPrompt = "Turn over";
        public string againPrompt = "Mix the cards";
        public string title = "Pairs: {0} of {1}   Misses: {2}";
        public string keys = "<color=#8FE3FF>W/A/S/D or mouse</color> choose  <color=#8FE3FF>E/click</color> turn over  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: stick, A, B)</color>";
        public string toyKeys = "Stand on a card and press <color=#8FE3FF>E</color>";
        public string doneKeys = "<color=#8FE3FF>E</color> mix again  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: A, B)</color>";
        public string done = "All pairs found, {0} misses.";
        public string starHint = "All pairs found, {0} misses. At most {1} wins a star.";

        [Header("Sounds")]
        public CourseSounds.Cue turn = new CourseSounds.Cue(null, 0.6f, 0.05f);
        public CourseSounds.Cue pair = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue finished = new CourseSounds.Cue(null, 0.7f);

        private static PairsSettings _loaded;
        public static PairsSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<PairsSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<PairsSettings>();
            return _loaded;
        }
    }
}
