using UnityEngine;

namespace ShiftJam
{
    /// <summary>The bull ring's numbers, words and sounds (D-0490). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Bull Ring Settings")]
    public sealed class BullSettings : ScriptableObject
    {
        public const string ResourceName = "BullSettings";
        [Tooltip("The off switch: it only stands there.")] public bool on = true;
        public bool online;
        public string star = "bull-ring";
        [Min(1)] public int charges = 10, lives = 3;

        [Header("World units, seconds. First charge and last one.")]
        [Tooltip("How long it takes aim.")] public Vector2 aims = new Vector2(1.2f, 0.6f);
        public Vector2 speed = new Vector2(15f, 23f);
        [Tooltip("How sharply it turns after the toy while it runs (degrees a second).")] public float turns = 56f;
        public float dizzy = 1.1f, wide = 1.15f;

        [Header("Words")]
        public string prompt = "Into the bull ring";
        public string title = "Dodged: {0} of {1}   Lives: {2}";
        public string keys = "Let it run past you. Do not leave the ring.";
        public string hit = "Caught";
        public string off = "Out of the ring";
        public string won = "All {0} dodged, with {1} lives left.";
        public string lost = "{0} of {1} dodged. All of them win a star.";

        [Header("Sounds")]
        public CourseSounds.Cue start = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue charge = new CourseSounds.Cue(null, 0.6f, 0.05f);
        public CourseSounds.Cue crash = new CourseSounds.Cue(null, 0.7f, 0.05f);
        public CourseSounds.Cue caught = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue win = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue lose = new CourseSounds.Cue(null, 0.6f);

        private static BullSettings _loaded;
        public static BullSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<BullSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<BullSettings>();
            return _loaded;
        }
    }
}
