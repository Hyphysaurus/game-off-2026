using UnityEngine;

namespace ShiftJam
{
    /// <summary>The puck table's numbers, words and sounds (D-0435). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Hockey Settings")]
    public sealed class HockeySettings : ScriptableObject
    {
        public const string ResourceName = "HockeySettings";
        [Tooltip("The off switch: the table only stands there.")] public bool on = true;
        public bool online;
        public string star = "puck-table";
        [Min(1)] public int goals = 5;

        [Header("World units, seconds")]
        public Vector2 half = new Vector2(13f, 21f);
        public float goalHalf = 6f;
        public float puck = 1.7f, pusher = 2.4f;
        public float mySpeed = 62f;
        [Tooltip("The other side's pusher: how fast, and how far off it aims.")] public float itsSpeed = 27f;
        public float itsError = 1.6f;
        public float topSpeed = 78f;
        [Tooltip("How quickly the puck slows by itself, a second.")] public float drag = 0.3f;
        [Range(0f, 1f)] public float bounce = 0.88f;
        public float wait = 0.9f;
        public float fieldOfView = 44f;

        [Header("Words")]
        public string prompt = "Play puck";
        public string title = "You {0} : {1} House";
        public string keys = "<color=#8FE3FF>mouse or W/A/S/D</color> move  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: stick, B)</color>";
        public string won = "You win {0} : {1}";
        public string lost = "The house wins {1} : {0}";
        public string againKeys = "<color=#8FE3FF>E/Space</color> again  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: A, B)</color>";

        [Header("Sounds")]
        public CourseSounds.Cue hit = new CourseSounds.Cue(null, 0.6f, 0.06f);
        public CourseSounds.Cue wall = new CourseSounds.Cue(null, 0.4f, 0.06f);
        public CourseSounds.Cue goal = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue against = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue win = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue lose = new CourseSounds.Cue(null, 0.6f);

        private static HockeySettings _loaded;
        public static HockeySettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<HockeySettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<HockeySettings>();
            return _loaded;
        }
    }
}
