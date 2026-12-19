using UnityEngine;

namespace ShiftJam
{
    /// <summary>The pinball table's numbers, words and sounds (D-0470). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Pinball Settings")]
    public sealed class PinSettings : ScriptableObject
    {
        public const string ResourceName = "PinSettings";
        [Tooltip("The off switch: the table only stands there.")] public bool on = true;
        public bool online;
        public string star = "pinball";
        [Min(1)] public int balls = 3;
        public int starPoints = 1500;

        [Header("Points")]
        public int bumper = 10;
        public int sling = 5, target = 25, allTargets = 100;

        [Header("The ball (the table is 10 wide, in seconds)")]
        public float pull = 12f;
        public float bumperKick = 8f, slingKick = 6f;
        [Tooltip("The plunger's speed, from and to.")] public Vector2 plunger = new Vector2(21f, 25f);
        [Tooltip("Flippers, in turns of a radian a second.")] public float flipUp = 18f, flipDown = 10f;
        public float fieldOfView = 40f;

        [Header("Words")]
        public string prompt = "Play pinball";
        public string title = "Points: {0}   Balls: {1}";
        public string launch = "<color=#8FE3FF>E/Space</color> shoot the ball  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: A, B)</color>";
        public string keys = "<color=#8FE3FF>A</color> left flipper  <color=#8FE3FF>D</color> right  <color=#8FE3FF>E/Space</color> both  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: stick, A, B)</color>";
        public string againKeys = "<color=#8FE3FF>E/Space</color> again  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: A, B)</color>";
        public string over = "Points: {0}. Best: {1}";
        public string starHint = "Points: {0}. {1} win a star.";

        [Header("Sounds")]
        public CourseSounds.Cue shoot = new CourseSounds.Cue(null, 0.5f);
        public CourseSounds.Cue flip = new CourseSounds.Cue(null, 0.35f, 0.04f);
        public CourseSounds.Cue bump = new CourseSounds.Cue(null, 0.5f, 0.08f);
        public CourseSounds.Cue hit = new CourseSounds.Cue(null, 0.5f, 0.04f);
        public CourseSounds.Cue drain = new CourseSounds.Cue(null, 0.5f);
        public CourseSounds.Cue done = new CourseSounds.Cue(null, 0.7f);

        private static PinSettings _loaded;
        public static PinSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<PinSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<PinSettings>();
            return _loaded;
        }
    }
}
