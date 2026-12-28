using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The third-person camera, as numbers. Lengths are in the player's own units and scale with the shift. The test
    /// room's metres turn into these at 0.99: the body here is the same rig, fitted at 0.99 of the pack's size (the
    /// capsules differ, 1.8 against 1.92, but the bodies do not). Three views, eased into one another: wide with empty hands (Framing), over the shoulder with a weapon
    /// drawn, and closer while aim is held. The kid multipliers apply to all three.
    /// </summary>
    [CreateAssetMenu(menuName = "Shift Jam/Camera Settings", fileName = "CameraSettings")]
    public sealed class CameraSettings : ScriptableObject
    {
        [Header("Framing (metres at kid size)")]
        public float distance = 4.5f;
        [Tooltip("Height above the player's feet the camera orbits around.")]
        public float pivotHeight = 1.3f;
        [Tooltip("Sideways offset of the pivot, positive = player sits left of centre.")]
        public float shoulderOffset = 0.4f;
        public float fieldOfView = 60f;

        [Header("Weapon drawn: over the shoulder (the test room's numbers as body heights of a 1.8 body)")]
        [Tooltip("How far behind the pivot the camera sits with a weapon drawn (the test room: 1.9 m).")]
        public float armedDistance = 1.88f;
        [Tooltip("Sideways offset of the pivot with a weapon drawn (the test room: 0.8 m).")]
        public float armedShoulderOffset = 0.79f;
        [Tooltip("How much higher the pivot sits with a weapon drawn (the test room: 0.3 m, its pivot 1.7 m up).")]
        public float armedRise = 0.28f;
        [Tooltip("Field of view with a weapon drawn, degrees, at either size (the test room: 75). The wide view keeps Field Of View and Kid Field Of View.")]
        public float armedFieldOfView = 75f;

        [Header("Aim held")]
        [Tooltip("How far behind the pivot the camera sits while aim is held (the test room: 1.3 m).")]
        public float aimDistance = 1.29f;
        [Tooltip("Field of view while aim is held, degrees, at either size (the test room: 55).")]
        public float aimFieldOfView = 55f;
        [Range(0f, 1f), Tooltip("How much the look slows as the view narrows for aim (D-0174). 1: the mouse and the stick turn the view less by as much as the view has narrowed, so a target crosses the screen at the same speed for the same hand movement with aim held as without (at 75 narrowed to 55 the turn is 0.68 of the usual). 0: the same turn as always, which carried a target about one and a half times faster across the screen with aim held.")]
        public float aimLookMatch = 1f;
        [Tooltip("How quickly the camera moves between the views. Higher is snappier.")]
        public float viewBlend = 8f;

        [Header("Kid size")]
        [Tooltip("Distance at kid size as a share of the scaled toy distance. 1 = same framing scaled up (the camera lives in the walls); 0.5 = half as far back.")]
        [Range(0.2f, 1f)] public float kidDistanceMultiplier = 0.5f;
        [Tooltip("Field of view at kid size. Blends from Field Of View during a shift.")]
        public float kidFieldOfView = 70f;
        [Tooltip("Near clip plane at kid size; it shrinks with the player so toy-size views do not clip.")]
        public float nearClip = 0.08f;
        [Tooltip("D-0634: at life size with empty hands, a wall behind the player no longer pushes the camera into his back: it stays where it is and does not draw what is between. Off = as before. To try it in the editor without this tick: Shift Jam > Try > See-Through Walls (F11 in Play).")]
        public bool seeThroughWalls;
        [Min(0f), Tooltip("Own units kept free behind the body where nothing is cut away: depth of the body, and half its height for a view from above.")]
        public Vector2 seeThroughBody = new Vector2(0.3f, 0.45f);

        [Header("Look")]
        public float minPitch = -25f;
        [Tooltip("As Min Pitch, for a toy that has the grappling hook (D-0575): what it holds on to is overhead. Life size keeps Min Pitch.")]
        public float hookMinPitch = -62f;
        public float maxPitch = 70f;
        public float startPitch = 15f;
        [Tooltip("Degrees per mouse pixel.")]
        public float mouseSensitivity = 0.1f;
        [Tooltip("Degrees per second at full stick.")]
        public float padSensitivity = 200f;
        public bool invertY;

        [Header("Follow behind (on foot, D-0124)")]
        [Tooltip("While the player moves with no mouse or stick look, the camera eases round behind the way they are moving (his \"it doesn't turn behind me\"). Never while armed: the body already faces the camera's way.")]
        public bool followBehind = true;
        [Min(0f), Tooltip("Seconds after the last mouse or stick look before the camera starts following.")]
        public float followDelay = 0.5f;
        [Min(0f), Tooltip("Degrees a second the camera turns at a full run (less when slower).")]
        public float followRate = 150f;
        [Range(0f, 180f), Tooltip("Running back toward the camera by more than this many degrees: it does not turn (no whip round when backing up).")]
        public float followMaxAngle = 135f;
        [Range(0f, 1f), Tooltip("Below this share of the run speed it does not follow (shuffling about leaves the view alone).")]
        public float followMinSpeed = 0.15f;
        [Min(0f), Tooltip("Seconds the turn takes to build up to its rate once it starts, and to die away as the player slows to a stop (D-0177). 0 = it starts and stops at full rate, as before.")]
        public float followEaseSeconds = 0.4f;
        [Range(0f, 90f), Tooltip("The turn slows over this many last degrees before it is lined up, so it settles instead of stopping dead (D-0177). 0 = full rate to the end, as before.")]
        public float followSettleAngle = 30f;

        [Header("The give in the follow (on foot, D-0177). 0 in a pair = that give is off and the camera is fixed to the body, as before")]
        [Min(0f), Tooltip("Seconds the camera trails the body's height by: going up a step, taking off and landing, the view follows a moment later instead of jolting with the feet. Higher: softer and later.")]
        public float giveHeightSeconds = 0.08f;
        [Min(0f), Tooltip("The most the camera's height may trail the body's, units at scale 1. Higher: a longer float after a big drop.")]
        public float giveHeightMost = 0.4f;
        [Min(0f), Tooltip("Seconds the camera trails the body across the floor by: when the body starts, stops or turns, the picture eases after it instead of starting, stopping or turning with it. Higher: softer and later.")]
        public float giveSeconds = 0.07f;
        [Min(0f), Tooltip("The most the camera may trail across the floor, units at scale 1 (at a walk it sits about this far behind). Higher: more give, and the body drifts further from its place on screen.")]
        public float giveMost = 0.35f;
        [Range(0f, 1f), Tooltip("Share of the floor give kept with a weapon out (its height give is kept whole). With aim held there is none of either: the dot stays fixed to the hand. On a rope, on the glider and on a line there is none either.")]
        public float giveArmedShare = 0.4f;

        [Header("Collision")]
        [Tooltip("Smallest radius of the ball the camera is swept with to keep it out of walls.")]
        public float collisionRadius = 0.2f;
        [Tooltip("The ball is never smaller than the reach of the near plane's corners times this: 1 just touches, less and the view cuts through a wall the camera rests against.")]
        public float wallGap = 1.15f;
        [Min(0f), Tooltip("A wall takes the camera in at once; this is how many seconds it takes to come most of the way back out when the wall is gone (D-0177), so something thin passing behind the player is not a jump in and a jump out. 0 = it jumps back out, as before.")]
        public float wallReturnSeconds = 0.45f;

        [Header("Own body")]
        [Tooltip("Pushed in by a wall the camera ends up inside the player. The body is hidden while the camera is closer than this to the body's middle line (feet to head). The test room: 0.6 m.")]
        public float hideBodyWithin = 0.56f;
        [Range(0f, 1f), Tooltip("Once hidden, the body comes back only when the camera is this share further out, so it does not flicker at the limit.")]
        public float hideBodySlack = 0.2f;
        [Tooltip("Seconds the body takes to fade out or back in. 0 = at once.")]
        public float bodyFadeSeconds = 0.15f;
    }
}
