using UnityEngine;

namespace ShiftJam
{
    /// <summary>Four in a row: numbers, words and sounds (D-0442). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Four Settings")]
    public sealed class FourSettings : ScriptableObject
    {
        public const string ResourceName = "FourSettings";
        [Tooltip("The off switch: the board only stands there.")] public bool on = true;
        public bool online;
        public string star = "four-in-a-row";
        [Range(1, 6), Tooltip("How many moves the computer looks ahead.")] public int looksAhead = 4;
        [Range(0f, 1f), Tooltip("How often it moves without looking ahead at all.")] public float careless = 0.15f;
        [Min(0f)] public float thinkSeconds = 0.5f;
        [Min(1f), Tooltip("How fast a disc falls (world units a second, a second).")] public float pull = 120f;
        public float fieldOfView = 42f;

        [Header("Words")]
        public string prompt = "Play four in a row";
        public string yours = "Your turn";
        public string theirs = "The computer's turn";
        public string won = "You win";
        public string lost = "The computer wins";
        public string drawn = "The board is full";
        public string keys = "<color=#8FE3FF>A/D or mouse</color> choose  <color=#8FE3FF>E/click</color> drop  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: stick, A, B)</color>  You are red.";
        public string againKeys = "<color=#8FE3FF>E/Space</color> again  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: A, B)</color>";

        [Header("Sounds")]
        public CourseSounds.Cue drop = new CourseSounds.Cue(null, 0.6f, 0.05f);
        public CourseSounds.Cue refused = new CourseSounds.Cue(null, 0.5f);
        public CourseSounds.Cue win = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue lose = new CourseSounds.Cue(null, 0.6f);

        private static FourSettings _loaded;
        public static FourSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<FourSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<FourSettings>();
            return _loaded;
        }
    }
}
