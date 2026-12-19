using UnityEngine;

namespace ShiftJam
{
    /// <summary>The box pushing's boards, words and sounds (D-0460). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Box Pushing Settings")]
    public sealed class PushSettings : ScriptableObject
    {
        public const string ResourceName = "PushSettings";
        [Tooltip("The off switch: the boxes only stand there.")] public bool on = true;
        public bool online;
        public string star = "box-pushing";
        [TextArea(7, 9), Tooltip("# wall, $ box, . mark, * box on a mark, _ the way in (no box goes there). The walls are the same on every board.")]
        public string[] boards =
        {
            "#######\n#     #\n#   ###\n###.$ #\n# $  .#\n#     #\n###_###",
            "#######\n#    .#\n# $ ###\n###   #\n#   $ #\n#.    #\n###_###",
            "#######\n#    .#\n#   ###\n###$  #\n# $ $ #\n#..   #\n###_###",
        };
        [Tooltip("Seconds a box takes to the next square.")] public float slide = 0.2f;

        [Header("Words")]
        public string prompt = "Push the boxes";
        public string push = "Push";
        public string again = "Start this board over";
        public string title = "Board {0} of {1}   On the marks: {2} of {3}   Pushes: {4}";
        public string keys = "Push every box onto a mark. The way in starts the board over.  <color=#8FE3FF>Walk away</color> to stop";
        public string cleared = "Board done.";
        public string aside = "Step aside, the next boxes come there.";
        public string all = "All {0} boards done.";

        [Header("Sounds")]
        public CourseSounds.Cue shove = new CourseSounds.Cue(null, 0.6f, 0.06f);
        public CourseSounds.Cue mark = new CourseSounds.Cue(null, 0.5f);
        public CourseSounds.Cue win = new CourseSounds.Cue(null, 0.7f);

        private static PushSettings _loaded;
        public static PushSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<PushSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<PushSettings>();
            return _loaded;
        }
    }
}
