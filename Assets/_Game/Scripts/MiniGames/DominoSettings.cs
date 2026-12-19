using UnityEngine;

namespace ShiftJam
{
    /// <summary>The domino line's numbers, words and sounds (D-0445). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Domino Settings")]
    public sealed class DominoSettings : ScriptableObject
    {
        public const string ResourceName = "DominoSettings";
        [Tooltip("The off switch: the board only lies there.")] public bool on = true;
        public bool online;
        public string star = "domino-line";
        [Min(1), Tooltip("This many boards in a row win the star.")] public int starBoards = 4;

        [Header("The board (world units, degrees, seconds)")]
        public Vector2 half = new Vector2(24f, 16f);
        [Range(2, 6)] public int pawns = 5;
        public float speed = 12f, turn = 190f;
        [Tooltip("From one domino to the next.")] public float apart = 1.5f;
        [Tooltip("This near to a pawn the line knocks it down.")] public float reach = 2f;
        [Tooltip("Nearer than this to its own line it ends there.")] public float cross = 0.9f;
        [Tooltip("Dominoes for the shortest way, times this: x on the first board, y from the last star board on.")] public Vector2 spare = new Vector2(1.75f, 1.3f);

        [Header("The fall")]
        public float fallEach = 0.035f, fallSeconds = 0.22f, after = 0.9f;
        public float fieldOfView = 50f;

        [Header("Words")]
        public string prompt = "Lay dominoes";
        public string title = "Board {0}   Dominoes: {1}   Pawns: {2} of {3}";
        public string keys = "<color=#8FE3FF>A/D</color> steer  <color=#8FE3FF>E/Space</color> start, or let them fall  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: stick, A, B)</color>  Pass every pawn.";
        public string over = "Boards: {0}. Best: {1}";
        public string starHint = "Boards: {0}. {1} in a row win a star.";
        public string againKeys = "<color=#8FE3FF>E/Space</color> again  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: A, B)</color>";

        [Header("Sounds")]
        public CourseSounds.Cue lay = new CourseSounds.Cue(null, 0.3f, 0.08f);
        public CourseSounds.Cue pass = new CourseSounds.Cue(null, 0.5f);
        public CourseSounds.Cue fall = new CourseSounds.Cue(null, 0.4f, 0.1f);
        public CourseSounds.Cue pawn = new CourseSounds.Cue(null, 0.6f, 0.06f);
        public CourseSounds.Cue done = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue lost = new CourseSounds.Cue(null, 0.6f);

        private static DominoSettings _loaded;
        public static DominoSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<DominoSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<DominoSettings>();
            return _loaded;
        }
    }
}
