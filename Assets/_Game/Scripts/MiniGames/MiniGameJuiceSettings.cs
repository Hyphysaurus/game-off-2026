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

        [Header("The piece it happens to (D-0547)")]
        [Tooltip("A touched piece gets flatter by this share and springs back.")] public float pieceSquash = 0.16f;
        [Tooltip("A good one grows by this share.")] public float piecePop = 0.24f;
        [Tooltip("A wrong one shivers by this share.")] public float pieceShiver = 0.14f;
        public float pieceSeconds = 0.34f;
        [Tooltip("A touch. This and the sizes below are for a piece one unit from middle to edge.")] public ParticleSystem tap;
        public float tapSize = 2f;
        [Tooltip("Added when it was good.")] public ParticleSystem sparkle;
        public float sparkleSize = 2f;
        [Tooltip("A mistake, and the feet of a player who walks about in a game.")] public ParticleSystem puff;
        public float puffSize = 0.9f;
        [Tooltip("In place of these on water.")] public ParticleSystem splash;
        public float splashSize = 2.5f;
        [Tooltip("Added on water when it was good.")] public ParticleSystem jet;
        public float jetSize = 1f;
        [Tooltip("Pieces smaller or wider than this count as this, so that a tiny one still shows and a big one does not hide the board.")] public Vector2 widths = new Vector2(0.25f, 1.2f);
        [Tooltip("The width that counts for a toy who walks about in a game; a life-size player is as many times wider as taller.")] public float walker = 0.5f;
        [Tooltip("The walker's view widens by so many degrees at a good moment.")] public float walkerKick = 2.5f;

        [Header("A board's cursor (D-0547)")]
        [Tooltip("Higher is quicker. 0: it jumps from place to place.")] public float cursorSpeed = 28f;
        public CourseSounds.Cue step = new CourseSounds.Cue(null, 0.1f, 0.04f);

        [Header("Words that jump out (D-0592; PLACEHOLDERS, his to rewrite)")]
        [Tooltip("For good moments in a row: at the 2nd, the 4th, the 7th, the 11th and so on, in the big block letters; {0} = how many in a row. None: no words.")] public string[] streakWords = { "Nice!", "Great!", "Super!", "Wow!", "Amazing!", "x{0}!" };
        [Tooltip("One of these for a win (not when the star's own card comes).")] public string[] winWords = { "You did it!", "Hooray!", "Champion!" };
        [Tooltip("How many canvas pixels one letter pixel is, and how many seconds they stay.")] public int wordPixels = 2, winPixels = 4;
        public float wordSeconds = 0.95f, winSeconds = 1.9f;
        public Color[] wordColours = { new Color(1f, 0.92f, 0.45f), new Color(0.55f, 1f, 0.95f), new Color(1f, 0.66f, 0.9f), new Color(0.7f, 1f, 0.55f), new Color(1f, 0.75f, 0.4f) };

        [Header("The pad, the panel, the toy itself (D-0592)")]
        [Range(0f, 1f)] public float rumbleGood = 0.16f;
        [Range(0f, 1f)] public float rumbleBad = 0.42f, rumbleWin = 0.65f;
        [Tooltip("The panel springs in from the side in so many seconds. 0: it is just there.")] public float openSeconds = 0.32f;
        public CourseSounds.Cue open = new CourseSounds.Cue(null, 0.3f);
        [Tooltip("After a win the toy cheers, with its voice and, at a game it walks about in, with its arms.")] public bool toyCheers = true;

        private static MiniGameJuiceSettings _loaded;
        public static MiniGameJuiceSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<MiniGameJuiceSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<MiniGameJuiceSettings>();
            return _loaded;
        }
    }
}
