using UnityEngine;

namespace ShiftJam
{
    /// <summary>The light and mirrors boards, words and sounds (D-0510). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Light And Mirrors Settings")]
    public sealed class BeamSettings : ScriptableObject
    {
        public const string ResourceName = "BeamSettings";
        [Tooltip("The off switch: it only stands there.")] public bool on = true;
        public bool online;
        public string star = "light-and-mirrors";
        [Tooltip("The row the light comes in by (0 is the far one), a colon, then seven rows of seven from the far one to the near one with / between them: 1 a mirror like a slash, 2 one the other way, # a block, o a crystal, . nothing.")]
        public string[] boards =
        {
            "6:1....../2o.o.1./...1..#/......./......./.#.1.../2....#.",
            "2:.21o.o1/......./.1...../....#../..o..../112.#.#/.1.....",
            "3:...1#../1....../......2/1...1o1/.#..2.o/1..o..2/.....#1",
            "4:2o1..../.21o.oo/1.2..#./..#1.../.1#..2./....1../2......",
            "3:oo1..../1..2.11/1.o..o./..22.1#/#....../..12.../...2..#",
        };
        public float fieldOfView = 40f;

        [Header("Words")]
        public string prompt = "Turn the mirrors";
        public string title = "Board {0} of {1}   Crystals: {2} of {3}   Turns: {4}";
        public string keys = "Send the light through every crystal.  <color=#8FE3FF>WASD</color> or mouse  <color=#8FE3FF>E/Space/click</color> turn a mirror  <color=#8FE3FF>Q</color> from the start  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: stick, A, Y, B)</color>";
        public string nextKeys = "<color=#8FE3FF>E/Space</color> next board  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: A, B)</color>";
        public string all = "All {0} boards.";

        [Header("Sounds")]
        public CourseSounds.Cue turn = new CourseSounds.Cue(null, 0.5f, 0.05f);
        public CourseSounds.Cue lit = new CourseSounds.Cue(null, 0.5f);
        public CourseSounds.Cue board = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue win = new CourseSounds.Cue(null, 0.7f);

        private static BeamSettings _loaded;
        public static BeamSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<BeamSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<BeamSettings>();
            return _loaded;
        }
    }
}
