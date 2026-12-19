using UnityEngine;

namespace ShiftJam
{
    /// <summary>The goalkeeper's numbers, words and sounds (D-0498). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Goalkeeper Settings")]
    public sealed class KeeperSettings : ScriptableObject
    {
        public const string ResourceName = "KeeperSettings";
        [Tooltip("The off switch: it only stands there.")] public bool on = true;
        public bool online;
        public string star = "goalkeeper";
        [Min(1)] public int shots = 10, starSaves = 7;
        [Tooltip("World units a second, first shot and last one.")] public Vector2 speed = new Vector2(14f, 26f);
        [Tooltip("Seconds between the shots.")] public float pause = 1.5f;
        [Range(0f, 1f), Tooltip("How many of them are high: those need a jump.")] public float high = 0.35f;

        [Header("Words")]
        public string prompt = "Stand in goal";
        public string title = "Saved: {0}   Let in: {1}";
        public string keys = "Get in the way of the ball. Jump for the high ones.  {0} of {1}";
        public string back = "Back to the goal!";
        public string won = "{0} of {1} saved.";
        public string lost = "{0} of {1} saved. {2} win a star.";

        [Header("Sounds")]
        public CourseSounds.Cue start = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue kick = new CourseSounds.Cue(null, 0.6f, 0.05f);
        public CourseSounds.Cue save = new CourseSounds.Cue(null, 0.7f, 0.05f);
        public CourseSounds.Cue goal = new CourseSounds.Cue(null, 0.5f);
        public CourseSounds.Cue win = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue lose = new CourseSounds.Cue(null, 0.6f);

        private static KeeperSettings _loaded;
        public static KeeperSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<KeeperSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<KeeperSettings>();
            return _loaded;
        }
    }
}
