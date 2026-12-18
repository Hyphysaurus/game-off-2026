using UnityEngine;

namespace ShiftJam
{
    /// <summary>The playroom hoop's numbers, words and sounds (D-0423). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Hoop Settings")]
    public sealed class HoopSettings : ScriptableObject
    {
        public const string ResourceName = "HoopSettings";
        [Tooltip("The off switch.")] public bool on = true;
        public bool online;

        [Header("A round")]
        [Min(5f)] public float seconds = 45f;
        [Min(1), Tooltip("Baskets in one round for the gold star.")] public int starBaskets = 6;
        public string star = "hoop-shots";
        [Min(0.2f), Tooltip("Seconds the light takes from one side to the other, at the start.")] public float sweepSeconds = 1.7f;
        [Range(0.5f, 1f), Tooltip("Each basket makes the light this much quicker (0.95 = 5 percent).")] public float quicker = 0.95f;
        [Min(0.1f)] public float quickestSweep = 0.85f;
        [Tooltip("How far the light goes to either side of the hoop's middle, world units.")] public float sweepWidth = 20f;

        [Header("What counts (world units from the hoop's middle)")]
        public float cleanWithin = 4.6f;
        [Tooltip("Too long by up to this, and straight: off the board and in.")] public float bankUpTo = 10f;
        public float rimWithin = 9f;

        [Header("The ball")]
        public float flySeconds = 0.85f;
        public float arc = 26f;
        public float fieldOfView = 44f;

        [Header("Toy")]
        [Min(0), Tooltip("Coins for the toy's first drop through the hoop.")] public int dunkCoins = 10;

        [Header("Words")]
        public string prompt = "Shoot hoops";
        public string title = "Baskets: {0}";
        public string aimKeys = "<color=#8FE3FF>E/Space</color> stop the light over the hoop  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: A, B)</color>";
        public string over = "{0} baskets. Best: {1}";
        public string starHint = "{0} baskets. {1} in one round wins a star.";
        public string again = "Round over: {0}";
        public string againKeys = "<color=#8FE3FF>E/Space</color> again  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: A, B)</color>";
        public string dunk = "Slam dunk!";
        public string basket = "Basket!";

        [Header("Sounds")]
        public CourseSounds.Cue shoot = new CourseSounds.Cue(null, 0.5f, 0.05f);
        public CourseSounds.Cue score = new CourseSounds.Cue(null, 0.7f, 0.04f);
        public CourseSounds.Cue rim = new CourseSounds.Cue(null, 0.7f, 0.08f);
        public CourseSounds.Cue floor = new CourseSounds.Cue(null, 0.6f, 0.08f);
        public CourseSounds.Cue done = new CourseSounds.Cue(null, 0.6f);

        private static HoopSettings _loaded;
        public static HoopSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<HoopSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<HoopSettings>();
            return _loaded;
        }
    }
}
