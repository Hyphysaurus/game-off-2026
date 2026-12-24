using UnityEngine;

namespace ShiftJam
{
    /// <summary>The toy helicopter's numbers, words and sounds (D-0437). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Flight Settings")]
    public sealed class FlightSettings : ScriptableObject
    {
        public const string ResourceName = "FlightSettings";
        [Tooltip("The off switch: the helicopter only stands there.")] public bool on = true;
        public bool online;
        public string star = "helicopter-rings";
        [Min(1f), Tooltip("All the rings within this many seconds win the star.")] public float starSeconds = 55f;

        [Header("Flying (world units, degrees, seconds)")]
        public float speed = 44f;
        public float back = 18f;
        public float quickness = 1.8f;
        public float turn = 115f;
        public float turnQuickness = 6f;
        public float climb = 27f, sink = 13f;
        public float climbQuickness = 3.5f;
        public float size = 3f;
        public float ringReach = 8.2f;

        [Header("Foam darts (D-0557). F or the left mouse button: the two miniguns; Q: a missile")]
        [Tooltip("Prefabs/Combat/FoamDart. Empty: no guns.")] public Projectile dart;
        [Min(0.5f), Tooltip("Darts a second, left and right in turn.")] public float dartsPerSecond = 12f;
        public float dartDamage = 8f, dartKnock = 5f, dartSize = 1.4f, dartSpeed = 2.4f;
        [Tooltip("Degrees a dart may stray.")] public float spread = 1.6f;
        [Tooltip("Prefabs/Combat/FoamMissile. Empty: no missiles.")] public Projectile missile;
        [Min(0.1f)] public float missileReload = 1.4f;
        public float missileSize = 1.7f, missileSpeed = 1.6f;
        [Tooltip("Helps the aim onto something that can be hit: so many degrees round the nose, so far.")] public float helpAngle = 24f, helpReach = 120f;
        [Min(0), Tooltip("Hard bumps it takes before it falls to pieces and starts again. 0 = as many as you like.")] public int hull = 6;
        [Tooltip("How fast into a wall is a hard bump.")] public float hardBump = 18f;
        public CourseSounds.Cue shoot = new CourseSounds.Cue(null, 0.35f, 0.08f);
        public CourseSounds.Cue launch = new CourseSounds.Cue(null, 0.6f, 0.05f);

        [Header("The view")]
        public float behind = 23f, above = 9f;
        public float fieldOfView = 62f;

        [Header("Words")]
        public string prompt = "Fly the helicopter";
        public string title = "Rings: {0} of {1}", hullWords = "   Hull: {0}";
        public string keys = "<color=#8FE3FF>W/S</color> fly  <color=#8FE3FF>A/D</color> turn  <color=#8FE3FF>hold Space</color> climb  <color=#8FE3FF>F/click</color> darts  <color=#8FE3FF>Q</color> missile  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: stick, A, RT, X, B)</color>";
        public string over = "All the rings in {0:0.0} seconds. Best: {1}";
        public string starHint = "All the rings in {0:0.0} seconds. {1:0} wins a star.";
        public string againKeys = "<color=#8FE3FF>E/Space</color> again  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: A, B)</color>";

        [Header("Sounds")]
        public CourseSounds.Cue ring = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue bump = new CourseSounds.Cue(null, 0.5f, 0.08f);
        public CourseSounds.Cue done = new CourseSounds.Cue(null, 0.7f);
        [Tooltip("Goes round while flying.")] public CourseSounds.Cue engine = new CourseSounds.Cue(null, 0.3f);

        private static FlightSettings _loaded;
        public static FlightSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<FlightSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<FlightSettings>();
            return _loaded;
        }
    }
}
