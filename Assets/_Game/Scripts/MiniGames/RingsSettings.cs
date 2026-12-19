using UnityEngine;

namespace ShiftJam
{
    /// <summary>The ring toss's numbers, words and sounds (D-0535). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Ring Toss Settings")]
    public sealed class RingsSettings : ScriptableObject
    {
        public const string ResourceName = "RingsSettings";
        [Tooltip("The off switch: it only stands there.")] public bool on = true;
        public bool online;
        public string star = "ring-toss";
        public int rings = 10;
        [Tooltip("So many points win the star.")] public int points = 14;
        [Tooltip("Points for a peg of the near, the middle and the far row.")] public int[] row = { 1, 2, 3 };
        [Tooltip("How far the bar throws, empty and full, world units.")] public Vector2 far = new Vector2(5f, 14.5f);
        [Tooltip("Seconds in which the bar fills; then it empties again.")] public float fill = 1.7f;
        [Tooltip("How far to the side, degrees, and how fast the keys turn.")] public float side = 17f, turn = 16f;
        [Tooltip("A ring this near to a peg falls on it.")] public float catches = 0.46f;
        public float fieldOfView = 42f;

        [Header("Words")]
        public string prompt = "Ring toss";
        public string title = "Points: {0} of {1}   Rings: {2}";
        public string keys = "<color=#8FE3FF>A/D</color> or mouse aim.  Hold <color=#8FE3FF>E/Space/click</color> for the distance, let go to throw.  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: stick, A, B)</color>";
        public string againKeys = "<color=#8FE3FF>E/Space</color> again  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: A, B)</color>";
        public string won = "{0} points. A star.";
        public string lost = "{0} points. {1} win a star.";

        [Header("Sounds")]
        public CourseSounds.Cue toss = new CourseSounds.Cue(null, 0.4f, 0.06f);
        public CourseSounds.Cue ringed = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue miss = new CourseSounds.Cue(null, 0.5f, 0.06f);
        public CourseSounds.Cue win = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue lose = new CourseSounds.Cue(null, 0.6f);

        private static RingsSettings _loaded;
        public static RingsSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<RingsSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<RingsSettings>();
            return _loaded;
        }
    }
}
