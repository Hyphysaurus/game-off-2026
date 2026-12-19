using UnityEngine;

namespace ShiftJam
{
    /// <summary>The ice slide's boards, words and sounds (D-0504). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Ice Slide Settings")]
    public sealed class IceSettings : ScriptableObject
    {
        public const string ResourceName = "IceSettings";
        [Tooltip("The off switch: it only stands there.")] public bool on = true;
        public bool online;
        public string star = "ice-slide";
        [Tooltip("Rows from the far one to the near one, with / between them: # a block, P the start, G the hole, . ice. Every row equally long; nine by nine fits the board.")]
        public string[] boards =
        {
            "..#....../#.#....#./.....#.#./........./..P..#.../.#...#..G/#.#....../......#../#........",
            "........./#..P#..../.#......./........./.#......#/......G../#.#...#../..###..../.......#.",
            "........./........./P......../....#.#../#....#.../...#.#.../.....#.#./..G.#..../..#......",
            ".#.#..#G./....#.#../........./........./P.....#../..#.###../..#....../##......./......#.#",
            "...##..../....#.#../...P#..#./...#.#.../..##..G../#..#...../....#..../.#.....#./.........",
        };
        [Tooltip("Squares a second.")] public float pace = 16f;
        public float fieldOfView = 40f;

        [Header("Words")]
        public string prompt = "Slide to the hole";
        public string title = "Board {0} of {1}   Slides: {2}";
        public string keys = "It slides until something stops it.  <color=#8FE3FF>WASD</color> or click a side  <color=#8FE3FF>Q</color> from the start  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: stick, Y, B)</color>";
        public string cleared = "In, with {0} slides";
        public string all = "All {0} boards.";

        [Header("Sounds")]
        public CourseSounds.Cue slide = new CourseSounds.Cue(null, 0.5f, 0.05f);
        public CourseSounds.Cue again = new CourseSounds.Cue(null, 0.5f);
        public CourseSounds.Cue board = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue win = new CourseSounds.Cue(null, 0.7f);

        private static IceSettings _loaded;
        public static IceSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<IceSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<IceSettings>();
            return _loaded;
        }
    }
}
