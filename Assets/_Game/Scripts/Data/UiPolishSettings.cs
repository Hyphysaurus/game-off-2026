using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The numbers and words of the 30 Nov UI polish (D-0298..D-0301): the end card's pixel look and its words, the paper
    /// plane's prompt, and the ammo read-out by the aim. Lives at Resources/UiPolish (Shift Jam > UI > Make UI Polish
    /// Settings makes it; the lander does too); without the asset the code's defaults below are used. The coins' look
    /// (D-0302) is on CollectibleSettings with the rest of the coin.
    /// All positions and sizes are canvas pixels on a 1080-high screen (every HUD is scaled by the screen's height).
    /// </summary>
    [CreateAssetMenu(menuName = "Shift Jam/UI Polish Settings", fileName = "UiPolish")]
    public sealed class UiPolishSettings : ScriptableObject
    {
        public const string ResourcePath = "UiPolish";

        [Header("The end card (D-0298; the pixel look only)")]
        [Tooltip("The card's big line. Placeholder words: rewrite them.")]
        public string endTitle = "Home again.";
        [Tooltip("The two choices, in the key prompt's form: a key, two spaces, its words; three or more spaces between the two. \"R / A\" shows the R glyph and an A key cap.")]
        public string endChoices = "R / A  play again    P / Y  the Workshop";
        [Tooltip("The title's letter size (a whole multiple of 8 keeps the pixel font sharp). A title too wide for the screen is shrunk to fit.")]
        public int endTitleSize = 64;
        [Tooltip("Up from the screen's middle: the title, the gold star line and the choices. His title drawing sits over them (its bottom edge is at 160).")]
        public float endTitleY = 80f, endStarsY = -8f, endChoicesY = -96f;
        [Min(0.01f), Tooltip("Seconds the title takes to pop in.")]
        public float endPopSeconds = 0.35f;
        [Min(0f), Tooltip("How much bigger the title starts as it pops in (0.3 = 30% bigger).")]
        public float endPopSwell = 0.3f;
        [Min(0f), Tooltip("Seconds after the card comes up before the stars start counting.")]
        public float starsDelay = 0.6f;
        [Min(0.02f), Tooltip("Seconds between two stars as they count up (a tick each).")]
        public float starsStep = 0.14f;
        [Min(0f), Tooltip("How much bigger the star badge jumps on each tick.")]
        public float starsBump = 0.35f;
        [Min(0f), Tooltip("Seconds after the count finishes before the choices fade in.")]
        public float choicesAfter = 0.35f;

        [Header("The paper plane's prompt (D-0299; the pixel look only)")]
        [Tooltip("Beside the jump key while the plane can be opened.")]
        public string planeWords = "Paper plane";
        [Tooltip("The same while the toy has no plane yet: its parachute (D-0571).")]
        public string chuteWords = "Parachute";
        [Tooltip("Beside the jump key while it is still held from the jump (let go first).")]
        public string planeHeldWords = "Let go, press again";
        [Tooltip("How high its bottom edge sits over the screen's bottom (the key prompt footer is under it).")]
        public float planeBottom = 120f;
        [Min(0f), Tooltip("How much it breathes while it shows (0.04 = 4% bigger at the top of a breath). 0 = still.")]
        public float planeBreath = 0.04f;

        [Header("The ammo by the aim (D-0301)")]
        [Tooltip("Off: no read-out by the aim (the corner box stays).")]
        public bool aimAmmo = true;
        [Tooltip("Where the magazine column sits from the aim point (the crosshair, or the side view's reticle): right and up.")]
        public Vector2 aimOffset = new Vector2(34f, 0f);
        [Tooltip("One round's pip: width and height.")]
        public Vector2 pipSize = new Vector2(10f, 4f);
        [Min(0f), Tooltip("The gap between two pips.")]
        public float pipGap = 2f;
        [Min(1), Tooltip("A magazine bigger than this shows as one bar that empties instead of a pip per round.")]
        public int mostPips = 16;
        [Tooltip("The bar's size for a big magazine: width and height.")]
        public Vector2 barSize = new Vector2(6f, 48f);
        [Range(0f, 1f), Tooltip("How see-through it is while the gun hangs at the side (not aimed): 0 hidden, 1 solid.")]
        public float idleAlpha = 0.35f;
        [Min(0f), Tooltip("Seconds it stays solid after a shot or a reload before it fades back to the idle look.")]
        public float awakeSeconds = 1.2f;
        [Min(0.1f), Tooltip("Blinks a second while the magazine is low or empty.")]
        public float lowBlink = 4f;
        [Tooltip("The words under the column while the gun is empty and there are rounds in reserve (the reload key's hint). Empty = none.")]
        public string emptyHint = "R";

        [Header("The ammo box in the corner (D-0301; the pixel look)")]
        [Tooltip("Smaller and quieter: a narrower panel, the count in big letters (not huge), the name line kept.")]
        public bool compactCorner = true;
        [Min(160f), Tooltip("The compact panel's width.")]
        public float cornerWidth = 260f;

        private static UiPolishSettings _loaded;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Forget() => _loaded = null;

        /// <summary>The asset, or a copy with the defaults when there is none.</summary>
        public static UiPolishSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<UiPolishSettings>(ResourcePath);
            if (_loaded == null) { _loaded = CreateInstance<UiPolishSettings>(); _loaded.hideFlags = HideFlags.HideAndDontSave; }
            return _loaded;
        }
    }
}
