using UnityEngine;

namespace ShiftJam
{
    /// <summary>The chess and checkers board's numbers, words and sounds (D-0422). Words are placeholders, his to rewrite.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Board Table Settings")]
    public sealed class BoardTableSettings : ScriptableObject
    {
        public const string ResourceName = "BoardTableSettings";
        [Tooltip("The off switch: the board stays, nothing on it can be played.")] public bool on = true;
        [Tooltip("Playable in an online party (each sees only their own game).")] public bool online;

        [Header("The computer")]
        [Range(1, 4), Tooltip("Chess: moves it looks ahead. 1 is a beginner, 3 plays a decent game.")] public int chessDepth = 2;
        [Min(0), Tooltip("Chess: how much worse than its best move it may play (100 = a pawn). Higher is easier.")] public int chessSlack = 60;
        [Range(1, 10)] public int checkersDepth = 3;
        [Min(0), Tooltip("100 = one checker.")] public int checkersSlack = 25;
        [Min(0f), Tooltip("It never answers faster than this.")] public float thinkAtLeast = 0.7f;
        [Range(0.5f, 8f), Tooltip("Milliseconds of thinking in one frame.")] public float thinkPerFrame = 3f;

        [Header("Mate in one puzzles (FEN lines, light to move)")]
        public string[] puzzles =
        {
            "6k1/5ppp/8/8/8/8/5PPP/3R2K1 w - - 0 1",
            "k7/8/1K6/8/8/8/8/7R w - - 0 1",
            "7k/6pp/8/6N1/8/1Q6/6PP/6K1 w - - 0 1",
            "r1bqkb1r/pppp1ppp/2n2n2/4p2Q/2B1P3/8/PPPP1PPP/RNB1K1NR w KQkq - 0 1",
            "7k/R7/5N2/8/8/8/6PP/6K1 w - - 0 1",
            "6rk/6pp/8/6N1/8/8/6PP/6K1 w - - 0 1",
        };
        [Tooltip("The gold star for the first puzzle solved.")] public string puzzleStar = "chess-mate";
        [Min(0), Tooltip("Coins for the first win against the computer, once for each game and save slot.")] public int winCoins = 10;

        [Header("Moving")]
        [Min(0.05f)] public float slideSeconds = 0.35f;
        [Tooltip("How high a piece is lifted on its way, squares.")] public float lift = 0.35f;
        [Tooltip("The toy drags a piece this far in front of it, squares.")] public float dragAhead = 0.45f;
        public float fieldOfView = 42f;

        [Header("Colours on the squares")]
        public Color cursor = new Color(1f, 1f, 1f, 0.45f);
        public Color chosen = new Color(0.3f, 0.75f, 1f, 0.6f);
        public Color target = new Color(1f, 0.8f, 0.2f, 0.6f);
        public Color last = new Color(0.45f, 0.75f, 0.5f, 0.45f);
        public Color danger = new Color(1f, 0.25f, 0.2f, 0.65f);

        [Header("Words")]
        public string chess = "Chess";
        public string puzzle = "Checkmate in one";
        public string checkers = "Checkers";
        public string sitPrompt = "Play {0}";
        public string againPrompt = "Play again";
        public string pickPrompt = "Move the {0}";
        public string placePrompt = "Put it here";
        public string backPrompt = "Put it back";
        public string switchPrompt = "Change the game: {0}";
        public string[] pieceNames = { "pawn", "knight", "bishop", "rook", "queen", "king" };
        public string checkerName = "checker";
        public string yourMove = "{0}: your move";
        public string goOn = "{0}: jump again";
        public string check = "{0}: check!";
        public string thinking = "{0}: the computer is thinking";
        public string puzzleTitle = "Checkmate in one move";
        public string puzzleWrong = "Not checkmate. One move ends it, try again.";
        public string puzzleSolved = "Checkmate! That's it.";
        public string won = "{0}: you win!";
        public string lost = "{0}: the computer wins";
        public string draw = "{0}: a draw";
        public string keys = "<color=#8FE3FF>Move</color> choose  <color=#8FE3FF>E/Space</color> pick up, put down  <color=#8FE3FF>Q</color> other game  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(mouse: click; pad: stick, A, Y, B)</color>";

        [Header("Sounds")]
        public CourseSounds.Cue pick = new CourseSounds.Cue(null, 0.5f, 0.05f);
        public CourseSounds.Cue place = new CourseSounds.Cue(null, 0.8f, 0.06f);
        public CourseSounds.Cue take = new CourseSounds.Cue(null, 0.7f, 0.05f);
        public CourseSounds.Cue win = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue lose = new CourseSounds.Cue(null, 0.6f);

        private static BoardTableSettings _loaded;
        public static BoardTableSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<BoardTableSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<BoardTableSettings>();
            return _loaded;
        }
    }
}
