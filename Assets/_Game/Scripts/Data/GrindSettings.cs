using UnityEngine;

namespace ShiftJam
{
    /// <summary>The rail grind (Device Lab). Every number and sound: Resources/Grind. Lengths and speeds are the rider's own units (a toy sprints 12).</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Rail Grind")]
    public sealed class GrindSettings : ScriptableObject
    {
        [Tooltip("OFF SWITCH.")] public bool on = true;
        [Tooltip("Who may.")] public bool toy = true, lifeSize;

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
        public AudioClip rolls;
        public AudioClip[] lands = new AudioClip[0], jumps = new AudioClip[0];
        [Range(0f, 1f)] public float rollsLoud = 0.4f, landsLoud = 0.5f, jumpsLoud = 0.45f;

        private static GrindSettings _loaded;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Forget() => _loaded = null;
        /// <summary>Null when there is none, or it is switched off.</summary>
        public static GrindSettings Load() { if (_loaded == null) _loaded = Resources.Load<GrindSettings>("Grind"); return _loaded != null && _loaded.on ? _loaded : null; }
    }
}
