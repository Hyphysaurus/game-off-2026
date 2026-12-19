using UnityEngine;

namespace ShiftJam
{
    /// <summary>The block shower's numbers, words and sounds (D-0503). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Block Shower Settings")]
    public sealed class HailSettings : ScriptableObject
    {
        public const string ResourceName = "HailSettings";
        [Tooltip("The off switch: it only lies there.")] public bool on = true;
        public bool online;
        public string star = "block-shower";
        [Min(1)] public int lives = 3;
        public float starSeconds = 40f;
        [Tooltip("Seconds between two blocks, at the start and at the star's time.")] public Vector2 every = new Vector2(0.75f, 0.2f);
        [Tooltip("How long a shadow shows before its block lands.")] public Vector2 warns = new Vector2(1.3f, 0.95f);
        [Range(0f, 1f), Tooltip("How many fall where the toy is heading; the rest anywhere.")] public float aimed = 0.65f;
        [Tooltip("This near to the middle of a block is hit.")] public float wide = 1.25f;

        [Header("Words")]
        public string prompt = "Into the block shower";
        public string title = "Lives: {0}";
        public string keys = "Keep off the shadows, stay on the mat. {0} seconds win a star.";
        public string hit = "Hit";
        public string off = "Stay on the mat";
        public string won = "{0} seconds, with {1} lives left.";
        public string lost = "{0} seconds. {1} win a star.";

        [Header("Sounds")]
        public CourseSounds.Cue start = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue land = new CourseSounds.Cue(null, 0.4f, 0.08f);
        public CourseSounds.Cue bump = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue win = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue lose = new CourseSounds.Cue(null, 0.6f);

        private static HailSettings _loaded;
        public static HailSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<HailSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<HailSettings>();
            return _loaded;
        }
    }
}
