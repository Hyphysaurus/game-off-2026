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
        [Tooltip("HIS words (26 Nov: \"did i just transform?!\"). Said as the first growth lands, before the gun snatch.")]
        public string firstShiftLine = "Did I just... transform?!";
        [Tooltip("This word in the line wobbles (empty = none).")]
        public string firstShiftWobble = "transform";
        [Tooltip("After the gun snatch (a monster takes the dart gun under the bed, GunSnatch) has finished and the view is back: HIS words (26 Nov). Empty = none.")]
        public string firstShiftLine2 = "Is this... my childhood bedroom? I must be dreaming...";
        [Tooltip("This word in the second line wobbles (empty = none).")]
        public string firstShiftWobble2 = "dreaming";
        [Tooltip("Straight after the second: his idea (it alludes back to the dream: a bad movie about monsters under the bed and portals, a nod to shrinking-kids films), Claude's PLACEHOLDER wording; it names no film. Empty = none.")]
        public string firstShiftLine3 = "Monsters under the bed... just like that movie I fell asleep to. Shrinking kids, portals...";
        [Tooltip("This word in the third line wobbles (empty = none).")]
        public string firstShiftWobble3 = "portals";
        [Min(0f), Tooltip("Seconds after the gun snatch ends (or after the first line, when no snatch plays) before the second line.")]
        public float afterSnatchGap = 0.8f;
        [Min(0f), Tooltip("Seconds between the second line starting and the third.")]
        public float firstShiftGap = 3.2f;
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

        [Header("The realization (his 26 Nov: \"a toast for when the player is able to realize they can shift back and forth\")")]
        [Tooltip("The first time a core or a gold star fills the shift charge (never a reset, a loaded save, a door or a pickup), the toy says Realize Line and the status panel's shift orb pulses with the Shift key beside it. Replaces the old first-refill tip. Off = nothing.")]
        public bool realizeOn = true;
        [Tooltip("PLACEHOLDER words.")]
        public string realizeLine = "Wait... I can feel it buzzing in me. Can I shift back and forth whenever I want?";
        [Tooltip("This word in the line wobbles (empty = none).")]
        public string realizeWobble = "whenever";
        [Min(0f), Tooltip("Seconds after the refill before the line starts. It also waits for a shift under way, the first shift's lines and the gun snatch to be over.")]
        public float realizeDelay = 1.2f;
        [Min(0f), Tooltip("Seconds it waits after another of the toy's lines here (the first shift's) so the two do not land together.")]
        public float realizeAfterLine = 4.5f;
        [Min(0f), Tooltip("Seconds the shift orb pulses with the key beside it, from the line's start.")]
        public float realizePulse = 5f;
        [Tooltip("The keys shown beside the orb while it pulses, as the HUD's prompts write them (\"F/RB\": the F key's glyph and the pad's RB). Empty = the orb pulses alone.")]
        public string realizeKeys = "F/RB";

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
