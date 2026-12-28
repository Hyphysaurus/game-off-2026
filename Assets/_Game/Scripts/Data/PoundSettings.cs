using UnityEngine;

namespace ShiftJam
{
    /// <summary>The ground pound and the dive (Device Lab, D-0630). Resources/Pound. Lengths and speeds are the body's own units (a toy sprints 12.2, jumps 2 high).</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Ground Pound")]
    public sealed class PoundSettings : ScriptableObject
    {
        [Tooltip("OFF SWITCH.")] public bool on = true;
        [Tooltip("Who may.")] public bool toy = true, lifeSize;

        [Header("The flip: Crouch in the air")]
        [Tooltip("Seconds he hangs there and flips. A Jump in this time is the dive.")] [Range(0.05f, 1f)] public float flip = 0.3f;
        [Tooltip("So much higher he goes in it.")] [Min(0f)] public float rises = 0.35f;
        [Tooltip("The share of his speed over the ground that is left as it starts; it is gone by its end.")] [Range(0f, 1f)] public float carries = 0.25f;
        [Tooltip("Not this near the ground, nor with less than so many seconds to go to it: there Crouch is a crouch (the long jump's).")] [Min(0f)] public float leastHeight = 1f;
        [Range(0f, 0.5f)] public float landsIn = 0.12f;

        [Header("The slam")]
        [Tooltip("It starts at this speed and gathers so much a second, up to the fastest. The fall rule judges the height, not this.")] [Min(1f)] public float from = 14f;
        [Min(0f)] public float gathers = 160f;
        [Min(1f)] public float fastest = 34f;
        [Tooltip("After it he stays put for so long, unless he jumps.")] [Range(0f, 1f)] public float stays = 0.14f;

        [Header("What it hits, round the feet")]
        [Min(0.1f)] public float radius = 1.2f;
        [Tooltip("A breakable toy has 60: what is right under him breaks.")] [Min(0f)] public float damage = 80f;
        [Tooltip("The share left at the edge.")] [Range(0f, 1f)] public float edgeShare = 0.35f;
        [Tooltip("Shoves what has health; tosses what is loose, if it is no heavier than this.")] [Min(0f)] public float knock = 4f, toss = 4f, heaviest = 4f;

        [Header("Jump as he lands: a high jump")]
        [Tooltip("The third of three jumps goes 3.8.")] [Min(0.1f)] public float high = 4.6f;
        [Tooltip("Within so many seconds after he lands, or so many before.")] [Range(0f, 1f)] public float window = 0.4f;
        [Range(0f, 0.5f)] public float early = 0.25f;
        [Tooltip("For as long as that Jump counts he stays down on bent knees, and this bursts at his feet (D-0631).")] public bool crouches = true;
        public ParticleSystem cue;
        [Min(0f)] public float cueSize = 1f;

        [Header("The dive: Jump in the flip")]
        public bool dive = true;
        [Tooltip("Also so many seconds into the slam.")] [Range(0f, 0.3f)] public float late = 0.06f;
        [Tooltip("At least this fast; faster if he was, up to the most.")] [Min(1f)] public float diveSpeed = 15f;
        [Min(1f)] public float diveMost = 17f;
        [Min(0f)] public float diveUp = 0.6f;
        [Tooltip("How much the stick bends it, and how fast its speed wears off.")] [Min(0f)] public float steer = 6f;
        [Min(0f)] public float drag = 0.05f;
        [Tooltip("For so long after a dive or a high jump, Jump opens no plane and no parachute and fires no jetpack.")] [Range(0f, 3f)] public float planeWaits = 0.35f;

        [Header("Look and sound")]
        [Tooltip("Degrees he lies forward in the dive, and the seconds that takes.")] [Range(0f, 90f)] public float lies = 74f;
        [Min(0.01f)] public float liesIn = 0.12f;
        public ParticleSystem dust;
        [Min(0f)] public float slamDust = 2.2f, jumpDust = 1.2f;
        [Range(0f, 1f)] public float shake = 0.3f;
        [Min(0f)] public float shakeSeconds = 0.2f;
        [Tooltip("The view widens a moment in the dive and the high jump, degrees.")] [Range(0f, 20f)] public float view = 4f;
        public AudioClip[] flips = new AudioClip[0], slams = new AudioClip[0], leaps = new AudioClip[0];
        [Range(0f, 1f)] public float flipsLoud = 0.45f, slamsLoud = 0.8f, leapsLoud = 0.5f;
        [Tooltip("Said once.")] public string title = "Ground pound";
        [TextArea] public string hint = "Jump during the flip to dive. Jump as you land to go high.";

        private static PoundSettings _loaded;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Forget() => _loaded = null;
        /// <summary>Null when there is none, or it is switched off.</summary>
        public static PoundSettings Load() { if (_loaded == null) _loaded = Resources.Load<PoundSettings>("Pound"); return _loaded != null && _loaded.on ? _loaded : null; }
    }
}
