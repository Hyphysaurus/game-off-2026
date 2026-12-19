using UnityEngine;

namespace ShiftJam
{
    /// <summary>The sliding walls' numbers, words and sounds (D-0518). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Sliding Walls Settings")]
    public sealed class WallSettings : ScriptableObject
    {
        public const string ResourceName = "WallSettings";
        [Tooltip("The off switch: it only stands there.")] public bool on = true;
        public bool online;
        public string star = "sliding-walls";
        public int walls = 16;
        public int lives = 3;
        [Tooltip("World units a second, the first wall and the last.")] public Vector2 speed = new Vector2(8f, 17f);
        [Tooltip("World units from one wall to the next.")] public float apart = 14f;
        [Tooltip("From this wall on there are low ones to jump over, and from that one on windows to jump through.")] public int lowFrom = 3, windowFrom = 8;
        [Tooltip("How wide a gap is, and how high the edge of a low wall or a window.")] public float gap = 2f, edge = 0.9f;
        public float shove = 14f;

        [Header("Words")]
        public string prompt = "Face the walls";
        public string title = "Walls: {0} of {1}   Lives: {2}";
        public string keys = "Stand where the gap comes, jump over the low ones";
        public string won = "Through all {0} walls.";
        public string lost = "{0} of {1} walls.";

        [Header("Sounds")]
        public CourseSounds.Cue start = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue through = new CourseSounds.Cue(null, 0.5f, 0.05f);
        public CourseSounds.Cue hit = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue win = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue lose = new CourseSounds.Cue(null, 0.6f);

        private static WallSettings _loaded;
        public static WallSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<WallSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<WallSettings>();
            return _loaded;
        }
    }
}
