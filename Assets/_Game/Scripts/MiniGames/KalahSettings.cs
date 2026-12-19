using UnityEngine;

namespace ShiftJam
{
    /// <summary>Mancala's numbers, words and sounds (D-0476). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Mancala Settings")]
    public sealed class KalahSettings : ScriptableObject
    {
        public const string ResourceName = "KalahSettings";
        [Tooltip("The off switch: it only lies there.")] public bool on = true;
        public bool online;
        public string star = "mancala";
        [Range(1, 6), Tooltip("Marbles in every hole at the start. Changing it needs a new landing.")] public int each = 4;
        public float thinks = 0.9f, dropSeconds = 0.17f, marbleSpeed = 26f;
        [Range(0f, 1f), Tooltip("How often the computer plays any hole at all.")] public float careless = 0.25f;
        public float fieldOfView = 40f;

        [Header("Words")]
        public string prompt = "Play mancala";
        public string title = "You {0}   Computer {1}";
        public string hole = "   This hole: {0}";
        public string keys = "<color=#8FE3FF>A/D</color> choose  <color=#8FE3FF>E/Space</color> hand out its marbles  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(mouse: click; pad: stick, A, B)</color>";
        public string waitKeys = "The computer plays.  <color=#8FE3FF>Esc</color> leave";
        public string againKeys = "<color=#8FE3FF>E/Space</color> again  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: A, B)</color>";
        public string how = "One marble for each hole on the way round. End in your own big hole on the right and you go again.";
        public string won = "You win, {0} to {1}.";
        public string lost = "The computer wins, {1} to {0}.";
        public string drawn = "A draw, {0} each.";

        [Header("Sounds")]
        public CourseSounds.Cue drop = new CourseSounds.Cue(null, 0.4f, 0.1f);
        public CourseSounds.Cue extra = new CourseSounds.Cue(null, 0.5f);
        public CourseSounds.Cue refused = new CourseSounds.Cue(null, 0.5f);
        public CourseSounds.Cue win = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue lose = new CourseSounds.Cue(null, 0.6f);

        private static KalahSettings _loaded;
        public static KalahSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<KalahSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<KalahSettings>();
            return _loaded;
        }
    }
}
