using UnityEngine;

namespace ShiftJam
{
    /// <summary>The feel every mini game shares (D-0541): what a good moment, a mistake, a win and a defeat do to the sound, the
    /// panel and the camera. Which moment is which is said by the games, through their voice.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Mini Game Juice")]
    public sealed class MiniGameJuiceSettings : ScriptableObject
    {
        public const string ResourceName = "MiniGameJuice";
        [Tooltip("The off switch for all of it.")] public bool on = true;

        [Header("A good moment")]
        [Tooltip("The panel grows by so much and springs back.")] public float punch = 0.09f;
        [Tooltip("Good moments closer together than this, in seconds, climb a scale.")] public float streakSeconds = 5f;
        [Tooltip("The scale, in half tones; it stays on the last one.")] public int[] scale = { 0, 2, 4, 7, 9, 12 };
        [Tooltip("The view zooms in by so many degrees for a moment, at a game one sits down to.")] public float zoom = 0.7f;
        public Color good = new Color(0.56f, 1f, 0.62f);

        [Header("A mistake")]
        [Tooltip("How hard the camera shakes, 0 to 1, and how long.")] public float shake = 0.22f;
        public float shakeSeconds = 0.25f;
        [Tooltip("The same at a game one sits down to, in degrees.")] public float seatedShake = 0.5f;
        [Tooltip("The panel shakes by so many pixels.")] public float panelShake = 9f;
        public Color bad = new Color(1f, 0.45f, 0.4f);

        [Header("A win")]
        public float winPunch = 0.2f;
        [Tooltip("Empty: the star moment's confetti.")] public ParticleSystem confetti;
        [Tooltip("Its size beside the toy, and before the camera at a game one sits down to.")] public float confettiSize = 0.8f, seatedConfetti = 0.45f;

        [Header("The last seconds")]
        [Tooltip("From so many seconds on the clock beats.")] public int lastSeconds = 5;
        public float clockPunch = 0.35f;
        public CourseSounds.Cue tick = new CourseSounds.Cue(null, 0.22f);

        private static MiniGameJuiceSettings _loaded;
        public static MiniGameJuiceSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<MiniGameJuiceSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<MiniGameJuiceSettings>();
            return _loaded;
        }
    }
}
