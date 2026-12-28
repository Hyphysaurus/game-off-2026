using UnityEngine;

namespace ShiftJam
{
    /// <summary>The wall run (Device Lab). Every number and sound: Resources/WallRun. Lengths and speeds are the runner's own units (a toy sprints 12, jumps 2 high).</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Wall Run")]
    public sealed class WallRunSettings : ScriptableObject
    {
        [Tooltip("OFF SWITCH.")] public bool on = true;
        [Tooltip("Who may.")] public bool toy = true, lifeSize;

        [Tooltip("Only walls marked for it (a RunWall on them or on what holds them) are run along (D-0631). Off: any wall that is tall and long enough.")] public bool onlyMarked = true;

        [Header("Getting on")]
        [Tooltip("Slower than this over the ground: no run.")] [Min(0f)] public float leastSpeed = 6.5f;
        [Tooltip("Seconds in the air first, so that a jump beside a wall is still a jump.")] [Min(0f)] public float leastAir = 0.1f;
        [Tooltip("Falling faster than this: too late.")] [Min(0f)] public float tooFast = 13f;
        [Tooltip("Degrees between the way you go and the wall. 0 = along it, 90 = straight at it.")] [Range(5f, 89f)] public float mostAngle = 62f;
        [Tooltip("How far beside the body a wall is felt.")] [Min(0.05f)] public float reach = 0.6f;
        [Tooltip("The feet must be this high over the ground.")] [Min(0f)] public float leastHeight = 0.6f;

        [Tooltip("The wall must be this tall in all, and go on for this long in front of you: no signs, no sides of low platforms.")] [Min(0.5f)] public float leastTall = 3.6f;
        [Min(0f)] public float leastLong = 3f;
        [Tooltip("Jump pressed so many seconds before the wall is kept for it.")] [Range(0f, 0.5f)] public float early = 0.2f;
        [Tooltip("For so long a kept press still counts.")] [Range(0f, 1f)] public float keepsPress = 0.35f;

        [Header("Running")]
        [Min(1f)] public float speed = 13.5f;
        [Tooltip("Each further wall without a landing is run this much faster, up to the fastest.")] [Min(0f)] public float eachWall = 1.2f;
        [Min(1f)] public float fastest = 17f;
        [Tooltip("How quickly it comes to that speed.")] [Min(1f)] public float gathers = 22f;
        [Tooltip("How long it lasts at most.")] [Min(0.1f)] public float seconds = 1.5f;
        [Tooltip("The share of a jump's rise that is kept, and the least it rises with.")] [Range(0f, 1f)] public float keepsRise = 0.45f;
        [Min(0f)] public float startsUp = 3.2f;
        [Tooltip("Gravity on the wall (off it: 25).")] [Min(0f)] public float sinks = 5.5f;
        [Tooltip("A bend in the wall up to this many degrees is run round.")] [Range(0f, 80f)] public float bends = 50f;

        [Header("Where the wall ends")]
        [Tooltip("A small hop up, and a little away from it.")] [Min(0f)] public float endUp = 3.5f;
        [Min(0f)] public float endOut = 1.2f;
        [Tooltip("For so long the stick cannot steer back toward the wall just left.")] [Range(0f, 1f)] public float endStraight = 0.45f;
        [Tooltip("For so long Jump still kicks.")] [Range(0f, 0.5f)] public float grace = 0.18f;

        [Header("Jumping off")]
        [Tooltip("The feet are on the wall for so long before a Jump kicks. One pressed earlier waits.")] [Range(0f, 0.5f)] public float settles = 0.18f;
        [Tooltip("For so long after a wall, Jump opens no plane and no parachute.")] [Range(0f, 3f)] public float planeWaits = 0.9f;
        [Min(0.1f)] public float jumpHeight = 2.1f;
        [Tooltip("Away from the wall.")] [Min(0f)] public float jumpOut = 7.5f;
        [Tooltip("The share of the run's speed that is kept.")] [Range(0f, 1.5f)] public float jumpAhead = 1f;
        [Tooltip("How much the stick bends the flight, and how fast its speed wears off.")] [Min(0f)] public float steer = 12f;
        [Min(0f)] public float drag = 0.05f;
        [Tooltip("The same wall again only after a landing or another wall. A wall that faces another way by this many degrees is another wall.")] [Range(1f, 180f)] public float otherWall = 25f;

        [Header("Look and sound")]
        [Tooltip("Degrees the body leans off the wall, and how far its feet are put toward it.")] [Range(0f, 60f)] public float lean = 30f;
        [Min(0f)] public float feetIn = 0.3f;
        [Tooltip("Seconds the lean takes.")] [Min(0.01f)] public float leanSeconds = 0.13f;
        [Tooltip("One step each so many units.")] [Min(0.3f)] public float stepsEvery = 2.5f;
        public ParticleSystem dust;
        [Min(0f)] public float dustSize = 0.8f;
        public AudioClip[] steps = new AudioClip[0], kicks = new AudioClip[0];
        [Range(0f, 1f)] public float stepsLoud = 0.4f, kicksLoud = 0.5f;
        [Tooltip("The view widens a moment as it kicks off, degrees.")] [Range(0f, 20f)] public float kickView = 5f;

        private static WallRunSettings _loaded;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Forget() => _loaded = null;
        /// <summary>Null when there is none, or it is switched off.</summary>
        public static WallRunSettings Load() { if (_loaded == null) _loaded = Resources.Load<WallRunSettings>("WallRun"); return _loaded != null && _loaded.on ? _loaded : null; }
    }
}
