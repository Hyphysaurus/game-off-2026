using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The toy's grappling hook (D-0572): how far it reaches, how it pulls and swings, what it looks and sounds like. Lengths and speeds
    /// are in the toy's own units (it is 1.8 tall and walks 7.75 a second). The models, the sounds and the feel's numbers come from his
    /// Goblin Adventure (Hookshot, HookshotFeel). One asset: Resources/Grapple.
    /// OFF SWITCH: On.
    /// </summary>
    [CreateAssetMenu(menuName = "Shift Jam/Grapple Settings", fileName = "Grapple")]
    public sealed class GrappleSettings : ScriptableObject
    {
        public bool on = true;

        [Header("Aim")]
        [Tooltip("How far from the toy the hook holds.")] public float reach = 56f;
        [Tooltip("Nothing nearer than this.")] public float nearest = 3.5f;
        [Tooltip("Nothing to hold in the middle of the view: it looks for something this many degrees round it.")] public float assistDegrees = 21f;
        [Tooltip("A side is hit: the top of that thing counts if it is no more than this above the spot.")] public float ledgeUp = 20f;
        [Tooltip("A bare wall is hit: the hook goes in this far above the toy, so there is a rope to swing on.")] public float wallRise = 12f;

        [Header("Side-on (Flat Zones, D-0648)")]
        [Tooltip("How far it holds there: about as far as the picture shows.")] public float flatReach = 13f;
        [Tooltip("With nothing aimed (no mouse, no right stick) it goes up ahead of him at this many degrees, and looks this far round that.")] public float flatRestDegrees = 50f;
        public float flatRestAssist = 40f;
        [Tooltip("A made place this far beside the lane still counts.")] public float flatBeside = 2.5f;

        [Header("The places made for it (HookSpot, D-0575)")]
        [Tooltip("In the air: one of them this near the middle of the view is taken before anything else.")] public float spotDegrees = 16f;
        [Tooltip("The same, standing on the ground (there it holds nowhere else).")] public float spotDegreesStanding = 12f;
        [Tooltip("The twinkle on them.")] public Material glintMaterial;
        public float glintSize = 1.7f;

        [Header("The hook")]
        public float hookSpeed = 170f;
        [Tooltip("The beat between the bite and the pull, seconds.")] public float latchPause = 0.06f;

        [Header("Up onto something: the pull and the hop over the edge")]
        public float pullSpeed = 54f;
        [Tooltip("The pull starts at least this fast, or at the speed the toy came in with.")] public float pullStart = 14f;
        public float pullRamp = 0.2f;
        [Tooltip("Over the last stretch it slows down.")] public float easeIn = 4f;
        public float hopSeconds = 0.3f;
        [Tooltip("The hop's height over the edge.")] public float hopRise = 1f;
        [Tooltip("No nearer for this long: caught on something, it lets go with a hop.")] public float snagSeconds = 0.28f;

        [Header("From a wall or a ceiling: the swing")]
        [Tooltip("The longest rope it swings on; bitten further away, the winch reels in to this.")] public float swingRope = 21f;
        public float swingRopeLeast = 5f;
        [Min(0.5f), Tooltip("D-0664: and how short he can climb it (Sprint), hand over hand up to what it holds on.")] public float climbLeast = 1.6f;
        [Min(0f), Tooltip("Rope length changed per second at toy size. Sprint climbs, Crouch descends. Zero disables manual adjustment.")]
        public float swingClimbSpeed = 7f;
        [Tooltip("The feet stay this far over the floor at the bottom of the swing, if the rope can be that short.")] public float swingFloor = 2.5f;
        public float swingReel = 24f;
        [Tooltip("On top of that, a second: this share of what is still to be wound in. A long rope comes in fast and slows as it gets short.")] public float swingReelMore = 0.9f;
        [Tooltip("Times the toy's own gravity.")] public float swingGravity = 1.1f;
        [Tooltip("The stick's push.")] public float swingPush = 14f;
        public float swingDamping = 0.1f;
        [Tooltip("The widest it swings, degrees from straight down.")] public float swingAngle = 82f;
        public float swingMost = 40f;
        [Range(0f, 1f), Tooltip("Off a wall in the way: this share of the lost speed comes back.")] public float wallBounce = 0.35f;

        [Header("Letting go (Jump)")]
        [Range(0f, 1f)] public float letGoCarry = 0.8f;
        public float letGoHop = 9f, swingHop = 8f;
        [Tooltip("Jump this near the end of a pull is a vault: up and over.")] public float vaultNear = 6f;
        public float vaultUp = 15f, vaultAhead = 7f;
        [Tooltip("The stick's say in the flight after it, and how fast that flight's speed wears off.")] public float flingSteer = 10f;
        public float flingDrag = 0.12f;
        [Tooltip("For so long after letting go with Jump, another Jump opens no plane (a double press by mistake).")] [Range(0f, 3f)] public float planeWaits = 0.3f;
        [Range(0f, 1f), Tooltip("Between two hooks the toy flies on, with this share of its gravity.")] public float coastGravity = 0.35f;

        [Header("Look")]
        [Tooltip("The gun (his Goblin Adventure's), and the grapple that flies out.")] public GameObject device;
        public GameObject hook;
        [Tooltip("Turns the models so they point along +Z, top up.")] public Vector3 modelEuler = new Vector3(0f, 180f, 0f);
        public float deviceSize = 1.1f, hookSize = 1.25f;
        public Material ropeMaterial, sparkMaterial;
        public Color ropeColour = new Color(0.86f, 0.7f, 0.45f);
        [Tooltip("At the gun and at the hook.")] public Vector2 ropeWidth = new Vector2(0.1f, 0.07f);
        [Tooltip("Twists per unit.")] public float ropeTwists = 3f;
        public float ropeSlack = 0.9f;
        [Tooltip("As it snaps tight: how bright it flashes, how far the kink kicks out, how long.")] public float snapFlash = 2.4f;
        public float snapKink = 0.4f, snapSeconds = 0.22f;
        [Tooltip("Degrees a second the winch's crank turns.")] public float crankSpin = 900f;

        [Header("Feel")]
        [Tooltip("The view widens by this at full speed, degrees.")] public float viewWiden = 11f;
        [Range(0f, 1f)] public float shakeFire = 0.12f, shakeBite = 0.3f, shakeThud = 0.22f;

        [Header("Sounds (his Goblin Adventure's, Audio/Hookshot)")]
        public AudioClip fireCrack;
        public AudioClip[] fireWhoosh = new AudioClip[0], bite = new AudioClip[0], miss = new AudioClip[0], creak = new AudioClip[0], thud = new AudioClip[0], swingWhoosh = new AudioClip[0];
        public AudioClip twang, clack, vault, winch, wind;
        [Range(0f, 1f)] public float fireVolume = 0.4f, whooshVolume = 0.4f, biteVolume = 0.65f, missVolume = 0.45f, creakVolume = 0.3f, thudVolume = 0.5f, twangVolume = 0.4f, clackVolume = 0.3f, winchVolume = 0.3f, windVolume = 0.4f;

        [Header("Words (PLACEHOLDERS, his to rewrite)")]
        public string prompt = "Take the grappling hook";
        public string gotTitle = "Got the grappling hook!";
        [Tooltip("{0} = the key.")] public string gotWords = "In the air, <b>{0}</b> fires it where you look. Things that twinkle it reaches from the ground too. <b>Jump</b> lets go.";
        public string hudWords = "Hook";

        [Header("Before it is found (HookHint, D-0577): the toy says where one lies. PLACEHOLDERS, his to rewrite")]
        [TextArea, Tooltip("Said first, when it looks at something made for the hook.")] public string hintSeen = "";
        [TextArea, Tooltip("Said first, when the hook's key is pressed in the air.")] public string hintKey = "";
        [Tooltip("Then the first of these whose box holds the toy.")] public Hint[] hints = new Hint[0];
        [Min(0f), Tooltip("Not again for this many seconds (and once for each thing).")] public float hintEvery = 200f;
        [Min(0f), Tooltip("How near the thing has to be.")] public float hintNear = 80f;

        /// <summary>Which hook is the nearest from here, in words.</summary>
        [System.Serializable]
        public sealed class Hint
        {
            [Tooltip("For him, in the Inspector.")] public string place = "";
            [TextArea] public string words = "";
            [Tooltip("The box it is said in, in the world. A size of nothing: everywhere else (the last one).")] public Vector3 centre, size;
        }

        private static GrappleSettings _loaded;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _loaded = null;
        /// <summary>Null when the game has none.</summary>
        public static GrappleSettings Load() { if (_loaded == null) _loaded = Resources.Load<GrappleSettings>("Grapple"); return _loaded != null && _loaded.on ? _loaded : null; }
    }
}
