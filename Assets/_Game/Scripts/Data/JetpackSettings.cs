using UnityEngine;

namespace ShiftJam
{
    /// <summary>The jetpack (D-0627): Jump in the air is one burst up, and the ground fills it again. Every number, sound and word: Resources/Jetpack. Lengths and speeds in the toy's own units.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Jetpack")]
    public sealed class JetpackSettings : ScriptableObject
    {
        [Tooltip("OFF SWITCH: unticked, there is no jetpack.")] public bool on = true;

        [Header("The burst (a jump is 2 high, the spring shoes' 3.4)")]
        [Tooltip("Bursts before it has to touch the ground.")] [Range(1, 5)] public int bursts = 1;
        [Tooltip("Seconds it pushes with Jump held. With the numbers below a full burst is about 5.1 high.")] [Range(0.1f, 2f)] public float seconds = 0.5f;
        [Tooltip("How hard it pushes, and the fastest it goes up.")] [Min(1f)] public float push = 40f;
        [Min(1f)] public float fastest = 9f;
        [Tooltip("A fall is caught this hard first; that time is not taken off the burst.")] [Min(1f)] public float catches = 90f;
        [Tooltip("Let go of Jump: the share of the rise that is left, as with a jump. And the shortest burst there is, seconds of rising: a tap always stops a fall.")] [Range(0f, 1f)] public float cut = 0.5f;
        [Range(0f, 0.4f)] public float least = 0.14f;

        [Header("The hover: Jump still held when the burst is done (D-0628)")]
        [Tooltip("Seconds it holds him up after the top of the burst. 0: no hover, the burst is all.")] [Range(0f, 4f)] public float hover = 1f;
        [Tooltip("How fast he sinks meanwhile. No height is gained by it, only time and distance.")] [Min(0f)] public float hoverSink = 1f;
        [Tooltip("The flames in the hover, against the burst's; they shrink to the second as it runs out.")] public Vector2 hoverFlames = new Vector2(0.7f, 0.25f);
        [Tooltip("The last so many seconds it sputters.")] [Range(0f, 1f)] public float sputters = 0.35f;
        [Range(0f, 1f)] public float hoverLoud = 0.22f;
        [Tooltip("Falling, and so many seconds from the ground: a press of Jump is the next jump, not a burst (the motor remembers a press for 0.12). Not when the landing would break him.")] [Range(0f, 0.12f)] public float landsIn = 0.11f;

        [Header("On the back")]
        [Tooltip("The model: a skinned piece that follows one bone (ithappy's Backpack_022).")] public GameObject model;
        [Tooltip("Where the model's zero, at the feet of the body it was made for, is from the chest bone: right, up, forward.")] public Vector3 place = new Vector3(0f, -1.1f, -0.03f);
        [Min(0.01f)] public float size = 1.1f;
        [Tooltip("How far it rattles while it burns.")] [Range(0f, 0.05f)] public float shakes = 0.007f;

        [Header("The sticks (in the model's own space)")]
        public Vector3 stickRight = new Vector3(0.25f, 0.985f, 0.456f);
        public Vector3 stickLeft = new Vector3(-0.269f, 0.985f, 0.456f);
        [Tooltip("Half a stick's thickness.")] [Min(0f)] public float stickThick = 0.03f;
        [Range(0f, 110f)] public float fingers = 72f;
        [Tooltip("Seconds the hands stay on them after the burst.")] [Range(0f, 1f)] public float holdsOn = 0.2f;

        [Header("The legs hang while it burns")]
        [Tooltip("Degrees: thighs forward, knees bent; one leg so much more than the other.")] public Vector2 legs = new Vector2(12f, 26f);
        [Range(0f, 1f)] public float legsApart = 0.5f;
        [Tooltip("Left behind by so many seconds of his speed; how fast they swing, how soon that dies down; and the toes, 0 = straight down.")] [Range(0f, 0.1f)] public float legsTrail = 0.012f;
        [Range(2f, 30f)] public float legsSwing = 11f;
        [Range(0.1f, 1.5f)] public float legsSettle = 0.5f;
        [Range(0f, 90f)] public float toes = 30f;

        [Header("The flames (they blow along their own forward)")]
        public ParticleSystem jet;
        [Min(0.01f)] public float jetSize = 0.8f;
        [Tooltip("Burns while there is a burst left.")] public ParticleSystem pilot;
        [Min(0.01f)] public float pilotSize = 0.34f;
        [Tooltip("The right nozzle's end, in the model's own space; the left one mirrors it.")] public Vector3 nozzle = new Vector3(0.115f, 0.54f, -0.199f);
        public ParticleSystem dust; [Min(0f)] public float dustSize = 1.2f;
        [Tooltip("Degrees the view kicks wider.")] [Range(0f, 15f)] public float view = 4f;

        [Header("Sound")]
        public AudioClip burst; [Range(0f, 1f)] public float burstLoud = 0.5f;
        public AudioClip dry, refilled, puts, takes; [Range(0f, 1f)] public float smallLoud = 0.45f;

        [Header("Words (PLACEHOLDERS, his to rewrite)")]
        public string putOn = "Put on the jetpack";
        public string takeOff = "Hang the jetpack back";
        public string tooBig = "Far too small for this back";
        public string gotTitle = "Jetpack!";
        [Tooltip("{0} = the key.")] public string gotWords = "Press <b>{0}</b> again in the air and hold it: up, then hover. The ground fills it again.";
        [Tooltip("Once it is his: how to change over. {0} = the key.")] public string swapWords = "<b>{0}</b> takes it off: then Jump opens the paper plane again.";
        [Tooltip("Beside the key while the toy falls.")] public string airborneWords = "Jetpack";

        private static JetpackSettings _loaded;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Forget() => _loaded = null;
        /// <summary>Null when the game has none, or it is switched off.</summary>
        public static JetpackSettings Load() { if (_loaded == null) _loaded = Resources.Load<JetpackSettings>("Jetpack"); return _loaded != null && _loaded.on ? _loaded : null; }
    }
}
