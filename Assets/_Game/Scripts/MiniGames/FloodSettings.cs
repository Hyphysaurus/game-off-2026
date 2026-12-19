using UnityEngine;

namespace ShiftJam
{
    /// <summary>The colour flood's boards, words and sounds (D-0515). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Colour Flood Settings")]
    public sealed class FloodSettings : ScriptableObject
    {
        public const string ResourceName = "FloodSettings";
        [Tooltip("The off switch: it only stands there.")] public bool on = true;
        public bool online;
        public string star = "colour-flood";
        [Tooltip("One board for each number: so many turns more than the board's own plan needs.")] public int[] spare = { 3, 2, 1 };
        public float fieldOfView = 40f;

        [Header("Words")]
        public string prompt = "Flood the board";
        public string how = "Your patch starts in the near left corner. Pick a colour and the patch takes it, with all that touches it.";
        public string title = "Board {0} of {1}   Turns left: {2}";
        public string keys = "Make the board one colour.  <color=#8FE3FF>A D</color> or mouse  <color=#8FE3FF>E/Space/click</color> pick  <color=#8FE3FF>Q</color> from the start  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: stick, A, Y, B)</color>";
        public string nextKeys = "<color=#8FE3FF>E/Space</color> next board  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: A, B)</color>";
        public string againKeys = "<color=#8FE3FF>E/Space</color> the same board again  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: A, B)</color>";
        public string lost = "No turns left";
        public string all = "All {0} boards.";

        [Header("Sounds")]
        public CourseSounds.Cue pick = new CourseSounds.Cue(null, 0.5f, 0.06f);
        public CourseSounds.Cue board = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue win = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue lose = new CourseSounds.Cue(null, 0.6f);

        private static FloodSettings _loaded;
        public static FloodSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<FloodSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<FloodSettings>();
            return _loaded;
        }
    }
}
