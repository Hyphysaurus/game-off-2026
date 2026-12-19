using UnityEngine;

namespace ShiftJam
{
    /// <summary>The rail puzzle's numbers, words and sounds (D-0472). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Rail Puzzle Settings")]
    public sealed class RailSettings : ScriptableObject
    {
        public const string ResourceName = "RailSettings";
        [Tooltip("The off switch: the board only lies there.")] public bool on = true;
        public bool online;
        public string star = "rail-puzzle";
        [Tooltip("One board after the other: the shortest line each may have, in pieces.")] public int[] lengths = { 7, 10, 13 };
        [Tooltip("Seconds for all the boards together.")] public float seconds = 80f;
        [Tooltip("Each board done gives this many more.")] public float more = 8f;
        public float trainSpeed = 14f;
        public float fieldOfView = 40f;

        [Header("Words")]
        public string prompt = "Lay the rails";
        public string title = "Board {0} of {1}";
        public string keys = "<color=#8FE3FF>Move</color> choose  <color=#8FE3FF>E/Space</color> turn a piece  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(mouse: click; pad: stick, A, B)</color>";
        public string againKeys = "<color=#8FE3FF>E/Space</color> again  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: A, B)</color>";
        public string how = "Bring the train to the station. Gold rails are joined to it.";
        public string won = "All boards done, with {0} seconds left.";
        public string late = "Out of time on board {0} of {1}.";

        [Header("Sounds")]
        public CourseSounds.Cue turn = new CourseSounds.Cue(null, 0.5f, 0.06f);
        public CourseSounds.Cue joined = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue win = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue lose = new CourseSounds.Cue(null, 0.6f);

        private static RailSettings _loaded;
        public static RailSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<RailSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<RailSettings>();
            return _loaded;
        }
    }
}
