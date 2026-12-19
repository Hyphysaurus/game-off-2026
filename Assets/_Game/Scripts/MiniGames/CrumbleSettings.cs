using UnityEngine;

namespace ShiftJam
{
    /// <summary>The crumbling floor's numbers, words and sounds (D-0494). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Crumbling Floor Settings")]
    public sealed class CrumbleSettings : ScriptableObject
    {
        public const string ResourceName = "CrumbleSettings";
        [Tooltip("The off switch: it only stands there.")] public bool on = true;
        public bool online;
        public string star = "crumbling-floor";
        [Tooltip("Stay up this long for the star (seconds).")] public float starSeconds = 40f;
        [Tooltip("A tile drops this long after it is stepped on.")] public float holds = 1.1f;
        [Tooltip("And is back after this long.")] public float back = 8f;
        [Tooltip("Tiles nobody stands on crack too: seconds between them, at the start and at the star's time.")] public Vector2 others = new Vector2(1.2f, 0.4f);
        [Tooltip("Those give this much more warning than one stepped on.")] public float warning = 1.6f;
        [Tooltip("Nothing drops for this long at the start.")] public float ready = 2f;

        [Header("Words")]
        public string prompt = "Up onto the crumbling floor";
        public string title = "Stay up";
        public string keys = "A tile drops soon after you step on it. {0} seconds win a star.";
        public string won = "{0} seconds. You stayed up.";
        public string lost = "{0} seconds. {1} win a star.";

        [Header("Sounds")]
        public CourseSounds.Cue start = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue drop = new CourseSounds.Cue(null, 0.35f, 0.05f);
        public CourseSounds.Cue win = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue lose = new CourseSounds.Cue(null, 0.6f);

        private static CrumbleSettings _loaded;
        public static CrumbleSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<CrumbleSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<CrumbleSettings>();
            return _loaded;
        }
    }
}
