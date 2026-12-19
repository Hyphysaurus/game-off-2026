using UnityEngine;

namespace ShiftJam
{
    /// <summary>The sandwich stand's numbers, words and sounds (D-0513). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Sandwich Stand Settings")]
    public sealed class LunchSettings : ScriptableObject
    {
        public const string ResourceName = "LunchSettings";
        [Tooltip("The off switch: it only stands there.")] public bool on = true;
        public bool online;
        public string star = "sandwich-stand";
        [Tooltip("So many orders in time win the star.")] public int orders = 8;
        public float seconds = 55f;
        [Tooltip("What lies between the breads, in the first order and in the last.")] public Vector2Int fillings = new Vector2Int(2, 5);
        [Tooltip("From this order on the example is covered after a moment (seconds for each piece).")] public int coveredFrom = 2;
        public float showsEach = 0.45f;
        [Tooltip("A wrong piece costs so many seconds.")] public float wrongCosts = 4f;
        public float fieldOfView = 42f;

        [Header("Words")]
        public string prompt = "Make sandwiches";
        public string title = "Orders: {0} of {1}";
        public string keys = "Stack the same from the bottom up.  <color=#8FE3FF>A D</color> or mouse  <color=#8FE3FF>E/Space/click</color> take  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: stick, A, B)</color>";
        public string againKeys = "<color=#8FE3FF>E/Space</color> again  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: A, B)</color>";
        public string won = "All {0} orders, with {1} seconds left.";
        public string lost = "{0} of {1} orders. All of them win a star.";

        [Header("Sounds")]
        public CourseSounds.Cue piece = new CourseSounds.Cue(null, 0.5f, 0.06f);
        public CourseSounds.Cue wrong = new CourseSounds.Cue(null, 0.5f);
        public CourseSounds.Cue order = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue win = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue lose = new CourseSounds.Cue(null, 0.6f);

        private static LunchSettings _loaded;
        public static LunchSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<LunchSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<LunchSettings>();
            return _loaded;
        }
    }
}
