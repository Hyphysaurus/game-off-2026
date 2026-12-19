using UnityEngine;

namespace ShiftJam
{
    /// <summary>Shuffleboard's numbers, words and sounds (D-0475). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Shuffleboard Settings")]
    public sealed class ShuffleSettings : ScriptableObject
    {
        public const string ResourceName = "ShuffleSettings";
        [Tooltip("The off switch: the lane only lies there.")] public bool on = true;
        public bool online;
        public string star = "shuffleboard";
        [Min(1), Tooltip("Discs each side slides.")] public int each = 4;
        [Tooltip("The star: win, with at least this many points.")] public int starPoints = 6;

        [Header("World units, seconds. Changing the lane needs a new landing.")]
        public float wide = 9f, lane = 30f;
        [Tooltip("From the near end to the middle of the rings.")] public float rings = 24f;
        public float[] ringRadius = { 1.5f, 3f, 4.4f };
        public int[] ringPoints = { 5, 3, 1 };
        public float disc = 0.85f;
        public float slowest = 9f, fastest = 26f, drag = 9f;
        [Range(0f, 1f), Tooltip("How much of a knock is passed on.")] public float bounce = 0.92f;
        [Tooltip("Degrees to either side, and a second.")] public float widest = 14f, turns = 9f;
        [Tooltip("Holding this long fills the strength; then it falls again.")] public float fills = 1.4f;

        [Header("The computer")]
        public float thinks = 0.9f;
        [Tooltip("Degrees off, and share of the speed off, at most.")] public float offAim = 5.5f, offStrength = 0.22f;
        [Range(0f, 1f), Tooltip("How often it goes for your best disc.")] public float knocks = 0.2f;
        public float fieldOfView = 42f;

        [Header("Words")]
        public string prompt = "Play shuffleboard";
        public string title = "You {0}   Computer {1}   Discs: {2}";
        public string keys = "<color=#8FE3FF>A/D</color> aim  hold <color=#8FE3FF>E/Space</color> for strength  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: stick, A, B)</color>";
        public string waitKeys = "The computer slides.  <color=#8FE3FF>Esc</color> leave";
        public string againKeys = "<color=#8FE3FF>E/Space</color> again  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: A, B)</color>";
        public string how = "Yours are blue. The rings count {0}, {1} and {2} once all discs have been slid.";
        public string won = "You win, {0} to {1}.";
        public string starHint = "You win, {0} to {1}. Winning with {2} or more wins a star.";
        public string lost = "The computer wins, {1} to {0}.";
        public string drawn = "A draw, {0} each.";

        [Header("Sounds")]
        public CourseSounds.Cue slid = new CourseSounds.Cue(null, 0.5f, 0.06f);
        public CourseSounds.Cue knock = new CourseSounds.Cue(null, 0.6f, 0.08f);
        public CourseSounds.Cue win = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue lose = new CourseSounds.Cue(null, 0.6f);

        private static ShuffleSettings _loaded;
        public static ShuffleSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<ShuffleSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<ShuffleSettings>();
            return _loaded;
        }
    }
}
