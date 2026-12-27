using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The paper-plane glider (D-0095): how a toy flies on it, how it looks and how it sounds. Speeds are in the player's
    /// own units a second (toy units at toy size), as in MovementSettings; the motor scales them. One asset for every
    /// scene: Resources/Glide, made by Shift Jam's course builder (LandGlider), his to tune in the Inspector.
    /// </summary>
    [CreateAssetMenu(menuName = "Shift Jam/Glide Settings", fileName = "Glide")]
    public sealed class GlideSettings : ScriptableObject
    {
        [Header("Flight (own units a second)")]
        [Tooltip("The steady fall while gliding. A free fall of 14 (the fall rule) lands at about 26.5; this lands soft.")]
        public float sinkSpeed = 2.5f;
        [Tooltip("Forward speed with the stick pushed all the way (the toy walks 5.5 and sprints 8).")]
        public float glideSpeed = 13f;
        [Range(0f, 1f), Tooltip("Share of the glide speed kept with the stick at rest: a paper plane never stops in the air.")]
        public float idleShare = 0.55f;
        [Tooltip("How fast the forward speed moves toward what the stick asks, own units a second per second.")]
        public float acceleration = 18f;
        [Tooltip("The parachute's steering (D-0571): the stick drifts it straight that way, sideways and back too, and at rest it comes to hang straight down. Off: a plane, which has a heading and turns it.")]
        public bool drifts = false;
        [Tooltip("Degrees a second the heading turns toward where the stick points.")]
        public float turnRate = 190f;
        [Tooltip("How fast a faster fall (or a rise) is brought to the sink speed once the glider is open, own units a second per second.")]
        public float brake = 45f;
        [Tooltip("The glider does not open nearer the ground than this (own units): a Jump pressed just before landing stays a jump.")]
        public float minOpenHeight = 3f;
        [Tooltip("Above the glide speed (out of a dive, a ring), speed bleeds off this slowly, own units a second per second: speed carries.")]
        public float slowDown = 3.5f;
        [Range(0f, 1f), Tooltip("Opened mid-fall, this share of the fall speed becomes forward speed: jump off a bed, open late, and the plane bursts away. Never past the dive's top speed (Glide Speed x Dive Speed); the extra bleeds off at Slow Down like any other. 0 = off.")]
        public float openFallToForward = 0.35f;

        [Header("Opens by itself (D-0623). The parachute only")]
        [Tooltip("OFF SWITCH. It opens by itself, late, when the landing would break the toy, and at no other time. Its button opens it whenever you like either way.")] public bool opensItself = false;
        [Tooltip("How high over the floor it has done its braking, own units: more = it opens earlier and hangs longer.")] [Range(0.5f, 12f)] public float opensItselfSpare = 3f;

        [Header("Used up (D-0611). The paper plane only, not the parachute")]
        [Tooltip("Flights in a fresh plane; after the last one it crumples, and any paper stack gives another. 0 = it lasts for good, as before.")] [Range(0, 6)] public int flights = 3;
        [Tooltip("A flight shorter than this is not counted, seconds: opened by mistake.")] [Min(0f)] public float countsAfter = 0.6f;
        [Tooltip("The loose sheets of a paper stack (coloured, so the white plane shows on them), and the crumpled ball. None: not there.")] public Material sheetLook, ballLook;
        [Tooltip("As it crumples, and when a stack gives a new one.")] public CourseSounds.Cue crumple, fresh;
        [Tooltip("Words as it crumples (a placeholder).")] public string crumpledWords = "That plane is worn out. Any stack of paper has another.";

        [Header("Dive (hold Sprint) and float (hold Crouch), D-0104")]
        [Tooltip("Diving: the glide speed times this...")] public float diveSpeed = 1.8f;
        [Tooltip("...and the sink times this.")] public float diveSink = 3.2f;
        [Tooltip("Floating: the glide speed times this...")] public float floatSpeed = 0.5f;
        [Tooltip("...and the sink times this.")] public float floatSink = 0.45f;

        [Header("Look")]
        [Tooltip("The model the toy rides (the Playroom pack's Paper_Plane_01). Its colliders are taken off.")]
        public GameObject planePrefab;
        [Tooltip("Turns the model so its nose points ahead (+Z) and its top is up. Set by the builder from the mesh.")]
        public Vector3 planeEuler;
        [Tooltip("The plane's length in the player's own units (the toy is 1.8 tall).")]
        public float planeLength = 5.4f;
        [Tooltip("Where the feet stand along the plane, a share of its length behind its middle.")]
        public float standBack = 0.08f;
        [Tooltip("How far the feet sink into the plane's deck (the mesh's top right under the feet), a share of its length.")]
        public float sinkIn = 0.01f;
        [Tooltip("The rider against the plane, own units: x right, y up, z forward. Live: change it while gliding.")]
        public Vector3 rideOffset = Vector3.zero;
        [Tooltip("The rider leans into the flight by this, degrees (+ forward). Live.")]
        public float rideLean = 8f;
        [Tooltip("Bank on a turn at the full turn rate, degrees.")]
        public float bankDegrees = 32f;
        [Tooltip("The nose follows the flight path by this share of its angle...")]
        public float pitchShare = 0.5f;
        [Tooltip("...and never more than this, degrees.")]
        public float maxPitch = 18f;
        [Tooltip("The camera pulls back by this share of its distance while gliding.")]
        public float cameraPullBack = 0.35f;

        [Header("Sound")]
        [Tooltip("The paper plane opening under the toy (and taken from the desk).")]
        public CourseSounds.Cue open;
        [Tooltip("Folded: landed, or Jump pressed again.")]
        public CourseSounds.Cue fold;
        [Tooltip("Played while gliding, louder with speed.")]
        public AudioClip windLoop;
        [Range(0f, 1f)] public float windVolume = 0.35f;

        [Header("Juice (how flying feels, never how it flies)")]
        [Tooltip("Master switch for everything in this block. Off: the glider looks and sounds as it did before; the flight is the same either way.")]
        public bool juiceOn = true;
        [Tooltip("A whoosh under the paper's rustle as the plane opens.")]
        public CourseSounds.Cue openWhoosh;
        [Range(0f, 0.6f), Tooltip("The plane snaps open: flattened and widened by this share, then springing back. 0 = off.")]
        public float openSquash = 0.3f;
        [Tooltip("...over this many seconds.")]
        public float openSquashSeconds = 0.35f;
        [Tooltip("The view kicks wider by this many degrees as the plane opens, then eases back. 0 = off.")]
        public float openKick = 5f;
        [Tooltip("...over this many seconds.")]
        public float openKickSeconds = 0.4f;
        [Range(0f, 1f), Tooltip("A small shake of the view as the plane opens (1 = the camera's strongest shake). 0 = off.")]
        public float openShake = 0.08f;
        [Tooltip("The view widens with speed, by up to this many degrees at the dive's top speed. It grows with the square of the speed, so most of it comes in a dive. 0 = off.")]
        public float speedFov = 8f;
        [Tooltip("How quickly the view follows the speed, per second (higher = snappier).")]
        public float speedFovResponse = 2.5f;
        [Tooltip("The view rolls into a turn by this many degrees at the full bank. 0 = off.")]
        public float cameraRoll = 3f;
        [Tooltip("The paper flutters: a quick small roll of the plane (never the rider), up to about this many degrees at the dive's top speed, less when slower. 0 = off.")]
        public float flutterDegrees = 2.5f;
        [Tooltip("How fast the flutter shakes, per second.")]
        public float flutterFrequency = 9f;
        [Tooltip("The look of the wing tips' trails (Polygon Arsenal's soft gradient, PolyGradientMirror_ADD). Empty = no trails.")]
        public Material trailMaterial;
        [Range(0f, 1f), Tooltip("How visible the wing-tip trails are at the dive's top speed (fainter when slower). 0 = off.")]
        public float trailAlpha = 0.35f;
        [Tooltip("How long a trail lasts, seconds.")]
        public float trailSeconds = 0.3f;
        [Tooltip("How wide a trail starts, own units (the toy is 1.8 tall); it narrows to nothing at its end.")]
        public float trailWidth = 0.1f;
        [Range(0f, 0.6f), Tooltip("Landing out of a glide: the rider squashes by this share, then springs back. 0 = off.")]
        public float landSquash = 0.22f;
        [Tooltip("...over this many seconds.")]
        public float landSquashSeconds = 0.35f;
        [Tooltip("The dust ring where the feet touch down out of a glide (Polygon Arsenal's SmokeCircleBright). Empty = none.")]
        public GameObject landPuff;
        [Tooltip("The dust ring's size: the pack effect's own size times this, times the player's size. 0 = off.")]
        public float landPuffSize = 0.25f;

        public static GlideSettings Load() => Resources.Load<GlideSettings>("Glide");

        /// <summary>The parachute's own numbers and looks (D-0571): Resources/Parachute. Its Plane Prefab is the canopy with its lines,
        /// its origin where the hands hold them. Null = no parachute (delete or rename the asset to take it out of the game).</summary>
        public static GlideSettings LoadParachute() => Resources.Load<GlideSettings>("Parachute");
    }
}
