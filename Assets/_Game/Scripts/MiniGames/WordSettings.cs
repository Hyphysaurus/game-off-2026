using UnityEngine;

namespace ShiftJam
{
    /// <summary>Guess the word's words, numbers and sounds (D-0499). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Guess The Word Settings")]
    public sealed class WordSettings : ScriptableObject
    {
        public const string ResourceName = "WordSettings";
        [Tooltip("The off switch: it only stands there.")] public bool on = true;
        public bool online;
        public string star = "guess-the-word";
        [Min(1), Tooltip("So many words in a row win the star.")] public int inARow = 3;
        [Range(1, 7), Tooltip("Wrong letters a word allows.")] public int wrongs = 7;
        [Tooltip("Things in the house: capitals A to Z, at most nine letters.")]
        public string[] words =
        {
            "CASTLE", "TEDDY", "ROBOT", "MARBLE", "PIANO", "DOMINO", "TRAIN", "CHESS", "BALLOON", "PUZZLE", "PILLOW", "BLANKET", "CUSHION", "LAMP", "CARPET", "CUPBOARD", "BOOKCASE", "PENCIL", "CRAYON", "SCISSORS",
            "BASKET", "BUCKET", "KETTLE", "TEAPOT", "FRIDGE", "TOASTER", "SAUCER", "SPOON", "TABLE", "STOOL", "WINDOW", "CURTAIN", "STAIRS", "HALLWAY", "KITCHEN", "BEDROOM", "PLAYROOM", "GARDEN", "FLOWER", "MUSHROOM",
            "FENCE", "POND", "SWING", "SLIDE", "KITE", "WAGON", "ROCKET", "DRAGON", "PIRATE", "SOLDIER", "TANK", "DICE", "BLOCKS", "PINWHEEL", "NOTEBOOK", "ENVELOPE", "CALENDAR", "CLOCK", "MIRROR", "PAINTING"
        };
        public float tells = 2f;
        public float fieldOfView = 44f;

        [Header("Words")]
        public string prompt = "Guess the word";
        public string title = "Word {0} of {1}   Wrong letters left: {2}";
        public string keys = "Something in this house.  <color=#8FE3FF>WASD</color> letter  <color=#8FE3FF>E/Space</color> choose  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: stick, A, B)</color>";
        public string againKeys = "<color=#8FE3FF>E/Space</color> again  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: A, B)</color>";
        public string right = "That is the word";
        public string won = "All {0} words guessed.";
        public string lost = "It was {0}. {1} words guessed.";

        [Header("Sounds")]
        public CourseSounds.Cue good = new CourseSounds.Cue(null, 0.6f, 0.03f);
        public CourseSounds.Cue bad = new CourseSounds.Cue(null, 0.5f, 0.05f);
        public CourseSounds.Cue done = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue win = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue lose = new CourseSounds.Cue(null, 0.6f);

        private static WordSettings _loaded;
        public static WordSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<WordSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<WordSettings>();
            return _loaded;
        }
    }
}
