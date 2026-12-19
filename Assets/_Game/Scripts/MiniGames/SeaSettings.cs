using UnityEngine;

namespace ShiftJam
{
    /// <summary>The sea battle's numbers, words and sounds (D-0469). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Sea Battle Settings")]
    public sealed class SeaSettings : ScriptableObject
    {
        public const string ResourceName = "SeaSettings";
        [Tooltip("The off switch: the boards only lie there.")] public bool on = true;
        public bool online;
        public string star = "sea-battle";
        [Tooltip("The ships of each side, in squares (land it again after a change here).")] public int[] ships = { 4, 3, 3, 2 };
        [Range(0f, 1f), Tooltip("How often the computer shoots anywhere instead of thinking.")] public float careless = 0.42f;
        public float shotSeconds = 0.55f, thinkSeconds = 0.5f;
        public float fieldOfView = 42f;

        [Header("Words")]
        public string prompt = "Play sea battle";
        public string yours = "Your shot. Their ships: {0}   Yours: {1}";
        public string theirs = "They shoot. Their ships: {0}   Yours: {1}";
        public string keys = "<color=#8FE3FF>Move</color> choose  <color=#8FE3FF>E/Space</color> shoot  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(mouse: click; pad: stick, A, B)</color>  Red is a hit, white is water.";
        public string againKeys = "<color=#8FE3FF>E/Space</color> again  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: A, B)</color>";
        public string sunk = "Sunk!";
        public string lostOne = "They sank one of yours.";
        public string won = "Won, with {0} ships left.";
        public string lost = "All your ships are sunk.";

        [Header("Sounds")]
        public CourseSounds.Cue shot = new CourseSounds.Cue(null, 0.4f, 0.06f);
        public CourseSounds.Cue hit = new CourseSounds.Cue(null, 0.6f, 0.06f);
        public CourseSounds.Cue water = new CourseSounds.Cue(null, 0.4f, 0.08f);
        public CourseSounds.Cue sinks = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue refused = new CourseSounds.Cue(null, 0.5f);
        public CourseSounds.Cue win = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue lose = new CourseSounds.Cue(null, 0.6f);

        private static SeaSettings _loaded;
        public static SeaSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<SeaSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<SeaSettings>();
            return _loaded;
        }
    }
}
