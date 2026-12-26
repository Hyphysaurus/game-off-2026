using UnityEngine;

namespace ShiftJam
{
    /// <summary>D-0587: how a body swims. Speeds and lengths in its own units (a toy is 1.8 tall and walks 7.75 a second).</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Swim Settings")]
    public sealed class SwimSettings : ScriptableObject
    {
        public const string ResourceName = "SwimSettings";

        [Header("In the water")]
        [Range(0.3f, 0.95f), Tooltip("How much of it is under water when it floats. Deeper than this and it swims.")] public float floatsAt = 0.66f;
        [Min(0.5f)] public float speed = 5f;
        [Min(0.5f), Tooltip("With Sprint held.")] public float fast = 7.4f;
        [Min(1f)] public float gathers = 15f, slowsDown = 7f;
        [Min(0f), Tooltip("It bobs this much.")] public float bob = 0.07f;
        [Min(0f), Tooltip("Jump: how high out of the water.")] public float leap = 2.1f;

        [Header("Under water (Crouch held)")]
        [Min(0.5f)] public float sinks = 5f;
        [Min(0.5f)] public float rises = 7f;
        [Min(1f), Tooltip("Seconds it can hold its breath; then it goes up by itself.")] public float breath = 14f;

        [Header("Wading")]
        [Range(0.05f, 1f), Tooltip("From this much of it under water it walks slower...")] public float wadesFrom = 0.12f;
        [Range(0.2f, 1f), Tooltip("...down to this share of its speed.")] public float wadesAt = 0.62f;

        [Header("What is seen and heard")]
        public ParticleSystem splash;
        [Min(0f)] public float splashSize = 2.6f, strokeSize = 0.7f;
        public AudioClip[] into = new AudioClip[0], strokes = new AudioClip[0], bubbles = new AudioClip[0];
        [Range(0f, 1f)] public float loud = 0.6f;
        [Min(0.1f), Tooltip("Seconds from one stroke to the next.")] public float strokeEvery = 0.62f;

        private static SwimSettings _own;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Forget() => _own = null;
        public static SwimSettings Load() { if (_own == null) _own = Resources.Load<SwimSettings>(ResourceName); if (_own == null) _own = CreateInstance<SwimSettings>(); return _own; }
    }
}
