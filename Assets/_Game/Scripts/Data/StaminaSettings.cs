using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The player's stamina (D-0257), on Resources/Stamina (Create > Shift Jam > Stamina Settings, in a Resources folder, to
    /// tune); without one these defaults play. Sprinting and gliding use it up; it comes back a moment after the last use.
    /// Run it down to nothing and the toy is worn out (the Zelda rule): no sprint, and no paper plane, until it is full
    /// again. Everything is a share of the meter, so the toy and the kid use it the same. The wheel beside the player shows
    /// it only while it is not full.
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

        [Header("Coming back")]
        [Min(0f), Tooltip("Seconds after the last sprint or glide before it starts coming back.")]
        public float regenDelay = 0.8f;
        [Min(0.1f), Tooltip("Stamina back a second once it is coming back.")]
        public float regenRate = 35f;
        [Min(0.1f), Tooltip("Stamina back a second while worn out (run down to nothing): it has to fill all the way before sprint and the plane work again.")]
        public float tiredRegenRate = 30f;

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
