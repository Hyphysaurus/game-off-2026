using UnityEngine;

namespace ShiftJam
{
    /// <summary>Can Throw: numbers, words and sounds (D-0464). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Can Throw Settings")]
    public sealed class TinsSettings : ScriptableObject
    {
        public const string ResourceName = "TinsSettings";
        [Tooltip("The off switch: the table only stands there.")] public bool on = true;
        public bool online;
        public string star = "can-throw";
        [Min(1)] public int balls = 3;
        [Range(2, 4), Tooltip("Cans in the lowest row; each row above has one less.")] public int lowest = 4;

        [Header("World units, seconds")]
        public Vector2 can = new Vector2(1.3f, 2.3f);
        public float ball = 0.6f;
        public float aimSpeed = 4f;
        [Tooltip("Holding this long fills the strength; then it falls again.")] public float fills = 1.1f;
        [Range(0f, 1f), Tooltip("At this strength the ball goes where the mark is.")] public float right = 0.7f;
        [Tooltip("How much higher full strength goes than none.")] public float strength = 9f;
        [Tooltip("No throw is quite straight.")] public float scatter = 0.12f;
        public float flight = 0.45f;
        public float fieldOfView = 45f;

        [Header("Words")]
        public string prompt = "Throw at the cans";
        public string title = "Cans left: {0}   Balls: {1}";
        public string keys = "<color=#8FE3FF>W/A/S/D</color> aim  hold <color=#8FE3FF>E/Space</color> for strength, let go at the line  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: stick, A, B)</color>";
        public string againKeys = "<color=#8FE3FF>E/Space</color> again  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: A, B)</color>";
        public string won = "All down, with {0} balls left over.";
        public string lost = "Cans left: {0}. All of them down win a star.";

        [Header("Sounds")]
        public CourseSounds.Cue thrown = new CourseSounds.Cue(null, 0.4f, 0.08f);
        public CourseSounds.Cue hit = new CourseSounds.Cue(null, 0.7f, 0.08f);
        public CourseSounds.Cue missed = new CourseSounds.Cue(null, 0.4f, 0.06f);
        public CourseSounds.Cue win = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue lose = new CourseSounds.Cue(null, 0.6f);

        private static TinsSettings _loaded;
        public static TinsSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<TinsSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<TinsSettings>();
            return _loaded;
        }
    }
}
