using UnityEngine;

namespace ShiftJam
{
    /// <summary>The scales' numbers, words and sounds (D-0495). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Odd Ball Settings")]
    public sealed class WeighSettings : ScriptableObject
    {
        public const string ResourceName = "WeighSettings";
        [Tooltip("The off switch: they only stand there.")] public bool on = true;
        public bool online;
        public string star = "odd-ball";
        [Min(1), Tooltip("Sets of nine balls, all of them right for the star.")] public int sets = 3;
        [Min(1)] public int weighings = 2;
        public float tells = 2f;
        public float fieldOfView = 42f;

        [Header("Words")]
        public string prompt = "Find the odd ball";
        public string heavier = "Set {0} of {1}: one ball is heavier.  {2}";
        public string lighter = "Set {0} of {1}: one ball is lighter.  {2}";
        [Tooltip("{0} the left side's balls, {1} the right side's.")] public string leftDown = "[{0} down, {1} up] ";
        public string rightDown = "[{0} up, {1} down] ";
        public string level = "[{0} level {1}] ";
        public string weighKeys = "<color=#8FE3FF>A/D</color> ball  <color=#8FE3FF>E/Space</color> left, right, off  <color=#8FE3FF>Q</color> weigh  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: stick, A, Y, B)</color>";
        public string pointKeys = "<color=#8FE3FF>A/D</color> ball  <color=#8FE3FF>E/Space</color> this one is the odd ball  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: stick, A, B)</color>";
        public string againKeys = "<color=#8FE3FF>E/Space</color> again  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: A, B)</color>";
        public string right = "Number {0} it was";
        public string wrong = "It was number {0}";
        public string won = "All {0} odd balls found.";
        public string lost = "{0} of {1} found. All of them win a star.";

        [Header("Sounds")]
        public CourseSounds.Cue put = new CourseSounds.Cue(null, 0.5f, 0.05f);
        public CourseSounds.Cue weigh = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue good = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue bad = new CourseSounds.Cue(null, 0.5f);
        public CourseSounds.Cue win = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue lose = new CourseSounds.Cue(null, 0.6f);

        private static WeighSettings _loaded;
        public static WeighSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<WeighSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<WeighSettings>();
            return _loaded;
        }
    }
}
