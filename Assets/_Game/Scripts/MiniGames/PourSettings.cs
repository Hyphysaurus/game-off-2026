using UnityEngine;

namespace ShiftJam
{
    /// <summary>The ring sorting boards, words and sounds (D-0519). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Ring Sorting Settings")]
    public sealed class PourSettings : ScriptableObject
    {
        public const string ResourceName = "PourSettings";
        [Tooltip("The off switch: it only stands there.")] public bool on = true;
        public bool online;
        public string star = "ring-sorting";
        [Tooltip("How many colours each board has, 2 to 5. Two pegs more than that stand on it.")] public int[] boards = { 3, 4, 5 };
        public float fieldOfView = 38f;

        [Header("Words")]
        public string prompt = "Sort the rings";
        public string how = "Put each colour on a peg of its own. A ring goes on an empty peg or on its own colour.";
        public string title = "Board {0} of {1}   Moves: {2}";
        public string stuck = "Nothing moves any more";
        public string keys = "<color=#8FE3FF>A D</color> or mouse  <color=#8FE3FF>E/Space/click</color> take, put  <color=#8FE3FF>Q</color> from the start  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: stick, A, Y, B)</color>";
        public string nextKeys = "<color=#8FE3FF>E/Space</color> next board  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: A, B)</color>";
        public string all = "All {0} boards.";

        [Header("Sounds")]
        public CourseSounds.Cue take = new CourseSounds.Cue(null, 0.4f, 0.05f);
        public CourseSounds.Cue put = new CourseSounds.Cue(null, 0.5f, 0.06f);
        public CourseSounds.Cue refused = new CourseSounds.Cue(null, 0.4f);
        public CourseSounds.Cue board = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue win = new CourseSounds.Cue(null, 0.7f);

        private static PourSettings _loaded;
        public static PourSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<PourSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<PourSettings>();
            return _loaded;
        }
    }
}
