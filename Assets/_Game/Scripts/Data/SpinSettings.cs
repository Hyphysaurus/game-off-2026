using UnityEngine;

namespace ShiftJam
{
    /// <summary>The spin in the air (Device Lab, D-0631). Resources/Spin. Lengths and speeds are the body's own units (a toy sprints 12.2, jumps 2 high).</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Air Spin")]
    public sealed class SpinSettings : ScriptableObject
    {
        [Tooltip("OFF SWITCH.")] public bool on = true;
        [Tooltip("Who may.")] public bool toy = true, lifeSize;
        [Tooltip("It stops a fall and lifts him so much; on the way up it adds so much to the top.")] [Min(0f)] public float rises = 0.3f;
        [Tooltip("The share of his speed over the ground that is left.")] [Range(0f, 1f)] public float keeps = 0.85f;
        [Tooltip("With the ground this near, or less than so many seconds away, the press is the roll's out of the landing.")] [Min(0f)] public float leastHeight = 0.4f;
        [Range(0f, 0.5f)] public float landsIn = 0.16f;

        [Header("Look and sound")]
        [Min(0.05f)] public float seconds = 0.42f;
        [Tooltip("Times round.")] [Range(1, 5)] public int turns = 2;
        public ParticleSystem dust;
        [Min(0f)] public float dustSize = 1f;
        public AudioClip[] spins = new AudioClip[0];
        [Range(0f, 1f)] public float loud = 0.5f;
        [Tooltip("Said once.")] public string title = "Spin";
        [TextArea] public string hint = "Once in each jump: it stops a fall for a moment.";

        private static SpinSettings _loaded;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Forget() => _loaded = null;
        /// <summary>Null when there is none, or it is switched off.</summary>
        public static SpinSettings Load() { if (_loaded == null) _loaded = Resources.Load<SpinSettings>("Spin"); return _loaded != null && _loaded.on ? _loaded : null; }
    }
}
