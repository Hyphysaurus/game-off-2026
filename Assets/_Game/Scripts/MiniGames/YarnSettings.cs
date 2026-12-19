using UnityEngine;

namespace ShiftJam
{
    /// <summary>The yarn untangling's rounds, words and sounds (D-0534). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Yarn Settings")]
    public sealed class YarnSettings : ScriptableObject
    {
        public const string ResourceName = "YarnSettings";
        [Tooltip("The off switch: it only stands there.")] public bool on = true;
        public bool online;
        public string star = "yarn";
        [Tooltip("How many balls each round has.")] public int[] balls = { 5, 7, 9, 11, 13 };
        [Tooltip("How fast a held ball goes with the keys, board units a second.")] public float speed = 9f;
        [Tooltip("The untangled yarn is shown so long.")] public float show = 1.3f;
        public float fieldOfView = 42f;

        [Header("Words")]
        public string prompt = "Untangle the yarn";
        public string title = "Round {0} of {1}   Crossed: {2}";
        public string keys = "Move the balls until no yarn crosses.  <color=#8FE3FF>WASD</color> or mouse  <color=#8FE3FF>E/Space/click</color> take, put  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: stick, A, B)</color>";
        public string againKeys = "<color=#8FE3FF>E/Space</color> again  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: A, B)</color>";
        public string won = "All {0} rounds in {1} moves.";

        [Header("Sounds")]
        public CourseSounds.Cue take = new CourseSounds.Cue(null, 0.45f, 0.05f);
        public CourseSounds.Cue put = new CourseSounds.Cue(null, 0.5f, 0.05f);
        public CourseSounds.Cue round = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue win = new CourseSounds.Cue(null, 0.7f);

        private static YarnSettings _loaded;
        public static YarnSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<YarnSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<YarnSettings>();
            return _loaded;
        }
    }
}
