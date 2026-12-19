using UnityEngine;

namespace ShiftJam
{
    /// <summary>Keyboard Run's numbers, words and sounds (D-0480). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Keyboard Run Settings")]
    public sealed class TypeSettings : ScriptableObject
    {
        public const string ResourceName = "TypeSettings";
        [Tooltip("The off switch: it only lies there.")] public bool on = true;
        public bool online;
        public string star = "keyboard-run";
        [Tooltip("Capital letters A to Z only. Each game takes some of them, short ones first.")]
        public string[] words = { "TOY", "BOX", "CAR", "BALL", "STAR", "GAME", "SHIFT", "TRAIN", "ROBOT", "CASTLE", "MARBLE", "PUZZLE" };
        [Min(1)] public int each = 5;
        public float seconds = 70f;
        [Tooltip("The key looked for lights up after this many seconds.")] public float helpAfter = 2.5f;
        [Tooltip("Coming down from higher than this presses the key.")] public float jump = 0.55f;
        public float sinks = 0.3f;

        [Header("Words")]
        public string prompt = "Type with your feet";
        public string press = "Press this key";
        public string title = "{0}   next: {1}";
        public string keys = "Jump onto the key, or press <color=#8FE3FF>E</color> on it.  Word {0} of {1}";
        public string won = "All {0} words, with {1} seconds left.";
        public string late = "{0} of {1} words. All of them in {2} seconds win a star.";

        [Header("Sounds")]
        public CourseSounds.Cue key = new CourseSounds.Cue(null, 0.6f, 0.06f);
        public CourseSounds.Cue wrong = new CourseSounds.Cue(null, 0.4f);
        public CourseSounds.Cue word = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue win = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue lose = new CourseSounds.Cue(null, 0.6f);

        private static TypeSettings _loaded;
        public static TypeSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<TypeSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<TypeSettings>();
            return _loaded;
        }
    }
}
