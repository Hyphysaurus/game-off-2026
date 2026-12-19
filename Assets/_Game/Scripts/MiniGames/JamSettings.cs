using UnityEngine;

namespace ShiftJam
{
    /// <summary>The parking jam's boards, numbers, words and sounds (D-0447). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Parking Jam Settings")]
    public sealed class JamSettings : ScriptableObject
    {
        public const string ResourceName = "JamSettings";
        [Tooltip("The off switch: the cars only stand there.")] public bool on = true;
        public bool online;
        public string star = "parking-jam";
        [Min(1), Tooltip("This many boards solved win the star.")] public int starBoards = 5;

        [System.Serializable]
        public struct Board
        {
            [Tooltip("36 letters, row by row from the far left: a dot is free, each letter a car (2 or 3 in line). A is the one that has to get out, in the third row.")] public string cells;
            [Tooltip("The fewest moves there are (worked out by the lander).")] public int best;
        }
        [Tooltip("Found and solved by the lander; kept when there are any.")] public Board[] boards = new Board[0];

        [Header("Play (world units, seconds)")]
        public float cell = 3.2f;
        [Tooltip("Cells a second.")] public float drive = 9f;
        public float outSeconds = 0.9f;
        public float fieldOfView = 45f;

        [Header("Words")]
        public string prompt = "Parking jam";
        public string title = "Board {0} of {1}   Moves: {2}   Fewest: {3}";
        public string pick = "Get the lit car out.  <color=#8FE3FF>W/A/S/D or mouse</color> choose  <color=#8FE3FF>E/click</color> take a car  <color=#8FE3FF>Q</color> start over  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: stick, A, Y, B)</color>";
        public string held = "<color=#8FE3FF>W/A/S/D</color> drive it  <color=#8FE3FF>E</color> let go  or click a free place in its line  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: stick, A, B)</color>";
        public string solved = "Out in {0} moves. Fewest: {1}";
        public string starHint = "Boards: {0}. {1} win a star.";
        public string all = "Every board solved.";

        [Header("Sounds")]
        public CourseSounds.Cue take = new CourseSounds.Cue(null, 0.5f);
        public CourseSounds.Cue move = new CourseSounds.Cue(null, 0.4f, 0.06f);
        public CourseSounds.Cue stuck = new CourseSounds.Cue(null, 0.4f);
        public CourseSounds.Cue done = new CourseSounds.Cue(null, 0.7f);

        private static JamSettings _loaded;
        public static JamSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<JamSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<JamSettings>();
            return _loaded;
        }
    }
}
