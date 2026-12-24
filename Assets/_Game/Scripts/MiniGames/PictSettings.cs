using System;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Picture by numbers: the pictures, words and sounds (D-0507). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Picture By Numbers Settings")]
    public sealed class PictSettings : ScriptableObject
    {
        public const string ResourceName = "PictSettings";
        [Serializable] public struct Picture { public string name; [Tooltip("Eight rows of eight from the top, with / between them: # is painted.")] public string rows; public Color colour; }
        [Tooltip("The off switch: it only stands there.")] public bool on = true;
        public bool online;
        public string star = "picture-by-numbers";
        [Tooltip("The lander checks that each can be found by thinking alone.")]
        public Picture[] pictures =
        {
            new Picture { name = "A fish", rows = "......../..###..#/.#####.#/##.#####/########/.#####.#/..###..#/........", colour = new Color(0.96f, 0.5f, 0.16f) },
            new Picture { name = "A boat", rows = "...#..../...##.../...###../...####./...#..../########/.######./..####..", colour = new Color(0.15f, 0.45f, 0.85f) },
            new Picture { name = "A duck", rows = "..##..../.####.../##.##.../..##..../..##...#/..######/..#####./...##...", colour = new Color(0.95f, 0.76f, 0.1f) },
            new Picture { name = "A rabbit", rows = ".#..#.../.#..#.../.####.../##.##.../.#####../..#####./..######/..##.##.", colour = new Color(0.55f, 0.4f, 0.75f) },
        };
        public float fieldOfView = 40f;

        [Header("Words")]
        public string prompt = "Find the picture";
        public string title = "Picture {0} of {1}";
        public string keys = "The numbers say how many in a row are painted.  <color=#8FE3FF>WASD</color> or mouse  <color=#8FE3FF>E/Space/click</color> paint  <color=#8FE3FF>Q</color> cross out  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: stick, A, Y, B)</color>";
        [Tooltip("D-0554: shown on sitting down until the star is won. The first picture then has one row painted as an example.")] public string how = "A number is that many painted squares side by side, for its row or column. 3 1 is three, a gap, then one. The row marked 8 is done for you.";
        public string found = "{0}";
        public string nextKeys = "<color=#8FE3FF>E/Space</color> next picture  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: A, B)</color>";
        public string all = "All {0} pictures.";

        [Header("Sounds")]
        public CourseSounds.Cue paint = new CourseSounds.Cue(null, 0.5f, 0.05f);
        public CourseSounds.Cue cross = new CourseSounds.Cue(null, 0.4f);
        public CourseSounds.Cue picture = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue win = new CourseSounds.Cue(null, 0.7f);

        private static PictSettings _loaded;
        public static PictSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<PictSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<PictSettings>();
            return _loaded;
        }
    }
}
