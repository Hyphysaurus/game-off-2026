using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The toy's words and warnings round shifting (D-0251), on Resources/ShiftMoments (Land Under Bed Dark makes it when
    /// missing and never overwrites it; without it these defaults are used). Every line is a PLACEHOLDER for him to rewrite
    /// (in-game text written by Claude counts for Steam's AI disclosure). Each line is said once per save slot.
    /// </summary>
    [CreateAssetMenu(menuName = "Shift Jam/Shift Moments", fileName = "ShiftMoments")]
    public sealed class ShiftMomentsSettings : ScriptableObject
    {
        public const string ResourceName = "ShiftMoments";

        [Header("The bedroom reveal after the first shift")]
        [Tooltip("Schedule the bedroom-reveal line once per save.")]
        public bool firstShiftOn = true;
        [Tooltip("After the gun snatch (a monster takes the dart gun under the bed, GunSnatch) has finished and the view is back: HIS words (26 Nov). Empty = none.")]
        public string firstShiftLine2 = "Is this... my childhood bedroom? I must be dreaming...";
        [Tooltip("This word in the line wobbles (empty = none).")]
        public string firstShiftWobble2 = "dreaming";
        [Min(0f), Tooltip("Minimum gap after the gun snatch before the line or the Shift control hint.")]
        public float afterSnatchGap = 0.8f;
        [Min(0f), Tooltip("Extra delay before the line can start after shifting.")]
        public float firstShiftDelay = 0.4f;

        [Header("Shrinking in the air breaks the toy (his 26 Nov: keep the death, show the warning)")]
        [Tooltip("While the kid is in the air with a shift ready and no paper plane, and a shrink right now would drop the toy further than the fall rule allows, the shift row of the status panel flashes this colour. Off = no warning.")]
        public bool warnOn = true;
        [Tooltip("The warning's colour.")]
        public Color warnColour = new Color(1f, 0.22f, 0.3f);
        [Min(0.5f), Tooltip("Flashes a second.")]
        public float warnFlashes = 4f;
        [Tooltip("The first time a shrink in the air breaks the toy, it says Fall Line as it comes back (the clue: the paper plane on the bed). Off = nothing.")]
        public bool fallLineOn = true;
        [Tooltip("PLACEHOLDER words.")]
        public string fallLine = "Too high for a toy... that paper plane on the bed could float me down.";
        [Tooltip("This word in the line wobbles (empty = none).")]
        public string fallLineWobble = "float";
        [Min(0.5f), Tooltip("A fall counts as the shrink's when it breaks the toy within this many seconds of the shrink starting.")]
        public float fallLineWindow = 4f;
        [Min(0f), Tooltip("Seconds after the toy is put back before the line starts.")]
        public float fallLineDelay = 0.8f;

        [Header("The kid at the bed's way in (his 26 Nov: \"it isnt clear that we must SHIFT to regular size\")")]
        [Tooltip("The first time the kid comes near the monsters' way in under the bed, it says Bed Line. Off = nothing.")]
        public bool bedHintOn = true;
        [Tooltip("PLACEHOLDER words.")]
        public string bedLine = "I'm way too big to fit under there. I need to shift back down.";
        [Tooltip("This word in the line wobbles (empty = none).")]
        public string bedLineWobble = "shift";
        [Min(1f), Tooltip("How near the way in the kid's feet must come (world units; the kid is 63 tall).")]
        public float bedHintRadius = 45f;

        [Header("The carried Shift control hint")]
        [Tooltip("After the first shift and a core or gold-star refill, the status panel pulses the shift orb and shows the Shift control. A reset, loaded save, door or pickup does not trigger it.")]
        public bool realizeOn = true;
        [Min(0f), Tooltip("Seconds after the refill before the hint can start. It also waits for the first shift, bedroom-reveal line and gun snatch.")]
        public float realizeDelay = 1.2f;
        [Min(0f), Tooltip("Minimum gap after a speech line starts before showing the control hint.")]
        public float realizeAfterLine = 4.5f;
        [Min(0f), Tooltip("Seconds the shift orb pulses with the control beside it.")]
        public float realizePulse = 5f;
        [Tooltip("The keys shown beside the orb while it pulses, as the HUD's prompts write them (\"F/RB\": the F key's glyph and the pad's RB). Empty = the orb pulses alone.")]
        public string realizeKeys = "F/RB";

        [Header("Airborne after a shift (D-0571, his \"strong visual toast ... suddenly airborne\")")]
        [Tooltip("OFF SWITCH: the big AIRBORNE! card, its streaks and its slow motion.")]
        public bool airborneOn = true;
        [Tooltip("PLACEHOLDER words, his to rewrite.")] public string airborneTitle = "Airborne!";
        [Tooltip("Once something opens (the parachute, the plane, a line).")] public string airborneSaved = "Saved!";
        [Tooltip("While Jump is still held from the jump before.")] public string airborneAgain = "Let go, press again";
        [Tooltip("Under Saved, while the parachute or the plane is open: the stick steers it.")] public string airborneSteer = "Steer";
        [Tooltip("The least drop under a toy for it to show, own units (the toy is 1.8 tall and breaks after a fall of 12 to 14).")]
        public float airborneToyDrop = 5f;
        [Tooltip("The same under a kid, own units (1.8 tall; a kid never breaks: letters only).")]
        public float airborneKidDrop = 1.1f;
        [Range(0.1f, 1f), Tooltip("How slow the world goes, for a toy. 1 = no slow motion. Never online.")]
        public float airborneSlow = 0.3f;
        [Tooltip("...for this many seconds, then back to speed in a quarter of one.")]
        public float airborneSlowSeconds = 0.55f;
        [Tooltip("With the letters.")] public CourseSounds.Cue airborneSound;

        private static ShiftMomentsSettings _loaded;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Forget() => _loaded = null;

        /// <summary>Resources/ShiftMoments, or these defaults when there is no such asset. Loaded once and kept.</summary>
        public static ShiftMomentsSettings Load()
        {
            if (_loaded != null) return _loaded;
            _loaded = Resources.Load<ShiftMomentsSettings>(ResourceName);
            if (_loaded == null)
            {
                _loaded = CreateInstance<ShiftMomentsSettings>();
                _loaded.name = ResourceName + " (defaults)";
                _loaded.hideFlags = HideFlags.DontSave;
            }
            return _loaded;
        }

        /// <summary>The toy's speech style with <paramref name="wobble"/> wobbling.</summary>
        public static SayStyle Style(string wobble)
        {
            SayStyle s = SayStyle.Default;
            s.wobbleWord = wobble ?? "";
            return s;
        }
    }
}
