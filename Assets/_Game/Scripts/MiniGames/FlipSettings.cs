using UnityEngine;

namespace ShiftJam
{
    /// <summary>Reversi's numbers, words and sounds (D-0466). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Reversi Settings")]
    public sealed class FlipSettings : ScriptableObject
    {
        public const string ResourceName = "FlipSettings";
        [Tooltip("The off switch: the board only lies there.")] public bool on = true;
        public bool online;
        public string star = "reversi";
        [Min(1), Tooltip("How many moves the computer looks ahead.")] public int looksAhead = 3;
        [Range(0f, 1f), Tooltip("How often it looks only one move ahead.")] public float careless = 0.35f;
        [Tooltip("Small marks where the player may go.")] public bool showMoves = true;
        public float thinkSeconds = 0.7f, flipSeconds = 0.35f;
        public float fieldOfView = 42f;

        [Header("Words")]
        public string prompt = "Play Reversi";
        public string yours = "Your move. Black: {0}   White: {1}";
        public string theirs = "White is thinking. Black: {0}   White: {1}";
        public string keys = "<color=#8FE3FF>Move</color> choose  <color=#8FE3FF>E/Space</color> put down  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(mouse: click; pad: stick, A, B)</color>";
        public string how = "Shut white in between two blacks and it turns black.";
        public string againKeys = "<color=#8FE3FF>E/Space</color> again  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: A, B)</color>";
        public string youPass = "No move for black: white goes again.";
        public string theyPass = "No move for white: you go again.";
        public string won = "Won, {0} to {1}.";
        public string lost = "Lost, {0} to {1}.";
        public string drawn = "Drawn, {0} to {1}.";

        [Header("Sounds")]
        public CourseSounds.Cue put = new CourseSounds.Cue(null, 0.6f, 0.06f);
        public CourseSounds.Cue refused = new CourseSounds.Cue(null, 0.5f);
        public CourseSounds.Cue win = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue lose = new CourseSounds.Cue(null, 0.6f);

        private static FlipSettings _loaded;
        public static FlipSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<FlipSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<FlipSettings>();
            return _loaded;
        }
    }
}
