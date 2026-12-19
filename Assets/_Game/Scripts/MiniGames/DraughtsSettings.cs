using UnityEngine;

namespace ShiftJam
{
    /// <summary>Checkers' numbers, words and sounds (D-0501). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Checkers Settings")]
    public sealed class DraughtsSettings : ScriptableObject
    {
        public const string ResourceName = "DraughtsSettings";
        [Tooltip("The off switch: the board only stands there.")] public bool on = true;
        public bool online;
        public string star = "checkers";
        [Range(1, 7), Tooltip("How many moves the computer looks ahead.")] public int looksAhead = 4;
        [Range(0f, 1f), Tooltip("How often it looks only one move ahead.")] public float careless = 0.25f;
        public float thinkSeconds = 0.6f, stepSeconds = 0.3f;
        public float fieldOfView = 40f;

        [Header("Words")]
        public string prompt = "Play checkers";
        public string how = "Red is yours. A piece that can jump has to jump.";
        public string yours = "Your move   {0} to {1}";
        public string theirs = "The computer thinks   {0} to {1}";
        public string keys = "<color=#8FE3FF>WASD</color> or mouse  <color=#8FE3FF>E/Space/click</color> choose, then where to  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: stick, A, B)</color>";
        public string againKeys = "<color=#8FE3FF>E/Space</color> again  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: A, B)</color>";
        public string won = "You win, {0} pieces left.";
        public string lost = "The computer wins, {1} pieces left.";
        public string drawn = "A draw";

        [Header("Sounds")]
        public CourseSounds.Cue move = new CourseSounds.Cue(null, 0.6f, 0.05f);
        public CourseSounds.Cue take = new CourseSounds.Cue(null, 0.7f, 0.05f);
        public CourseSounds.Cue refused = new CourseSounds.Cue(null, 0.4f);
        public CourseSounds.Cue win = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue lose = new CourseSounds.Cue(null, 0.6f);

        private static DraughtsSettings _loaded;
        public static DraughtsSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<DraughtsSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<DraughtsSettings>();
            return _loaded;
        }
    }
}
