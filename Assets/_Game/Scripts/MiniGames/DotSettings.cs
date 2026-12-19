using UnityEngine;

namespace ShiftJam
{
    /// <summary>Matchstick Boxes's numbers, words and sounds (D-0477). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Matchstick Boxes Settings")]
    public sealed class DotSettings : ScriptableObject
    {
        public const string ResourceName = "DotSettings";
        [Tooltip("The off switch: it only lies there.")] public bool on = true;
        public bool online;
        public string star = "match-boxes";
        public float thinks = 0.7f;
        [Range(0f, 1f), Tooltip("How often the computer lays a match without looking.")] public float careless = 0.3f;
        public float fieldOfView = 40f;

        [Header("Words")]
        public string prompt = "Play matchstick boxes";
        public string title = "You {0}   Computer {1}";
        public string keys = "<color=#8FE3FF>Move</color> choose  <color=#8FE3FF>E/Space</color> lay a match  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(mouse: click; pad: stick, A, B)</color>";
        public string waitKeys = "The computer lays.  <color=#8FE3FF>Esc</color> leave";
        public string againKeys = "<color=#8FE3FF>E/Space</color> again  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: A, B)</color>";
        public string how = "Close a box and it is yours, and you go again.";
        public string won = "You win, {0} boxes to {1}.";
        public string lost = "The computer wins, {1} boxes to {0}.";

        [Header("Sounds")]
        public CourseSounds.Cue lay = new CourseSounds.Cue(null, 0.5f, 0.08f);
        public CourseSounds.Cue box = new CourseSounds.Cue(null, 0.5f, 0.04f);
        public CourseSounds.Cue win = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue lose = new CourseSounds.Cue(null, 0.6f);

        private static DotSettings _loaded;
        public static DotSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<DotSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<DotSettings>();
            return _loaded;
        }
    }
}
