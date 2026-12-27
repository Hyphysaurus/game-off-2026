using UnityEngine;

namespace ShiftJam
{
    /// <summary>The monkey bars (Device Lab, D-0625). Every number and sound: Resources/Bars. Lengths and speeds are the swinger's own units (a toy is 1.8 tall and sprints 12.2).</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Monkey Bars")]
    public sealed class BarSettings : ScriptableObject
    {
        [Tooltip("OFF SWITCH.")] public bool on = true;
        [Tooltip("Who may.")] public bool toy = true, lifeSize;

        [Header("Taking hold")]
        [Tooltip("How far beside a bar the hands may be, and the same after a throw that found no bar: more forgiving.")] [Min(0.05f)] public float catchOut = 0.7f;
        [Min(0.05f)] public float catchOutThrown = 1.1f;
        [Tooltip("How far the bar may be over the hands, and under them.")] [Min(0f)] public float catchOver = 0.35f, catchUnder = 0.6f;
        [Tooltip("Not the same moment it let go.")] [Range(0f, 2f)] public float againAfter = 0.35f;

        [Header("Hand over hand: hold the stick forward")]
        [Tooltip("The bar is so high over the feet when he hangs still.")] [Min(0.5f)] public float hang = 2.15f;
        [Tooltip("The speed along the row, and with Sprint.")] [Min(0.5f)] public float cruise = 5f, fast = 8.5f;
        [Tooltip("How hard he pulls himself along, and how hard he swings up with no bar in reach.")] [Min(0f)] public float push = 30f, pump = 9f;
        [Tooltip("Speed over that is lost so quickly (a second).")] [Min(0f)] public float loses = 2.5f;
        [Tooltip("One swing takes about this long: the faster he is, the more bars he skips.")] [Range(0.1f, 1f)] public float stride = 0.42f;
        [Tooltip("The widest gap he takes without Jump, slow as he may be.")] [Min(0f)] public float auto = 2.5f;
        [Tooltip("How far out a bar is held, degrees; over a wider gap he lets go and flies the rest. And the highest he swings.")] [Range(20f, 80f)] public float holds = 38f, most = 72f;
        [Tooltip("With the stick let go the swing dies down so quickly.")] [Min(0f)] public float wears = 0.9f;

        [Header("The throw: Jump")]
        [Tooltip("From so many degrees in front of the bar on, a Jump is on time; one pressed at most so many seconds sooner waits for it.")] [Range(0f, 60f)] public float ready = 8f;
        [Range(0f, 0.5f)] public float early = 0.07f;
        [Tooltip("The least speed of a throw; on time it is so much faster than the swing, up to the fastest.")] [Min(1f)] public float least = 8f;
        [Min(0f)] public float gains = 1.5f;
        [Min(1f)] public float fastest = 17f;
        [Tooltip("A bar is aimed at when it is at most so many seconds of that speed away: on time, and not.")] [Range(0.1f, 1.5f)] public float reachTimed = 0.6f, reachPlain = 0.42f;
        [Tooltip("...and at most so far to the side of the way he goes, degrees.")] [Range(5f, 60f)] public float aimWide = 25f;
        [Tooltip("No bar there: he leaps off so high, on time and not.")] [Min(0.1f)] public float leapTimed = 2.4f, leapPlain = 1.6f;
        [Tooltip("Off to the side or back.")] [Min(0f)] public float sideways = 7f;
        [Min(0f)] public float steer = 6f;
        [Tooltip("For so long after the bars, Jump opens no plane.")] [Range(0f, 3f)] public float planeWaits = 0.4f;

        [Header("Stamina (100 = full)")]
        [Tooltip("A second on the way, and a throw. Hanging still uses none.")] [Min(0f)] public float drain = 5f, throwCost = 4f;

        [Header("Look")]
        [Tooltip("Both hands over the head, standing still. The swing, the arms and the legs are put on top.")] public AnimationClip clip;
        [Min(0.01f)] public float fade = 0.12f;
        [Tooltip("The share of the swing the body leans with: hanging, and hand over hand.")] [Range(0f, 1f)] public float leanHang = 0.85f, leanGoes = 0.55f;
        [Tooltip("The shoulders turn so far with each reach, degrees.")] [Range(0f, 70f)] public float twist = 38f;
        [Tooltip("The hands, beside the middle; the wrist under the bar.")] [Min(0f)] public float handsApart = 0.17f, wristUnder = 0.1f;
        [Tooltip("On the way the legs are drawn up so far, degrees: thighs, knees.")] [Range(0f, 90f)] public float thighs = 26f, knees = 48f;
        [Tooltip("With each reach one leg is drawn up so much more than the other.")] [Range(0f, 1f)] public float legsApart = 0.55f;
        [Tooltip("Hanging still, a thigh is this far forward, degrees: soft knees.")] [Range(1f, 30f)] public float loose = 9f;
        [Tooltip("The feet are left behind by so many seconds of his speed.")] [Range(0f, 0.1f)] public float legsTrail = 0.028f;
        [Tooltip("How fast the legs swing after him, and how soon that dies down (1: they never swing past).")] [Range(2f, 30f)] public float legsSwing = 11f;
        [Range(0.1f, 1.5f)] public float legsSettle = 0.45f;
        [Tooltip("The toes: 0 points straight down along the shin, 90 square to it. A foot flat on the ground is at about 60.")] [Range(0f, 90f)] public float toes = 36f;
        [Tooltip("The view looks from about this far up (degrees; below 0: from under him), so that the bars do not lie across him. 70: the view is left alone.")] [Range(-25f, 70f)] public float viewPitch = -8f;
        [Tooltip("The bar a throw on time would reach lights up, and swells while a Jump is on time.")] public Material aim;

        [Header("Sound")]
        public AudioClip[] grabs = new AudioClip[0];
        public AudioClip[] hands = new AudioClip[0], throws = new AudioClip[0];
        [Range(0f, 1f)] public float grabsLoud = 0.4f, handsLoud = 0.16f, throwsLoud = 0.5f;

        [Header("Words, once")]
        public string keysTitle = "Monkey bars", keysHint = "<b>Forward</b> goes hand over hand  <b>Space</b> at the front of a swing throws you to the lit bar  <b>C</b> lets go";

        private static BarSettings _loaded;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Forget() => _loaded = null;
        /// <summary>Null when there is none, or it is switched off.</summary>
        public static BarSettings Load() { if (_loaded == null) _loaded = Resources.Load<BarSettings>("Bars"); return _loaded != null && _loaded.on ? _loaded : null; }
    }
}
