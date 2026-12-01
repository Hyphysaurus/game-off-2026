using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The pixel status panel's hearts and shift orbs (D-0257, his "follow the zelda formula"), on Resources/StatusHud
    /// (Create > Shift Jam > Status Hud Settings, in a Resources folder, to tune); without one these defaults play. Health
    /// is a row of hearts, each emptying a quarter at a time; the shield is more hearts after them in its own colour, which
    /// go first and fill back up; the shift charge is one orb per charge. Only with the pixel look on (PixelKit).
    /// </summary>
    [CreateAssetMenu(menuName = "Shift Jam/Status Hud Settings", fileName = "StatusHud")]
    public sealed class StatusHudSettings : ScriptableObject
    {
        public const string ResourceName = "StatusHud";

        [Tooltip("OFF SWITCH: unticked, the status panel is as before (D-0243): health and shift as bars of cells, the shield a thin strip.")]
        public bool heartsOn = true;

        [Header("Hearts")]
        [Min(1f), Tooltip("Health in one heart (20: 5 hearts at 100). The shield's hearts hold the same.")]
        public float hpPerHeart = 20f;
        [Range(1, 20), Tooltip("Hearts on one line before the next line starts.")]
        public int heartsPerRow = 10;
        [Range(1, 4), Tooltip("Screen pixels per pixel of a heart (they are 14 by 12), at 1080 high.")]
        public int heartPixels = 2;
        [Range(0, 4), Tooltip("Heart pixels between two hearts.")]
        public int heartGap = 1;
        [Tooltip("The health hearts' colour.")]
        public Color heartColour = new Color32(0xFF, 0x4A, 0x6E, 0xFF);
        [Tooltip("The shield hearts' colour (his panel's lilac; PixelKit's gold or cyan also read well).")]
        public Color shieldColour = new Color32(0xCF, 0xC3, 0xF2, 0xFF);
        [Min(0.05f), Tooltip("Seconds a heart flashes white when it loses a quarter.")]
        public float hitFlash = 0.25f;
        [Tooltip("Low health (at or under PlayerHealth's Low Health Share) makes the last heart beat.")]
        public bool beatWhenLow = true;
        [Min(0.2f), Tooltip("Seconds between two beats.")]
        public float beatPeriod = 0.7f;
        [Min(0.02f), Tooltip("Seconds a beat holds the heart big.")]
        public float beatHold = 0.14f;
        [Range(1f, 2f), Tooltip("How big a beat makes the heart. Keep it a whole number of screen pixels per heart pixel (1.5 at Heart Pixels 2) or it smudges.")]
        public float beatScale = 1.5f;

        [Header("Shift orbs")]
        [Tooltip("D-0369: each charge is the shift core's own orb, drawn small (MiniOrbView): lit and breathing when charged, grey and still when spent. Off = the flat icon as before.")]
        public bool liveOrbs = true;
        [Min(0.5f), Tooltip("D-0369: the live orb's size against the flat icon's.")]
        public float liveOrbScale = 1.6f;
        [Range(1, 4), Tooltip("Screen pixels per pixel of an orb (the IconSet's shift icon, or a 14-pixel orb drawn in code when it has none).")]
        public int orbPixels = 2;
        [Min(0f), Tooltip("Room between two orbs, and between the orbs and the SHIFT label, pixels at 1080 high.")]
        public float orbGap = 8f;
        [Tooltip("A spent orb's tint (dim).")]
        public Color spentTint = new Color(0.45f, 0.4f, 0.62f, 0.6f);
        [Min(0.05f), Tooltip("Seconds an orb pops when it fills back up.")]
        public float popSeconds = 0.35f;
        [Range(1f, 2f), Tooltip("How big the pop makes it (whole pixels at 1.5 with Orb Pixels 2).")]
        public float popScale = 1.5f;
        [Min(0.2f), Tooltip("While the toy realizes it can shift (ShiftMoments > Realize): seconds between two pulses of the orbs.")]
        public float pulsePeriod = 0.6f;

        private static StatusHudSettings _loaded;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Forget() => _loaded = null;

        /// <summary>Resources/StatusHud, or these defaults when there is no such asset. Loaded once and kept.</summary>
        public static StatusHudSettings Load()
        {
            if (_loaded != null) return _loaded;
            _loaded = Resources.Load<StatusHudSettings>(ResourceName);
            if (_loaded == null)
            {
                _loaded = CreateInstance<StatusHudSettings>();
                _loaded.name = ResourceName + " (defaults)";
                _loaded.hideFlags = HideFlags.DontSave;
            }
            return _loaded;
        }
    }
}
