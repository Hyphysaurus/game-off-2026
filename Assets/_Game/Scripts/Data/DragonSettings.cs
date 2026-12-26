using UnityEngine;

namespace ShiftJam
{
    /// <summary>D-0588: how a dragon goes and flies, and how its rider sits. World units and seconds: a toy is 1.8 tall and runs 12 a second, a dragon stands 7 tall.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Dragon Settings")]
    public sealed class DragonSettings : ScriptableObject
    {
        public const string ResourceName = "DragonSettings";

        [Header("On its feet")]
        [Min(0.1f)] public float walk = 6f;
        [Min(0.1f), Tooltip("With Sprint held.")] public float run = 14f;
        [Min(1f)] public float gathers = 24f;
        [Min(1f), Tooltip("Degrees a second.")] public float turns = 210f;
        [Min(1f)] public float falls = 40f;
        [Min(0f), Tooltip("Off an edge: after this long without ground it opens its wings by itself.")] public float catchesItself = 0.2f;
        [Tooltip("Half the way between its feet, across and along (at the model's own size): there the slope of the ground is measured.")] public Vector2 feetApart = new Vector2(1.2f, 1.45f);
        [Range(0f, 40f), Tooltip("How far it tilts with the ground, at most (degrees).")] public float slopes = 26f;

        [Header("In the air")]
        [Min(1f)] public float cruise = 25f;
        [Min(1f), Tooltip("With Sprint held.")] public float fast = 46f;
        [Min(1f)] public float gathersAir = 20f, slowsAir = 16f;
        [Min(1f), Tooltip("Jump held, and Crouch held.")] public float climbs = 15f, dives = 27f;
        [Min(1f), Tooltip("How quickly a climb or a dive builds up.")] public float liftGathers = 42f;
        [Min(0f), Tooltip("A full dive makes it this share faster.")] public float diveSpeed = 0.35f;
        [Min(1f), Tooltip("Degrees a second, slow and fast.")] public float turnsAir = 130f, turnsFast = 74f;
        [Min(0f), Tooltip("Seconds from the press to the ground let go, and how long it then climbs by itself.")] public float springs = 0.13f, risesFirst = 0.5f;
        [Tooltip("No higher than this, in the world.")] public float ceiling = 45f;
        [Min(0f), Tooltip("It stays this far over water.")] public float overWater = 1.1f;

        [Header("How it lies in the air (degrees, on top of its moves)")]
        [Range(0f, 70f)] public float bank = 40f;
        [Range(0f, 50f)] public float noseUp = 20f, noseDown = 20f;
        [Min(0.5f)] public float eases = 5f;
        [Range(0f, 90f), Tooltip("How far it turns its neck: into a bend, or after somebody.")] public float looks = 55f;
        [Min(0f), Tooltip("Level: it beats its wings this long, then sails this long.")] public float beats = 2.6f, sails = 2.3f;

        [Header("Getting off")]
        [Min(0f), Tooltip("Lower than this over the ground, E lands it. Higher, the rider jumps.")] public float landsWithin = 9f;
        [Min(0f), Tooltip("The jump off its back.")] public float jumpOff = 10f, jumpSteer = 16f, jumpDrag = 0.3f;

        [Header("Left alone")]
        [Min(0f), Tooltip("Seconds on the ground, and how far away its rider has to be, before it flies home.")] public float waits = 14f, farther = 55f;
        [Min(1f)] public float homeSpeed = 34f, homeHeight = 48f;
        [Min(1f), Tooltip("Somebody nearer than this is looked at.")] public float notices = 26f;

        [Header("The rider")]
        [Tooltip("The hips over the seat; what he holds, where the model has nothing to hold on to.")] public Vector3 hips = new Vector3(0f, 0.06f, 0f), grip = new Vector3(0f, 0.36f, 0.6f);
        [Min(0f), Tooltip("Half the way between his hands.")] public float handsApart = 0.17f;
        [Range(-20f, 60f), Tooltip("How far it leans forward: walking, flying fast, in a dive; and how much of that the head takes back.")] public float leanSlow = 10f, leanFast = 26f, leanDive = 36f;
        [Range(0f, 1f)] public float headUp = 0.75f;

        [Header("What is seen")]
        [Tooltip("What the view frames: its middle, and how long and high it counts as (smaller = nearer).")] public Vector3 viewAt = new Vector3(0f, 3.4f, 0.4f);
        [Min(1f)] public float viewLength = 8f, viewHeight = 5f;
        public Material trail;
        [Range(0f, 1f)] public float trailAlpha = 0.4f;
        [Min(0f)] public float trailWidth = 0.34f, trailSeconds = 0.42f;
        public ParticleSystem dust;
        [Min(0f)] public float dustSize = 3.2f;
        [Range(0f, 1f), Tooltip("The dust under a running foot, against that of a landing.")] public float stepDust = 0.24f;
        [Min(0f), Tooltip("The view's kick at the take-off and its shake at a landing.")] public float kick = 7f, shake = 0.18f;

        [Header("What is heard")]
        public AudioClip[] wings = new AudioClip[0], calls = new AudioClip[0], lands = new AudioClip[0], steps = new AudioClip[0];
        public AudioClip wind;
        [Range(0f, 1f)] public float wingsLoud = 0.5f, callsLoud = 0.55f, landsLoud = 0.6f, windLoud = 0.3f, stepsLoud = 0.34f;

        private static DragonSettings _own;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Forget() => _own = null;
        public static DragonSettings Load() { if (_own == null) _own = Resources.Load<DragonSettings>(ResourceName); if (_own == null) _own = CreateInstance<DragonSettings>(); return _own; }
    }
}
