using UnityEngine;

namespace ShiftJam
{
    /// <summary>The on-foot feel, as numbers. Every value is at scale 1, which is the TOY (ShiftSettings: toy 1, kid 35;
    /// the tooltips' "kid size" dates from before that); the motor multiplies by the current shift scale.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Movement Settings", fileName = "MovementSettings")]
    public sealed class MovementSettings : ScriptableObject
    {
        [Header("Ground (metres per second at kid size)")]
        public float walkSpeed = 4f;
        public float sprintSpeed = 7f;
        [Tooltip("How quickly the velocity reaches the stick's target, m/s per second.")]
        public float acceleration = 40f;
        [Tooltip("How quickly the velocity dies when the stick is released.")]
        public float deceleration = 50f;
        [Tooltip("Degrees per second the body turns to face the way it travels.")]
        public float turnSpeed = 720f;
        [Min(0f), Tooltip("On the ground with the stick pushed, the way the body travels turns toward the stick this many degrees a second and keeps its speed, so a corner is an arc (D-0179): at 720 a square corner takes 0.13 s. Lower: wider, heavier corners. 0 = the old rule: the speed cuts straight across to the new direction, and a square corner loses about a third of it on the way.")]
        public float steerTurnSpeed = 720f;
        [Range(0f, 180f), Tooltip("A change of direction sharper than this many degrees is a turn-about, not a corner: the body brakes through a stop and comes back, as it always did (D-0179).")]
        public float steerReverseAngle = 135f;
        [Tooltip("A life-size body walks up and down anything no higher than its shin: a stair, a rug, a low toy (the controller's Step Offset times the body's size, 10.5 at life size, as the toy does with its own 0.3). Off: as it was before D-0565, stopped dead by anything over 0.3 and jumping every stair.")]
        public bool lifeSizeSteps = true;

        [Header("Air")]
        public float jumpHeight = 1.2f;
        public float gravity = 25f;
        [Range(0f, 1f), Tooltip("Share of ground acceleration available in the air. 0.5 (the jam build) took 0.73 s of a 0.80 s jump to turn a sprint jump about; 0.8 takes 0.5 s (D-0391).")]
        public float airControl = 0.5f;
        [Tooltip("Seconds after walking off a ledge during which a jump still works.")]
        public float coyoteTime = 0.12f;
        [Tooltip("Seconds a jump press is remembered while still in the air, so a slightly early press lands.")]
        public float jumpBuffer = 0.12f;
        public float maxFallSpeed = 30f;
        [Range(0f, 1f), Tooltip("Releasing Jump while still rising multiplies the upward speed by this: 1 = every jump is full height, 0.5 = a tap is a short hop.")]
        public float jumpCutMultiplier = 0.5f;
        [Range(1f, 3f), Tooltip("Coming down, gravity is this many times the gravity above (D-0391): 1 = the jam build's jump, which fell as slowly as it rose (0.40 s up, 0.40 s down). At 1.5 the same 2.0 jump comes down in 0.33 s. Not on the paper plane, in a fan's wind, on a line or in a rope's fling: those arcs are as they were built. The fall rule, the landing roll and every landing sound still judge a fall by its height.")]
        public float fallGravityShare = 1.5f;

        [Header("The jam build's feel (v27), to compare with: the console's 'feel' flips to it and back (D-0391)")]
        [Tooltip("Walk speed in the jam build.")]
        public float jamWalkSpeed = 7f;
        [Tooltip("Sprint speed in the jam build.")]
        public float jamSprintSpeed = 11f;
        [Range(0f, 1f), Tooltip("Air control in the jam build.")]
        public float jamAirControl = 0.5f;

        /// <summary>D-0391: true = the jam build's feel is played (the old walk, sprint, air control, the slow fall and the
        /// full wait when worn out) in place of the numbers above. Never saved; off at every start of play. The debug
        /// console's 'feel' flips it.</summary>
        public static bool JamFeel { get; set; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ForgetJamFeel() => JamFeel = false;

        /// <summary>The walk's top speed in play now, kid-size metres a second.</summary>
        public float Walk => JamFeel ? jamWalkSpeed : walkSpeed;
        /// <summary>The sprint's top speed in play now.</summary>
        public float Sprint => JamFeel ? jamSprintSpeed : sprintSpeed;
        /// <summary>The share of ground acceleration in the air, in play now.</summary>
        public float AirControl => JamFeel ? jamAirControl : airControl;
        /// <summary>How many times the gravity above pulls on the way down, in play now (1 or more).</summary>
        public float FallShare => JamFeel ? 1f : Mathf.Max(1f, fallGravityShare);

        [Header("Wall kick (D-0350)")]
        [Tooltip("Jump in the air beside a wall kicks off it, away and up.")]
        public bool wallKick = true;
        [Tooltip("How high the kick lifts, as a jump's height does (kid-size metres).")]
        public float wallKickHeight = 1.1f;
        [Tooltip("Speed away from the wall, metres a second at kid size.")]
        public float wallKickOut = 6f;
        [Tooltip("How long after brushing a wall a press still kicks off it, seconds.")]
        public float wallKickGrace = 0.15f;
        [Tooltip("How far a wall may be from the body for the press to find it, as a share of the body's radius.")]
        public float wallKickReach = 0.6f;
        [Tooltip("How much the stick may bend the kick's flight (metres a second per second at kid size).")]
        public float wallKickSteer = 6f;
        [Tooltip("How fast the kick's sideways speed wears off, per second.")]
        public float wallKickDrag = 0.4f;
        [Tooltip("Least air time before a kick, seconds (a jump straight off the floor into a wall is a jump, not a kick).")]
        public float wallKickLeastAir = 0.12f;
        [Range(0f, 180f), Tooltip("A second kick before landing must leave a wall facing at least this many degrees away from the last (no climbing one wall by kicking it over and over).")]
        public float wallKickTurn = 60f;

        [Header("New moves in the air (D-0633)")]
        [Min(0f), Tooltip("A high jump, a flip, a spin, a pound's flip and a dive in one flight lift him no higher than this in all, over where he last stood or held on (own units: the toy's plain jump is 2). The ground pound's high jump goes this high by itself. Steps that want the spring shoes are 5.1 high.")]
        public float mostUp = 4.6f;

        [Header("Animation")]
        [Tooltip("Seconds the Animator keeps Grounded true after the capsule loses the floor, unless a jump started. Hides the one-frame ground flicker on steps and slopes.")]
        public float groundedGrace = 0.1f;

        [Header("Props")]
        [Tooltip("How fast a shoved loose prop is set moving, m/s at kid size; a toy shoves at toy speed.")]
        public float pushSpeed = 3f;
        [Tooltip("Gravity for loose props (rigidbodies), in world units per second squared. 0 leaves the project's physics alone. Also the box burst's panels.")]
        public float propGravity = 60f;
    }
}
