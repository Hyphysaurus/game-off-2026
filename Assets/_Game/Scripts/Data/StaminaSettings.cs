using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The player's stamina (D-0257), on Resources/Stamina (Create > Shift Jam > Stamina Settings, in a Resources folder, to
    /// tune); without one these defaults play. Sprinting and gliding use it up; it comes back a moment after the last use.
    /// Run it down to nothing and the toy is worn out (the Zelda rule): no sprint, and no paper plane, until it is full
    /// again. Everything is a share of the meter, so the toy and the kid use it the same. The wheel beside the player shows
    /// it only while it is not full (a toy wind-up key since D-0268).
    /// </summary>
    [CreateAssetMenu(menuName = "Shift Jam/Stamina Settings", fileName = "Stamina")]
    public sealed class StaminaSettings : ScriptableObject
    {
        public const string ResourceName = "Stamina";

        [Tooltip("OFF SWITCH: unticked, stamina never runs out (sprint and glide as long as you like) and the wheel never shows.")]
        public bool staminaOn = true;
        [Min(1f), Tooltip("How much stamina a full meter holds.")]
        public float max = 100f;

        [Header("What uses it")]
        [Min(0f), Tooltip("Used up a second while sprinting on the ground (100 / 18 = about 5.5 seconds of sprint from full).")]
        public float sprintDrain = 18f;
        [Min(0f), Tooltip("Used up a second while the paper plane is open (100 / 12 = about 8 seconds of glide from full).")]
        public float glideDrain = 12f;
        [Min(0f), Tooltip("Used up a second while hanging from a ledge (D-0416; 100 / 6 = about 16 seconds of hang from full). Worn out, the hands let go.")]
        public float hangDrain = 6f;

        [Header("Coming back")]
        [Min(0f), Tooltip("Seconds after the last sprint or glide before it starts coming back.")]
        public float regenDelay = 0.8f;
        [Min(0.1f), Tooltip("Stamina back a second once it is coming back.")]
        public float regenRate = 35f;
        [Min(0.1f), Tooltip("Stamina back a second while worn out (run down to nothing): it has to come back to Recover Share of full before sprint and the plane work again.")]
        public float tiredRegenRate = 30f;
        [Range(0.05f, 1f), Tooltip("Worn out ends once the meter is back to this share of full (D-0391). 1 = the jam build: it had to fill all the way, about 4.1 s of walking. 0.4 = about 2.1 s, and the sprint that follows starts from a meter 40 % full.")]
        public float recoverShare = 0.4f;
        /// <summary>The share of full that ends worn out, in play now (the jam build's feel waits for all of it).</summary>
        public float RecoverShare => MovementSettings.JamFeel ? 1f : Mathf.Clamp(recoverShare, 0.05f, 1f);

        [Header("Worn out")]
        [Tooltip("When stamina runs out while gliding, the paper plane folds (and the toy falls, so the fall rule applies). Unticked: the plane stays open with an empty meter.")]
        public bool foldGlideWhenEmpty = true;
        [Tooltip("While worn out the paper plane will not open (Jump in the air does nothing).")]
        public bool noGlideWhileTired = true;
        [Range(0f, 1f), Tooltip("At or under this share the wheel turns red and flashes.")]
        public float lowShare = 0.25f;

        [Header("The wheel (beside the player, only while not full)")]
        [Tooltip("Unticked: no wheel (stamina still works).")]
        public bool wheelOn = true;
        [Range(1, 4), Tooltip("Screen pixels per pixel of the wheel's 22-pixel ring (at 1080 high).")]
        public int wheelPixels = 2;
        [Range(0f, 1.5f), Tooltip("The point the wheel follows: this share of the body's height up from the feet (0.85 = about the shoulder).")]
        public float bodyShare = 0.85f;
        [Tooltip("The wheel's middle from that point on screen, pixels at 1080 high (+x right, +y up).")]
        public Vector2 offset = new Vector2(64f, 24f);
        [Tooltip("In first person (no body on screen): the wheel's middle from the screen's middle, pixels at 1080 high.")]
        public Vector2 firstPersonOffset = new Vector2(96f, -48f);
        [Min(0f), Tooltip("Kept this far inside the screen's edges, pixels at 1080 high.")]
        public float edgeMargin = 48f;
        [Min(0f), Tooltip("Seconds the wheel stays once full before it fades.")]
        public float hideAfter = 0.6f;
        [Min(0.01f), Tooltip("Seconds it takes to fade out (and a third of that to come in).")]
        public float fadeSeconds = 0.25f;
        [Tooltip("The wheel's colour (a pixel-palette green).")]
        public Color wheelColour = new Color32(0x72, 0xF0, 0x8A, 0xFF);
        [Tooltip("Its colour when low or worn out.")]
        public Color lowColour = new Color(1f, 0.22f, 0.3f);
        [Min(0.5f), Tooltip("Flashes a second when low or worn out.")]
        public float flashes = 5f;

        [Header("Wind-up key (D-0268)")]
        [Tooltip("The wheel is a toy's wind-up key: its bow fills with stamina, it winds (clicking) while stamina comes back, unwinds slowly while it is used, and rattles when worn out. Unticked: the old green ring (D-0257).")]
        public bool keyOn = true;
        [Range(4, 16), Tooltip("Pictures in one full turn of the key (8 = a step every eighth of a turn). Each step is a redrawn pixel picture, not a smooth spin.")]
        public int keySteps = 8;
        [Min(0f), Tooltip("Turns a second while stamina comes back (1 with 8 steps = 8 clicks a second).")]
        public float windTurns = 1f;
        [Min(0f), Tooltip("Turns a second the other way while stamina is being used (slow: the spring letting go).")]
        public float unwindTurns = 0.25f;
        [Tooltip("A small click at each winding step. Unticked: the key winds silently.")]
        public bool clickOn = true;
        [Tooltip("The winding click (CasePortman UI Clicked_In_08). None = silent.")]
        public AudioClip clickClip;
        [Range(0f, 1f), Tooltip("How loud the winding click is.")]
        public float clickVolume = 0.25f;
        [Tooltip("When stamina runs out the key shakes for a moment. Unticked: no shake (it still flashes red).")]
        public bool rattleOn = true;
        [Min(0f), Tooltip("Seconds the key shakes when stamina runs out.")]
        public float rattleSeconds = 0.6f;
        [Range(1, 3), Tooltip("How far the key shakes, in key pixels.")]
        public int rattlePixels = 1;
        [Tooltip("The key's tint on its red flashes while worn out (multiplies the brass).")]
        public Color tiredKeyTint = new Color(1f, 0.45f, 0.45f);

        private static StaminaSettings _loaded;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Forget() => _loaded = null;

        /// <summary>Resources/Stamina, or these defaults when there is no such asset. Loaded once and kept.</summary>
        public static StaminaSettings Load()
        {
            if (_loaded != null) return _loaded;
            _loaded = Resources.Load<StaminaSettings>(ResourceName);
            if (_loaded == null)
            {
                _loaded = CreateInstance<StaminaSettings>();
                _loaded.name = ResourceName + " (defaults)";
                _loaded.hideFlags = HideFlags.DontSave;
            }
            return _loaded;
        }
    }
}
