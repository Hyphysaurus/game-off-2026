using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The kid's stomp (D-0291, borrowed from DK Bananza: being big should feel powerful). The numbers KidStomp reads, in
    /// the player's own sizes (multiplied by its scale, so a kid's radius is 35 times a toy's). Lives at
    /// Resources/StompSettings; without the asset the code's defaults below are used.
    /// </summary>
    [CreateAssetMenu(menuName = "Shift Jam/Stomp Settings", fileName = "StompSettings")]
    public sealed class StompSettings : ScriptableObject
    {
        public const string ResourcePath = "StompSettings";

        [Tooltip("Off: landings never stomp.")] public bool on = true;
        [Tooltip("Only at kid size (the toy's landings stay plain).")] public bool kidOnly = true;
        [Tooltip("The drop that makes a stomp, from the highest point of the jump or fall to the landing, in the player's own heights (Movement > Jump Height is 2: a plain jump on the flat never stomps).")]
        [Min(0f)] public float leastDrop = 3.5f;
        [Tooltip("How far round the feet things are hit, in the player's own units (times its scale).")]
        [Min(0.1f)] public float radius = 1.6f;
        [Tooltip("The hit at the feet (a breakable toy has 60). It falls off to Edge Share of it at the radius's edge.")]
        [Min(0f)] public float damage = 120f;
        [Tooltip("Share of the damage and the toss left at the radius's edge.")]
        [Range(0f, 1f)] public float edgeShare = 0.35f;
        [Tooltip("The knock a hit thing takes (outward and up), in the player's own units per second (times its scale).")]
        [Min(0f)] public float knock = 6f;
        [Tooltip("Loose things (a Rigidbody with no health, not kinematic, lighter than Heaviest) are tossed this fast, in the player's own units per second (times its scale).")]
        [Min(0f)] public float toss = 5f;
        [Tooltip("A loose thing heavier than this is left alone (the cars, the furniture).")]
        [Min(0f)] public float heaviest = 20f;
        [Tooltip("The camera's shake: how hard (0 to 1) and for how long.")]
        [Range(0f, 1f)] public float shake = 0.55f;
        [Min(0f)] public float shakeSeconds = 0.35f;
        [Tooltip("The thud. Empty: no sound of its own (the landing's own sound still plays).")]
        public AudioClip thud;
        [Range(0f, 1f)] public float thudVolume = 0.8f;
        [Tooltip("Seconds before another stomp can happen.")]
        [Min(0f)] public float rest = 0.4f;

        private static StompSettings _loaded;

        /// <summary>The asset, or a copy with the defaults when there is none.</summary>
        public static StompSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<StompSettings>(ResourcePath);
            if (_loaded == null) _loaded = CreateInstance<StompSettings>();
            return _loaded;
        }
    }
}
