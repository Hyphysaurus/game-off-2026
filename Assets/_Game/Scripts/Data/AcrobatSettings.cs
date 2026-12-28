using UnityEngine;

namespace ShiftJam
{
    /// <summary>The triple jump, the long jump and kept speed (Device Lab, D-0618). Resources/Acrobat. Lengths and speeds are the jumper's own units (a toy sprints 12.2, jumps 2 high).</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Acrobat")]
    public sealed class AcrobatSettings : ScriptableObject
    {
        [Tooltip("OFF SWITCH.")] public bool on = true;
        [Tooltip("Who may.")] public bool toy = true, lifeSize;

        [Header("Triple jump: three jumps in rhythm, running")]
        public bool triple = true;
        [Tooltip("Slower than this over the ground: the count starts again.")] [Min(0f)] public float leastSpeed = 7.2f;
        [Tooltip("Jump again within so many seconds of landing.")] [Range(0.05f, 1f)] public float rhythm = 0.25f;
        [Min(0.1f)] public float second = 2.6f, third = 3.8f;
        [Tooltip("The third goes all the way up, also on a short press.")] public bool thirdFull = true;
        [Tooltip("The second and the third each add this much speed over the ground.")] [Min(0f)] public float gains = 0.8f;

        [Header("Long jump: Crouch, then Jump, at a sprint")]
        public bool longJump = true;
        [Tooltip("Slower than this: a plain jump. The walk is 7.75.")] [Min(0f)] public float longFrom = 8.5f;
        [Tooltip("Jump within so many seconds of Crouch. The speed is not taken for so long either.")] [Range(0.05f, 1f)] public float longWindow = 0.35f;
        [Min(0.1f)] public float longHeight = 1.7f;
        [Min(1f)] public float longSpeed = 17f;
        [Tooltip("How much the stick bends the flight, and how fast its speed wears off.")] [Min(0f)] public float steer = 8f;
        [Min(0f)] public float drag = 0.05f;

        [Header("Backflip: Crouch held, standing, then Jump (D-0631)")]
        public bool backflip = true;
        [Tooltip("Not when he goes faster than this.")] [Min(0f)] public float backMost = 3f;
        [Min(0.1f)] public float backHigh = 4f;
        [Tooltip("How fast he goes back.")] [Min(0f)] public float backSpeed = 3.2f;

        [Header("Side flip: running, turn right round, then Jump (D-0631)")]
        public bool sideFlip = true;
        [Tooltip("He must have run this fast. The walk is 7.75.")] [Min(0f)] public float sideFrom = 7f;
        [Tooltip("Degrees between the way he ran and the stick.")] [Range(60f, 180f)] public float sideAngle = 115f;
        [Tooltip("Jump within so many seconds of turning.")] [Range(0.05f, 1f)] public float sideWindow = 0.45f;
        [Min(0.1f)] public float sideHigh = 3.8f;
        [Min(0f)] public float sideSpeed = 8f;

        [Header("Both flips")]
        [Tooltip("Seconds one takes.")] [Range(0.2f, 1.5f)] public float flipSeconds = 0.62f;
        [Tooltip("Turning right round at a run skids: this sound, and dust.")] public AudioClip skid;
        [Range(0f, 1f)] public float skidLoud = 0.35f;

        [Header("Kept speed")]
        [Tooltip("No faster than this over the ground, whatever it came from.")] [Min(1f)] public float fastest = 17f;
        [Tooltip("After a landing the extra speed is all there for so long, then it wears off by so much a second.")] [Range(0f, 2f)] public float holds = 0.35f;
        [Min(0.1f)] public float wears = 6f;
        [Tooltip("A Jump pressed in a landing roll leaves it once this share of its clip has gone by.")] [Range(0f, 1f)] public float leavesRoll = 0.15f;
        [Tooltip("For so long after one of these jumps, Jump opens no plane and no parachute.")] [Range(0f, 3f)] public float planeWaits = 0.6f;

        [Header("Look and sound")]
        [Tooltip("Degrees the body lies forward in a long jump, and the seconds that takes.")] [Range(0f, 80f)] public float longLean = 38f;
        [Min(0.01f)] public float leanSeconds = 0.16f;
        public ParticleSystem dust;
        [Min(0f)] public float dustSize = 1.1f;
        public AudioClip[] jumps = new AudioClip[0];
        [Range(0f, 1f)] public float loud = 0.5f;
        [Tooltip("The view widens a moment on the third jump and the long jump, degrees.")] [Range(0f, 20f)] public float view = 5f;

        private static AcrobatSettings _loaded;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Forget() => _loaded = null;
        /// <summary>Null when there is none, or it is switched off.</summary>
        public static AcrobatSettings Load() { if (_loaded == null) _loaded = Resources.Load<AcrobatSettings>("Acrobat"); return _loaded != null && _loaded.on ? _loaded : null; }
    }
}
