using UnityEngine;

namespace ShiftJam
{
    /// <summary>The koi pond's numbers, words and sounds (D-0450). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Koi Settings")]
    public sealed class KoiSettings : ScriptableObject
    {
        public const string ResourceName = "KoiSettings";
        [Tooltip("The off switch: the koi only swim there.")] public bool on = true;
        public bool online;
        public string star = "koi-pond";
        [Min(1), Tooltip("This many koi landed in one round win the star.")] public int starKoi = 5;
        [Min(1), Tooltip("This many lost end the round.")] public int lost = 3;

        [Header("The water (world units, seconds)")]
        public Vector2 half = new Vector2(14f, 8f);
        public float floatSpeed = 9f;
        [Tooltip("How fast the koi swim: x about, y fleeing.")] public Vector2 swim = new Vector2(2.2f, 11f);
        [Tooltip("A still float this near is noticed.")] public float notice = 9f;
        [Tooltip("The float has to lie still this long.")] public float still = 0.5f;
        [Tooltip("A frightened koi stays away this long.")] public float fright = 5f;

        [Header("The bite")]
        [Tooltip("Nibbles before the bite, fewest and most.")] public Vector2Int nibbles = new Vector2Int(1, 3);
        public Vector2 between = new Vector2(0.55f, 1.1f);
        [Tooltip("Time to strike: x for the first koi, y from the last star koi on.")] public Vector2 strike = new Vector2(0.7f, 0.45f);

        [Header("The line")]
        [Tooltip("Of the whole way, each second.")] public float reel = 0.2f;
        public Vector2 calm = new Vector2(0.9f, 1.9f), pull = new Vector2(0.6f, 1.2f);
        [Tooltip("Strain each second while it pulls and the line is held; more for each koi landed.")] public float strain = 1.1f;
        public float strainMore = 0.06f, ease = 1.2f;
        public float shown = 1.6f;
        public float fieldOfView = 48f;

        [Header("Words")]
        public string prompt = "Fish for koi";
        public string title = "Koi: {0}   Lost: {1} of {2}";
        public string wait = "<color=#8FE3FF>W/A/S/D</color> move the float, then let it lie still near a koi  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: stick, B)</color>";
        public string nibble = "It nibbles. Wait until the float goes under, then <color=#8FE3FF>E/Space</color>  <color=#7F8C99>(pad: A)</color>";
        public string bite = "Now! <color=#8FE3FF>E/Space</color>  <color=#7F8C99>(pad: A)</color>";
        public string hold = "Hold <color=#8FE3FF>E/Space</color> to pull it in  <color=#7F8C99>(pad: A)</color>";
        public string letGo = "It pulls: let go before the line breaks";
        public string landed = "Landed. It goes back in the water.", scared = "Too early: it swam off.", missed = "Too late.", broke = "The line broke.", off = "It got off.";
        public string over = "Koi: {0}. Best: {1}";
        public string starHint = "Koi: {0}. {1} in one round win a star.";
        public string againKeys = "<color=#8FE3FF>E/Space</color> again  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: A, B)</color>";

        [Header("Sounds")]
        public CourseSounds.Cue dip = new CourseSounds.Cue(null, 0.25f, 0.1f);
        public CourseSounds.Cue under = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue land = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue lose = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue done = new CourseSounds.Cue(null, 0.6f);

        private static KoiSettings _loaded;
        public static KoiSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<KoiSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<KoiSettings>();
            return _loaded;
        }
    }
}
