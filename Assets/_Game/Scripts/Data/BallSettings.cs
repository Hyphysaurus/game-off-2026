using UnityEngine;

namespace ShiftJam
{
    /// <summary>The rolling ball (Device Lab, D-0631). Resources/Ball. Lengths and speeds are the body's own units (a toy sprints 12.2, jumps 2 high).</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Rolling Ball")]
    public sealed class BallSettings : ScriptableObject
    {
        [Tooltip("OFF SWITCH: Roll is then the plain dodge again.")] public bool on = true;
        [Tooltip("Who may.")] public bool toy = true, lifeSize;

        [Header("Roll, at a run")]
        [Tooltip("Slower than this over the ground: the plain dodge.")] [Min(0f)] public float leastSpeed = 6f;
        [Tooltip("Seconds one roll takes.")] [Range(0.2f, 1.5f)] public float seconds = 0.5f;
        [Tooltip("At least this fast.")] [Min(1f)] public float starts = 13f;
        [Tooltip("Roll pressed again in this last share of a roll goes straight on into the next, so much faster, up to the most.")] [Range(0.1f, 1f)] public float rhythm = 0.55f;
        [Min(0f)] public float gains = 1.3f;
        [Min(1f)] public float most = 17f;
        [Tooltip("Degrees a second the stick turns it by. Pulled back further than the angle, he stands up.")] [Min(0f)] public float turns = 150f;
        [Range(60f, 180f)] public float stopsAt = 130f;

        [Header("Slopes")]
        [Tooltip("The share of gravity that pulls it down a slope (and holds it back up one).")] [Range(0f, 2f)] public float pull = 1.3f;
        [Tooltip("The most it goes down a slope; on the flat what is over the other most wears off by so much a second.")] [Min(1f)] public float mostDown = 22f;
        [Min(0f)] public float wears = 2f;
        [Tooltip("Down a slope this steep, degrees, it rolls on by itself.")] [Range(1f, 45f)] public float rollsOn = 6f;

        [Header("Jump out of it")]
        [Tooltip("A little higher than a long jump, as fast as it rolled.")] [Min(0.1f)] public float jumpHigh = 1.9f;
        [Min(0f)] public float steer = 8f;
        [Min(0f)] public float drag = 0.05f;
        [Tooltip("For so long after it, Jump opens no plane and no parachute.")] [Range(0f, 3f)] public float planeWaits = 0.6f;

        [Header("Look and sound")]
        [Tooltip("From about this fast he goes round twice in each roll, not once (D-0632).")] [Min(1f)] public float twiceFrom = 18f;
        public ParticleSystem dust;
        [Min(0f)] public float dustSize = 0.9f;
        public AudioClip[] rolls = new AudioClip[0];
        [Range(0f, 1f)] public float loud = 0.45f;
        [Tooltip("The view widens a moment as it goes faster, degrees.")] [Range(0f, 20f)] public float view = 3f;
        [Tooltip("Said once.")] public string title = "Rolling";
        [TextArea] public string hint = "Press it again near the end of each roll to keep going. Jump leaps out of it.";

        private static BallSettings _loaded;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Forget() => _loaded = null;
        /// <summary>Null when there is none, or it is switched off.</summary>
        public static BallSettings Load() { if (_loaded == null) _loaded = Resources.Load<BallSettings>("Ball"); return _loaded != null && _loaded.on ? _loaded : null; }
    }
}
