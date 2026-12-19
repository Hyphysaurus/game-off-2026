using UnityEngine;

namespace ShiftJam
{
    /// <summary>The lost mascots' words and sounds (D-0493). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Lost Mascots Settings")]
    public sealed class MascotSettings : ScriptableObject
    {
        public const string ResourceName = "MascotSettings";
        [Tooltip("The off switch: they are not there.")] public bool on = true;
        public bool online;
        public string star = "lost-mascots";
        public float turn = 40f, bob = 0.18f;

        [Header("Words")]
        [Tooltip("{0} its name, {1} found, {2} all.")] public string found = "{0} found: {1} of {2}";
        public string all = "All {0} mascots found";

        [Header("Sounds")]
        public CourseSounds.Cue one = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue last = new CourseSounds.Cue(null, 0.8f);

        private static MascotSettings _loaded;
        public static MascotSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<MascotSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<MascotSettings>();
            return _loaded;
        }
    }
}
