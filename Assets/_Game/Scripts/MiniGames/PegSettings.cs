using UnityEngine;

namespace ShiftJam
{
    /// <summary>Marble solitaire's numbers, words and sounds (D-0473). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Marble Solitaire Settings")]
    public sealed class PegSettings : ScriptableObject
    {
        public const string ResourceName = "PegSettings";
        [Tooltip("The off switch: the board only lies there.")] public bool on = true;
        public bool online;
        public string star = "marble-solitaire";
        [Min(1), Tooltip("No more than this many left wins the star.")] public int starLeft = 3;
        public float jumpSeconds = 0.28f;
        public float fieldOfView = 40f;

        [Header("Words")]
        public string prompt = "Play marble solitaire";
        public string title = "Marbles left: {0}";
        public string keys = "<color=#8FE3FF>Move</color> choose  <color=#8FE3FF>E/Space</color> pick up  <color=#8FE3FF>Q</color> take back  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(mouse: click; pad: stick, A, Y, B)</color>";
        public string heldKeys = "<color=#8FE3FF>W/A/S/D</color> jump that way  <color=#8FE3FF>E/Space</color> put back  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(mouse: click a hole; pad: stick, A, B)</color>";
        public string againKeys = "<color=#8FE3FF>E/Space</color> again  <color=#8FE3FF>Q</color> take back  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: A, Y, B)</color>";
        public string how = "Jump a marble over its neighbour into a hole: the neighbour comes off.";
        public string over = "No more jumps. Left: {0}. Fewest: {1}";
        public string starHint = "No more jumps. Left: {0}. {1} or fewer win a star.";

        [Header("Sounds")]
        public CourseSounds.Cue lift = new CourseSounds.Cue(null, 0.4f, 0.06f);
        public CourseSounds.Cue jump = new CourseSounds.Cue(null, 0.6f, 0.06f);
        public CourseSounds.Cue refused = new CourseSounds.Cue(null, 0.5f);
        public CourseSounds.Cue win = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue lose = new CourseSounds.Cue(null, 0.6f);

        private static PegSettings _loaded;
        public static PegSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<PegSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<PegSettings>();
            return _loaded;
        }
    }
}
