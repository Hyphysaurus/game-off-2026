using UnityEngine;

namespace ShiftJam
{
    /// <summary>The cup shuffle's numbers, words and sounds (D-0441). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Cup Settings")]
    public sealed class CupSettings : ScriptableObject
    {
        public const string ResourceName = "CupSettings";
        [Tooltip("The off switch: the cups only stand there.")] public bool on = true;
        public bool online;
        public string star = "cup-shuffle";
        [Min(1), Tooltip("This many right in one game win the star.")] public int starRounds = 8;
        [Min(1), Tooltip("The game is over at this many wrong ones.")] public int wrongs = 3;

        [Header("The shuffle (x at the first round, y from the hardest on)")]
        public Vector2 swapSeconds = new Vector2(0.62f, 0.25f);
        public Vector2Int swaps = new Vector2Int(3, 10);
        [Min(1)] public int hardestRound = 9;
        [Min(0.1f)] public float showSeconds = 1.3f, revealSeconds = 1.2f;

        [Header("Looks (world units)")]
        public float lift = 6f;
        public float around = 6.4f;
        public float fieldOfView = 42f;

        [Header("Words")]
        public string prompt = "Play the cup shuffle";
        public string title = "Right: {0}   Wrong: {1} of {2}";
        public string watch = "Watch the ball.  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: B)</color>";
        public string pick = "Where is it?  <color=#8FE3FF>A/D or mouse</color> choose  <color=#8FE3FF>E/click</color> lift  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: stick, A, B)</color>";
        public string over = "Right: {0}. Best: {1}";
        public string starHint = "Right: {0}. {1} in one game win a star.";
        public string againKeys = "<color=#8FE3FF>E/Space</color> again  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: A, B)</color>";

        [Header("Sounds")]
        public CourseSounds.Cue slide = new CourseSounds.Cue(null, 0.35f, 0.08f);
        public CourseSounds.Cue raise = new CourseSounds.Cue(null, 0.5f, 0.05f);
        public CourseSounds.Cue right = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue wrong = new CourseSounds.Cue(null, 0.5f);
        public CourseSounds.Cue done = new CourseSounds.Cue(null, 0.7f);

        private static CupSettings _loaded;
        public static CupSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<CupSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<CupSettings>();
            return _loaded;
        }
    }
}
