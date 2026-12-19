using UnityEngine;

namespace ShiftJam
{
    /// <summary>Who Is It's numbers, words and sounds (D-0487). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Who Is It Settings")]
    public sealed class WhoSettings : ScriptableObject
    {
        public const string ResourceName = "WhoSettings";
        [Tooltip("The off switch: it only stands there.")] public bool on = true;
        public bool online;
        public string star = "who-is-it";
        [Min(1), Tooltip("So many people have to be found in one game.")] public int people = 3;
        [Min(1), Tooltip("Turns for all of them together.")] public int turns = 15;
        [Min(1), Tooltip("A question takes one turn, a wrong person this many.")] public int wrongCosts = 2;
        public float fieldOfView = 42f;

        [Header("Words")]
        public string prompt = "Who is it?";
        public string title = "{0}";
        public string count = "Person {0} of {1}   Turns left: {2}";
        public string keys = "<color=#8FE3FF>Move</color> choose  <color=#8FE3FF>E/Space</color> ask, or name a person  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(mouse: click; pad: stick, A, B)</color>";
        public string againKeys = "<color=#8FE3FF>E/Space</color> again  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: A, B)</color>";
        public string how = "Someone is missing from the row. Ask about the things in front, then name the person.";
        public string[] questions = { "Is it a red one?", "Is it a blue one?", "Is it a yellow one?", "A hat?", "Glasses?", "A moustache?" };
        public string yes = "{0}  Yes.", no = "{0}  No.";
        public string person = "This one?";
        public string found = "That is the one";
        public string notIt = "Not that one";
        public string won = "All {0} found, with {1} turns left.";
        public string lost = "{0} of {1} found.";

        [Header("Sounds")]
        public CourseSounds.Cue ask = new CourseSounds.Cue(null, 0.5f);
        public CourseSounds.Cue wrong = new CourseSounds.Cue(null, 0.5f);
        public CourseSounds.Cue hit = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue win = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue lose = new CourseSounds.Cue(null, 0.6f);

        private static WhoSettings _loaded;
        public static WhoSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<WhoSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<WhoSettings>();
            return _loaded;
        }
    }
}
