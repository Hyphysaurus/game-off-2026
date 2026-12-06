using TMPro;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// D-0406 (his "i love the 3D modular IN GAME lettering.. but thats taxing on the builds", then "pixel crisp, straight"):
    /// the 3D block letters as a picture font. Shift Jam > UI > Bake Block Letters draws each letter of Bungee (the font the
    /// in-house 3D stamp lettering uses) once, as pixel art: the face, a lighter top edge, an extrusion down and to the right
    /// in two shades, a one-pixel ink outline. One small Point-sampled atlas, a TextMesh Pro font that keeps its colours
    /// (Shaders/TMP_BlockLetters): no 3D objects, no physics, no big pack font at run time.
    /// Drawn at whole multiples only: at <see cref="SizeFor"/>(4) one letter pixel is 4 screen pixels at 1080 high (the
    /// pixel frames' own line), at (2) it is 2. Text Animator's effects work on it as on any font.
    /// Where it shows: the pixel big card (Big Card On) and the gold star toast (StarGot > Star Toast On).
    /// Resources/BlockLetters (this) is made by the bake; colours and depth here, then bake again.
    /// </summary>
    public sealed class BlockLetters : ScriptableObject
    {
        public const string ResourcePath = "BlockLetters";
        /// <summary>The font asset's name in Resources/HUD (the bake writes it).</summary>
        public const string FontName = "Bungee Blocks";

        [Header("Where they show (D-0406)")]
        [Tooltip("The pixel big card (Flat Zone, zone cleared, all found, objectives) spells its words in block letters. Off: the pixel font as before.")]
        public bool bigCardOn = true;

        [Header("The bake: change these, then Shift Jam > UI > Bake Block Letters")]
        [Tooltip("Made by the bake. Empty until it has run: everything falls back to the pixel font.")]
        public TMP_FontAsset font;
        [Range(10, 48), Tooltip("The letters' size in their own pixels (the font is drawn at this size, hinted, hard pixels).")]
        public int letterPixels = 24;
        [Range(0, 8), Tooltip("How deep the block goes, in letter pixels: down and to the right.")]
        public int depth = 4;
        [Range(0, 6), Tooltip("Extra room after each letter, in letter pixels (the extrusion is already allowed for).")]
        public int gap = 1;
        [Tooltip("The face of each letter.")] public Color face = new Color32(0xFF, 0xF0, 0xFC, 0xFF);
        [Tooltip("The face's top edge (one pixel under each top), the light catching it.")] public Color top = new Color32(0xCF, 0xC3, 0xF2, 0xFF);
        [Tooltip("The extrusion nearest the face.")] public Color sideNear = new Color32(0xB2, 0x4D, 0xFF, 0xFF);
        [Tooltip("The extrusion further back.")] public Color sideFar = new Color32(0x49, 0x23, 0x93, 0xFF);
        [Tooltip("The outline round each whole block.")] public Color ink = new Color32(0x0A, 0x08, 0x12, 0xFF);

        private static BlockLetters _loaded;
        private static bool _looked;

        /// <summary>Resources/BlockLetters, or null (not baked yet).</summary>
        public static BlockLetters Get()
        {
            if (!_looked) { _loaded = Resources.Load<BlockLetters>(ResourcePath); _looked = true; }
            return _loaded;
        }

        /// <summary>The baked font, or null.</summary>
        public static TMP_FontAsset Font { get { BlockLetters b = Get(); return b != null ? b.font : null; } }

        /// <summary>The big card uses them: baked, and Big Card On.</summary>
        public static bool ForBigCard { get { BlockLetters b = Get(); return b != null && b.bigCardOn && b.font != null; } }

        /// <summary>The font size at which one letter pixel is <paramref name="screenPixels"/> canvas pixels.</summary>
        public static float SizeFor(int screenPixels)
        {
            TMP_FontAsset f = Font;
            return f != null ? f.faceInfo.pointSize * Mathf.Max(1, screenPixels) : 24f * screenPixels;
        }

        /// <summary>Block-letter words on <paramref name="rt"/> at <paramref name="screenPixels"/> canvas pixels to a
        /// letter pixel, white (the atlas's own colours show), one line. Null when not baked.</summary>
        public static TextMeshProUGUI Text(RectTransform rt, int screenPixels, TextAlignmentOptions align)
        {
            TMP_FontAsset f = Font;
            if (f == null || rt == null) return null;
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.font = f;
            t.fontSize = SizeFor(screenPixels);
            t.fontStyle = FontStyles.Normal;
            t.color = Color.white;
            t.alignment = align;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.overflowMode = TextOverflowModes.Overflow;
            t.characterSpacing = 0f;
            t.raycastTarget = false;
            return t;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { _loaded = null; _looked = false; }
    }
}
