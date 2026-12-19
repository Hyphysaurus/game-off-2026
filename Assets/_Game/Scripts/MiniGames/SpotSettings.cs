using UnityEngine;

namespace ShiftJam
{
    /// <summary>The spot-the-difference trays, words and sounds (D-0523). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Spot The Difference Settings")]
    public sealed class SpotSettings : ScriptableObject
    {
        public const string ResourceName = "SpotSettings";
        [Tooltip("The off switch: it only stands there.")] public bool on = true;
        public bool online;
        public string star = "spot-the-difference";
        [Tooltip("How many places differ, one number for each round.")] public int[] rounds = { 1, 2, 2, 3, 3 };
        public float seconds = 50f, wrongCosts = 4f;
        public float fieldOfView = 42f;

        [Header("Words")]
        public string prompt = "Spot the difference";
        public string title = "Round {0} of {1}   Still to find: {2}";
        public string keys = "Choose on the right tray what is not as on the left.  <color=#8FE3FF>WASD</color> or mouse  <color=#8FE3FF>E/Space/click</color> choose  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: stick, A, B)</color>";
        public string againKeys = "<color=#8FE3FF>E/Space</color> again  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: A, B)</color>";
        public string won = "All {0} rounds, with {1} seconds left.";
        public string lost = "{0} of {1} rounds.";

        [Header("Sounds")]
        public CourseSounds.Cue found = new CourseSounds.Cue(null, 0.5f, 0.05f);
        public CourseSounds.Cue wrong = new CourseSounds.Cue(null, 0.5f);
        public CourseSounds.Cue round = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue win = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue lose = new CourseSounds.Cue(null, 0.6f);

        private static SpotSettings _loaded;
        public static SpotSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<SpotSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<SpotSettings>();
            return _loaded;
        }
    }
}
