using UnityEngine;

namespace ShiftJam
{
    /// <summary>The dart board's numbers, words and sounds (D-0462). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Darts Settings")]
    public sealed class DartsSettings : ScriptableObject
    {
        public const string ResourceName = "DartsSettings";
        [Tooltip("The off switch: the board only stands there.")] public bool on = true;
        public bool online;
        public string star = "darts";
        [Min(1)] public int darts = 9;
        public int starPoints = 260;

        [System.Serializable] public struct Ring { [Tooltip("Its edge; the board's edge is 1.")] public float edge; public int points; }
        [Tooltip("From the middle outwards.")]
        public Ring[] rings = { new Ring { edge = 0.1f, points = 50 }, new Ring { edge = 0.24f, points = 30 }, new Ring { edge = 0.45f, points = 20 }, new Ring { edge = 0.72f, points = 10 }, new Ring { edge = 1f, points = 5 } };

        [Header("The hand (the board's edge is 1)")]
        public float aimSpeed = 0.9f;
        [Tooltip("How far the hand sways: loose, and at its steadiest.")] public float loose = 0.6f, steady = 0.04f;
        [Tooltip("Seconds of holding until it is steadiest, and until it starts to shake.")] public float steadyAfter = 1f, shakesAfter = 1.9f;
        public float flight = 0.28f;
        public float fieldOfView = 42f;

        [Header("Words")]
        public string prompt = "Play darts";
        public string title = "Points: {0}   Darts: {1}";
        public string keys = "<color=#8FE3FF>W/A/S/D</color> aim  hold <color=#8FE3FF>E/Space</color> to steady, let go to throw  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: stick, A, B)</color>";
        public string hit = "{0} points.";
        public string missed = "Beside the board.";
        public string over = "Points: {0}. Best: {1}";
        public string starHint = "Points: {0}. {1} win a star.";
        public string againKeys = "<color=#8FE3FF>E/Space</color> again  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: A, B)</color>";

        [Header("Sounds")]
        public CourseSounds.Cue thrown = new CourseSounds.Cue(null, 0.4f, 0.08f);
        public CourseSounds.Cue stuck = new CourseSounds.Cue(null, 0.6f, 0.06f);
        public CourseSounds.Cue bull = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue done = new CourseSounds.Cue(null, 0.7f);

        private static DartsSettings _loaded;
        public static DartsSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<DartsSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<DartsSettings>();
            return _loaded;
        }
    }
}
