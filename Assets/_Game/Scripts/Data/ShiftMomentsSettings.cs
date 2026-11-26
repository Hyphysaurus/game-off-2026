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

        [Header("The first shift (his 26 Nov: \"a line for the first shift, immediately after, of astonishment and bewilderment\")")]
        [Tooltip("The first time this save shifts, the toy says First Shift Line as the shift lands. Off = nothing.")]
        public bool firstShiftOn = true;
        [Tooltip("PLACEHOLDER words. The first shift grows the toy into the kid.")]
        public string firstShiftLine = "Wh- WHOA. Why is everything so... small?";
        [Tooltip("This word in the line wobbles (empty = none).")]
        public string firstShiftWobble = "small";
        [Min(0f), Tooltip("Seconds after the shift lands before the line starts.")]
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
