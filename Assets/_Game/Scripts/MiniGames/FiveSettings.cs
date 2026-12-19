using UnityEngine;

namespace ShiftJam
{
    /// <summary>The five dice game's numbers, words and sounds (D-0511). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Five Dice Settings")]
    public sealed class FiveSettings : ScriptableObject
    {
        public const string ResourceName = "FiveSettings";
        [Tooltip("The off switch: it only stands there.")] public bool on = true;
        public bool online;
        public string star = "five-dice";
        public int starPoints = 130;
        public float rollSeconds = 0.55f;
        public float fieldOfView = 40f;
        [Tooltip("The eight rows of the sheet, in the order of FiveRun.Row.")] public string[] rows = { "Fours", "Fives", "Sixes", "Three alike", "Full house", "Four in a row", "Five in a row", "Five alike" };
        [Tooltip("What a full house, four in a row, five in a row and five alike are worth.")] public int[] fixedPoints = { 25, 30, 40, 50 };

        [Header("Words")]
        public string prompt = "Play five dice";
        public string how = "Keep the dice you want, roll the rest twice more, then write the points into one free row.";
        public string title = "Points: {0}   Rolls left: {1}";
        public string roll = "Roll";
        public string keys = "<color=#8FE3FF>WASD</color> or mouse  <color=#8FE3FF>E/Space/click</color> keep a die, roll, or write into a row  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: stick, A, B)</color>";
        public string againKeys = "<color=#8FE3FF>E/Space</color> again  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: A, B)</color>";
        public string won = "{0} points.";
        public string lost = "{0} points. {1} win a star.";

        [Header("Sounds")]
        public CourseSounds.Cue dice = new CourseSounds.Cue(null, 0.6f, 0.05f);
        public CourseSounds.Cue keep = new CourseSounds.Cue(null, 0.4f);
        public CourseSounds.Cue write = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue refused = new CourseSounds.Cue(null, 0.4f);
        public CourseSounds.Cue win = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue lose = new CourseSounds.Cue(null, 0.6f);

        private static FiveSettings _loaded;
        public static FiveSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<FiveSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<FiveSettings>();
            return _loaded;
        }
    }
}
