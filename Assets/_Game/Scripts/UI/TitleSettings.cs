using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The game's displayed name and which title lettering the menu wears (D-0264): SHIFTBOX (the default) or the old
    /// SHIFT. Read from Resources/TitleSettings. The words in code that show the game's name (the title menu's fallback
    /// text, the Greybox start card) ask <see cref="GameName"/>; the art (the TitleMenuArt prefab, the menu model's solid
    /// letters) is baked by Shift Jam > Title > Land SHIFTBOX Title (D-0264) and set back by Back to the SHIFT Title:
    /// each menu item writes Word here and rebakes, so the old title is one switch away. Changing Word by hand changes the
    /// words at once, but the art only after one of those two runs.
    /// Only the game's NAME lives here: the mechanic's words (the SHIFT label by the orbs, the Shift key, the flat zone's
    /// S-H-I-F-T letters, the gear label) stay as they are.
    /// </summary>
    [CreateAssetMenu(menuName = "Shift Jam/Title Settings", fileName = "TitleSettings")]
    public sealed class TitleSettings : ScriptableObject
    {
        public const string ResourcePath = "TitleSettings";

        /// <summary>The two titles.</summary>
        public enum Word { ShiftBox, Shift }

        /// <summary>Without the asset the game is SHIFTBOX.</summary>
        public const Word DefaultWord = Word.ShiftBox;

        [SerializeField, Tooltip("The game's name and title lettering. Run Shift Jam > Title > Land SHIFTBOX Title (D-0264) or Back to the SHIFT Title to rebake the art; the words follow at once.")]
        private Word word = DefaultWord;

        private static TitleSettings _loaded;
        private static bool _looked;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { _loaded = null; _looked = false; }

        /// <summary>Resources/TitleSettings, or null (the defaults then hold).</summary>
        public static TitleSettings Get()
        {
            if (!_looked || _loaded == null) { _loaded = Resources.Load<TitleSettings>(ResourcePath); _looked = true; }
            return _loaded;
        }

        /// <summary>The title in use: the asset's, or SHIFTBOX without it.</summary>
        public static Word Chosen { get { TitleSettings s = Get(); return s != null ? s.word : DefaultWord; } }

        /// <summary>The game's name as it is shown: "SHIFTBOX" or "SHIFT".</summary>
        public static string GameName => NameOf(Chosen);

        /// <summary>A title's name as it is shown.</summary>
        public static string NameOf(Word w) => w == Word.Shift ? "SHIFT" : "SHIFTBOX";
    }
}
