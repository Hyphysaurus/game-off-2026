using UnityEngine;

namespace ShiftJam
{
    /// <summary>The numbers, words and sounds of the hunt in the claw machine (D-0432). Lengths are the machine's own units
    /// (x 28.54 in the room); the toy walks 0.27 a second. Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Claw Hunt Settings")]
    public sealed class ClawHuntSettings : ScriptableObject
    {
        public const string ResourceName = "ClawHuntSettings";
        [Tooltip("The off switch: no prompt in the case.")] public bool on = true;
        public bool online;
        public string star = "claw-hunt";
        [Min(1), Tooltip("This many coins picked up in one go win the star.")] public int starCoins = 20;

        [Header("The claw")]
        [Tooltip("How fast it follows the toy: at first, and at most.")] public Vector2 speed = new Vector2(0.24f, 0.5f);
        [Tooltip("Seconds it hangs still over a place before it drops: at first, and at least.")] public Vector2 warn = new Vector2(0.6f, 0.2f);
        [Min(0f), Tooltip("It aims this far ahead of where the toy is walking, at most.")] public float ahead = 0.15f;
        [Min(1), Tooltip("Coins until it is at its quickest.")] public int quickestAt = 30;
        [Min(0.1f)] public float dropSpeed = 1.7f;
        [Min(0.1f)] public float riseSpeed = 0.9f;
        [Min(0f), Tooltip("Seconds it stays down, closed.")] public float hold = 0.35f;
        [Min(0f), Tooltip("This near the toy it stops and drops.")] public float near = 0.035f;
        [Min(0.5f), Tooltip("It drops after following for this long, near or not.")] public float longest = 3f;
        [Min(0.01f), Tooltip("The toy is caught within this of the claw's middle.")] public float catchReach = 0.105f;
        [Min(0.01f)] public float pickReach = 0.055f;
        [Min(0.1f)] public float coinSize = 1.3f;
        public Color warnColour = new Color(1f, 0.35f, 0.25f, 0.9f);
        public Color followColour = new Color(1f, 0.85f, 0.35f, 0.45f);

        [Header("Words")]
        public string prompt = "Play claw hunt";
        public string title = "Claw hunt: {0}";
        public string keys = "Pick up coins. Keep out from under the claw.";
        public string over = "Caught! {0} coins. Best: {1}";
        public string starHint = "Caught! {0} coins. {1} win a star.";

        [Header("Sounds")]
        public CourseSounds.Cue start = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue coin = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue warning = new CourseSounds.Cue(null, 0.5f);
        public CourseSounds.Cue caught = new CourseSounds.Cue(null, 0.7f);

        private static ClawHuntSettings _loaded;
        public static ClawHuntSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<ClawHuntSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<ClawHuntSettings>();
            return _loaded;
        }
    }
}
