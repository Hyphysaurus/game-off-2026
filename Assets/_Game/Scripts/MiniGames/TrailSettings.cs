using UnityEngine;

namespace ShiftJam
{
    /// <summary>Memory Path's numbers, words and sounds (D-0482). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Memory Path Settings")]
    public sealed class TrailSettings : ScriptableObject
    {
        public const string ResourceName = "TrailSettings";
        [Tooltip("The off switch: it only lies there.")] public bool on = true;
        public bool online;
        public string star = "memory-path";
        [Min(1), Tooltip("Wrong steps allowed in one game.")] public int lives = 3;
        [Tooltip("How long the path is shown, round by round.")] public float[] shown = { 4f, 3.5f, 3f };
        [Min(9), Tooltip("No path has more tiles than this.")] public int longest = 14;
        [Range(0.2f, 0.5f), Tooltip("Only this near a tile's middle (in tiles) is on it, so that cutting a corner does not count.")] public float inner = 0.34f;

        [Header("Words")]
        public string prompt = "Walk the hidden path";
        public string title = "Path {0} of {1}   Lives: {2}";
        public string look = "Remember the gold tiles. Start at the green one.";
        public string go = "Now cross. Only the tiles that were gold.";
        public string off = "Wrong tile. Step off and look again.";
        public string turn = "Across. The next one leads back.";
        public string won = "All {0} paths, with {1} lives left.";
        public string lost = "No lives left, on path {0} of {1}.";

        [Header("Sounds")]
        public CourseSounds.Cue step = new CourseSounds.Cue(null, 0.5f, 0.04f);
        public CourseSounds.Cue wrong = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue across = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue win = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue lose = new CourseSounds.Cue(null, 0.6f);

        private static TrailSettings _loaded;
        public static TrailSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<TrailSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<TrailSettings>();
            return _loaded;
        }
    }
}
