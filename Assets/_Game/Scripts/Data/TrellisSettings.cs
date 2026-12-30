using UnityEngine;

namespace ShiftJam
{
    /// <summary>Climbing on a trellis, up a wall and on under a roof (Device Lab, D-0629). Resources/Trellis. Lengths and speeds are the climber's own units (a toy is 1.8 tall and walks 7.75).</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Trellis")]
    public sealed class TrellisSettings : ScriptableObject
    {
        [Tooltip("OFF SWITCH.")] public bool on = true;
        [Tooltip("Who may.")] public bool toy = true, lifeSize;

        [Header("Getting on")]
        [Tooltip("How far the body may be from where it would hang or climb.")] [Min(0.1f)] public float reach = 0.75f;
        [Tooltip("On the ground in front of it: push against it for so many seconds.")] [Range(0f, 1f)] public float pushSeconds = 0.15f;
        [Tooltip("Not the same moment it let go.")] [Range(0f, 2f)] public float againAfter = 0.35f;
        [Tooltip("How fast the body is brought to its place, once it holds.")] [Min(1f)] public float settles = 16f;

        [Header("On it")] public TrellisMotion.Numbers moves = new TrellisMotion.Numbers();
        [Tooltip("How fast it turns to where it goes, under a roof: degrees a second.")] [Min(30f)] public float turns = 420f;

        [Header("Jump on a wall, the stick not away from it: a leap on the lattice")]
        [Min(0f)] public float leap = 2.4f;
        [Min(0.05f)] public float leapSeconds = 0.28f;
        [Header("Jump on a wall with the stick away from it: off")]
        [Min(0f)] public float offOut = 7f;
        [Min(0.1f)] public float offHeight = 1.6f;
        [Header("Jump under a roof: a leap off, the way the stick points")]
        [Min(0f)] public float roofOut = 11f;
        [Min(0.1f)] public float roofHeight = 1.2f;
        [Header("In the air after either")]
        [Min(0f)] public float steer = 8f;
        [Tooltip("No paper plane or jetpack for so many seconds after it.")] [Range(0f, 1f)] public float planeWaits = 0.3f;

        [Header("Stamina (100 = full)")]
        [Tooltip("Used up a second while moving. At rest nothing.")] [Min(0f)] public float drain = 5f;
        [Min(0f)] public float leapCost = 6f;

        [Header("Look: the clips")]
        [Tooltip("On a wall: the climb, on the spot.")] public AnimationClip climbs;
        [Tooltip("Under a roof: both hands over the head, standing still.")] public AnimationClip hangs;
        [Min(0.01f)] public float fade = 0.14f;
        [Tooltip("How fast the climb runs at full speed, and never faster.")] [Min(0f)] public float pace = 1.6f;
        [Tooltip("The drawn body is put this much closer to a wall.")] public float bodyIn = 0.14f;

        [Header("Look: hands and feet on the crossings")]
        [Tooltip("Each hand is this far to its side of the middle.")] [Min(0f)] public float handsApart = 0.24f;
        [Tooltip("The feet: to the side, and below the hands.")] [Min(0f)] public float feetApart = 0.15f;
        [Min(0f)] public float feetBelow = 1.18f;
        [Tooltip("D-0662: on a wall the hands take hold this much higher than the middle of the grip, so the arms reach up instead of out.")] [Min(0f)] public float handsUp = 0.24f;
        [Tooltip("Knees and elbows: how far out to the side they point (0: knees to the wall, elbows straight down).")] [Range(0f, 1f)] public float kneesOut = 0.28f, elbowsOut = 0.45f;
        [Tooltip("A hand or foot moves on once it is this far from where it belongs.")] [Min(0.05f)] public float stride = 0.42f;
        [Tooltip("Seconds it is on the way: slowly, and at the fastest.")] public Vector2 swing = new Vector2(0.2f, 0.1f);
        [Tooltip("On the way it comes this far off the lattice.")] [Min(0f)] public float lifts = 0.16f;
        [Tooltip("The wrist and the ankle, off the laths.")] [Min(0f)] public float wrist = 0.08f;
        [Min(0f)] public float ankle = 0.12f;

        [Header("Look: the legs under a roof")]
        [Tooltip("Degrees: thighs forward, knees bent. On the way; hanging still.")] public Vector2 legs = new Vector2(24f, 44f);
        public Vector2 legsStill = new Vector2(9f, 16f);
        [Range(0f, 0.1f)] public float legsTrail = 0.026f;
        [Range(2f, 30f)] public float legsSwing = 11f;
        [Range(0.1f, 1.5f)] public float legsSettle = 0.45f;
        [Range(0f, 90f)] public float toes = 36f;
        [Tooltip("Under a roof the view looks from about this far up (degrees; below 0: from under him). 70: it is left alone.")] [Range(-25f, 70f)] public float viewPitch = -8f;

        [Header("Sound")]
        public AudioClip[] grabs = new AudioClip[0]; [Range(0f, 1f)] public float grabsLoud = 0.35f;
        public AudioClip[] hands = new AudioClip[0]; [Range(0f, 1f)] public float handsLoud = 0.14f;
        public AudioClip[] leaps = new AudioClip[0]; [Range(0f, 1f)] public float leapsLoud = 0.4f;

        [Header("Words, once (PLACEHOLDERS, his to rewrite)")]
        public string keysTitle = "Trellis", keysHint = "<b>Any way</b> you push  <b>Sprint</b> goes faster  <b>Space</b> leaps  <b>C</b> lets go";

        private static TrellisSettings _loaded;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Forget() => _loaded = null;
        /// <summary>Null when there is none, or it is switched off.</summary>
        public static TrellisSettings Load() { if (_loaded == null) _loaded = Resources.Load<TrellisSettings>("Trellis"); return _loaded != null && _loaded.on ? _loaded : null; }
    }
}
