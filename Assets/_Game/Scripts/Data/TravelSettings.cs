using UnityEngine;

namespace ShiftJam
{
    /// <summary>D-0641: the ways through the house that are moved along (rails, wall runs, climbs). Which of the moves the game's player has, what a boost
    /// does to each, and how a way shows and sounds. One asset: Resources/Travel. Speeds and lengths of the moves are the player's own units.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Travel", fileName = "Travel")]
    public sealed class TravelSettings : ScriptableObject
    {
        [Header("Moves the player has everywhere (each works only on what is marked for it)")]
        public bool climb = true;
        public bool trellis = true, bars = true, rails = true, wallRun = true;

        [Header("What the body can do from the start (his rule, 30 Dec: moves from the start, gear is found)")]
        [Tooltip("Triple jump, long jump, backflip, side flip.")] public bool bigJumps = true;
        [Tooltip("Ground pound and dive.")] public bool pound = true;
        public bool spin = true, ball = true;
        [Tooltip("The jetpack can be worn once it is found; it is not his from the start.")] public bool jetpack = true;

        [Header("A boost taken on a way")]
        [Tooltip("At least this fast on a rail after it (a rail holds 30 at most).")] [Min(0f)] public float railSpeed = 26f;
        [Tooltip("The same on a wall; the run also starts anew.")] [Min(0f)] public float wallSpeed = 17f;
        [Tooltip("And in the air between two walls or rails.")] [Min(0f)] public float airSpeed = 17f;
        [Tooltip("For so long after a rail or a wall a boost in the air still counts.")] [Min(0f)] public float airSeconds = 1.6f;
        [Tooltip("On a climb: stamina given back, and a quick leap up of this length and time.")] [Min(0f)] public float climbStamina = 40f;
        [Min(0f)] public float climbLeap = 3.5f; [Min(0.05f)] public float climbLeapSeconds = 0.35f;
        [Tooltip("The view widens a moment, degrees.")] [Range(0f, 25f)] public float view = 8f;
        [Tooltip("Each boost taken within so many seconds of the last is a note higher.")] [Min(0f)] public float rowSeconds = 7f;
        [Tooltip("Those notes, in half tones over the first.")] public int[] notes = { 0, 2, 4, 7, 9, 12, 14, 16 };
        public AudioClip boost, note; [Range(0f, 1f)] public float boostLoud = 0.5f, noteLoud = 0.45f;
        public ParticleSystem burst; [Min(0f)] public float burstSize = 0.9f;
        [Tooltip("Flying off a rail or a wall faster than this: the burst again.")] [Min(0f)] public float leaveSpeed = 14f;

        [Header("How a way shows: pulses of light that run along it")]
        [Tooltip("This one colour means: here you can travel. Nothing else wears it.")] public Color colour = new Color(0.15f, 0.95f, 0.85f);
        public Mesh pulse; public Material pulseLook;
        [Tooltip("Also on ways that are no rail (climbs, wall runs). Off: only their lamps show them (his note, 30 Dec: the globs were too obvious).")] public bool onWays;
        [Tooltip("A rail stops showing itself once it has been ridden.")] public bool untilRidden = true;
        [Tooltip("So far over a rail's skin the glint runs.")] public float railOver = 0.02f;
        [Tooltip("The lamps' share of their own brightness.")] [Range(0f, 1f)] public float lampsShare = 0.65f;
        [Tooltip("Seen from so far away.")] [Min(1f)] public float seen = 90f;
        [Min(2f)] public float pulsesEvery = 22f; [Min(0f)] public float pulsesSpeed = 26f;
        [Tooltip("Half as thick, and half as long.")] public Vector2 pulseSize = new Vector2(0.32f, 1.5f);
        [Tooltip("Nearer to the view than this a pulse is gone, and from here on it has its whole size.")] [Min(0f)] public float pulseGone = 9f, pulseWhole = 22f;
        [Tooltip("The lamps along it and at its ends come on within this.")] [Min(1f)] public float lampsWithin = 70f; [Min(0.1f)] public float lampsFade = 2.5f;

        [Header("How it sounds")]
        [Tooltip("The hum is heard within this.")] [Min(1f)] public float hum = 34f; [Range(0f, 1f)] public float humLoud = 0.35f;
        [Tooltip("One chime as you come this near.")] [Min(0f)] public float reach = 9f; public AudioClip chime; [Range(0f, 1f)] public float chimeLoud = 0.4f;

        private static TravelSettings _loaded;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Forget() => _loaded = null;
        public static TravelSettings Load() { if (_loaded == null) _loaded = Resources.Load<TravelSettings>("Travel"); return _loaded; }
    }
}
