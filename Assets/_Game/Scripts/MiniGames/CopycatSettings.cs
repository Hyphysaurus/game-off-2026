using UnityEngine;

namespace ShiftJam
{
    /// <summary>The copycat mats' numbers, words and sounds (D-0430). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Copycat Settings")]
    public sealed class CopycatSettings : ScriptableObject
    {
        public const string ResourceName = "CopycatSettings";
        [Tooltip("The off switch: the mats only lie there.")] public bool on = true;
        public bool online;
        [Min(1)] public int startLength = 2;
        [Min(1), Tooltip("A row this long, stepped right, wins the star.")] public int starLength = 7;
        public string star = "copycat";
        [Tooltip("Seconds a mat is lit, for the first and for the longest rows.")] public Vector2 lit = new Vector2(0.6f, 0.32f);
        [Min(0f)] public float between = 0.16f;
        [Min(1f), Tooltip("Seconds for each step.")] public float stepSeconds = 8f;
        [Tooltip("The pitch of the four mats.")] public Vector4 pitch = new Vector4(0.8f, 1f, 1.26f, 1.5f);

        [Header("Words")]
        public string prompt = "Play copycat";
        public string watch = "Watch";
        public string step = "Step on the mats in the same order: {0} of {1}";
        public string title = "Copycat: {0}";
        public string over = "{0} in a row. Best: {1}";
        public string starHint = "{0} in a row. {1} wins a star.";

        [Header("Sounds")]
        public CourseSounds.Cue note = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue right = new CourseSounds.Cue(null, 0.5f);
        public CourseSounds.Cue wrong = new CourseSounds.Cue(null, 0.6f);

        private static CopycatSettings _loaded;
        public static CopycatSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<CopycatSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<CopycatSettings>();
            return _loaded;
        }
    }
}
