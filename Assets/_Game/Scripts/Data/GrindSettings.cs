using UnityEngine;

namespace ShiftJam
{
    /// <summary>The rail grind (Device Lab). Every number and sound: Resources/Grind. Lengths and speeds are the rider's own units (a toy sprints 12).</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Rail Grind")]
    public sealed class GrindSettings : ScriptableObject
    {
        [Tooltip("OFF SWITCH.")] public bool on = true;
        [Tooltip("Who may.")] public bool toy = true, lifeSize;

        [Header("Automatic grind shoes")]
        public bool showShoes = true;
        public Material outsole, grindPlate;
        [Min(0.01f)] public float shoeWidth = 0.19f;
        [Min(0.01f)] public float shoeLength = 0.36f;
        public float ankleDrop = 0.095f;

        [Header("Landing on a rail")]
        [Tooltip("How far beside the rail the feet may come down.")] [Min(0.05f)] public float catchWide = 0.8f;
        [Tooltip("The same while jumping from one rail to another: more forgiving.")] [Min(0.05f)] public float catchWideHop = 1.5f;
        [Tooltip("How far over and under it.")] [Min(0f)] public float catchAbove = 0.3f, catchBelow = 0.5f;
        [Tooltip("Seconds before the rail just left can be landed on again.")] [Min(0f)] public float again = 0.35f;

        [Header("Speed")]
        [Tooltip("What it settles to, and with Sprint held.")] [Min(0f)] public float cruise = 13f, sprint = 18f;
        [Tooltip("Never slower, never faster.")] [Min(0f)] public float slowest = 6f, fastest = 30f;
        [Tooltip("With Crouch held it brakes to this.")] [Min(0f)] public float braked = 4f;
        [Tooltip("How quickly it speeds up to that, and how quickly it loses what is over it.")] [Min(0f)] public float gathers = 9f, loses = 2.5f;
        [Tooltip("How hard a slope pulls (free fall is 25).")] [Min(0f)] public float slope = 20f;

        [Header("Jumping off")]
        [Tooltip("For so long after a rail, Jump opens no plane and no parachute.")] [Range(0f, 3f)] public float planeWaits = 0.9f;
        [Min(0.1f)] public float jumpHeight = 2.4f;
        [Tooltip("Sideways, with the stick held to a side.")] [Min(0f)] public float sideways = 7f;
        [Tooltip("A rail on that side is aimed at by itself, with at most this much speed sideways. 0 = never.")] [Min(0f)] public float aims = 12f;
        [Tooltip("How much the stick bends the flight.")] [Min(0f)] public float steer = 6f;
        [Tooltip("The little hop off the end of a rail.")] [Min(0f)] public float endLift = 4f;

        [Header("Look and sound")]
        [Tooltip("The stance.")] public AnimationClip stance;
        [Min(0.01f)] public float stanceSeconds = 0.14f;
        [Tooltip("Degrees the stick leans the body to a side; that is the side it jumps to.")] [Range(0f, 50f)] public float lean = 20f;
        [Tooltip("The share of a bend's own lean that is shown, and its most in degrees.")] [Range(0f, 1f)] public float bendLean = 0.7f;
        [Range(0f, 60f)] public float bendMost = 34f;
        public ParticleSystem sparks;
        [Min(0f)] public float sparksSize = 0.5f;
        [Tooltip("Seconds between sparks at cruising speed.")] [Min(0.02f)] public float sparksEvery = 0.09f;
        [Tooltip("The scrape of metal while it rides.")] public AudioClip rolls;
        public AudioClip[] lands = new AudioClip[0], jumps = new AudioClip[0];
        [Range(0f, 1f)] public float rollsLoud = 0.4f, landsLoud = 0.5f, jumpsLoud = 0.45f;

        [Header("Juice (GrindJuice)")]
        [Tooltip("OFF SWITCH for all under this heading, and the scrape.")] public bool juice = true;
        [Tooltip("A stream of sparks off the feet, how many a second at the slowest and at a sprint, how big, and how much they fly up (0 = straight back).")] public ParticleSystem stream;
        [Min(0f)] public float streamSlow = 60f, streamFast = 220f, streamSize = 0.7f, streamUp = 1.4f;
        [Tooltip("One spark against the pack's own (which cannot be seen from behind the player): how big, how quick; and how wide they spread, degrees.")] [Min(0f)] public float sparkBig = 4.5f, sparkQuick = 1.7f; [Range(0f, 90f)] public float sparkWide = 45f;
        [Tooltip("The hot streak on the rail behind the feet.")] public Material glowLook;
        [ColorUsage(true, true)] public Color glowColour = new Color(1f, 0.55f, 0.16f, 0.85f);
        [Min(0f)] public float glowWide = 0.55f, glowSeconds = 0.28f;
        [Tooltip("A ring over the scrape that comes in with speed.")] public AudioClip rings;
        [Range(0f, 1f)] public float ringsLoud = 0.3f;
        [Tooltip("The view, degrees wider at a sprint; and kicked as the feet come down, and at a jump.")] [Range(0f, 20f)] public float speedView = 9f, landKick = 4f, jumpKick = 3f;
        [Tooltip("The view's rattle and the body's squash as the feet come down.")] [Range(0f, 1f)] public float landShake = 0.22f, landSquash = 0.2f;
        [Tooltip("Degrees the body tips to and fro to keep its balance.")] [Range(0f, 15f)] public float sway = 4f;
        [Tooltip("The pad: a kick at the landing, a buzz on the way.")] [Range(0f, 1f)] public float landRumble = 0.5f, rideRumble = 0.16f;

        [Header("Kind to the player")]
        [Tooltip("Speed added as the feet come down on a rail.")] [Min(0f)] public float landPush = 2f;
        [Tooltip("For so long after the end of a rail, Jump is still the jump off it.")] [Range(0f, 0.5f)] public float lateJump = 0.16f;

        private static GrindSettings _loaded;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Forget() => _loaded = null;
        /// <summary>Null when there is none, or it is switched off.</summary>
        public static GrindSettings Load() { if (_loaded == null) _loaded = Resources.Load<GrindSettings>("Grind"); return _loaded != null && _loaded.on ? _loaded : null; }
    }
}
