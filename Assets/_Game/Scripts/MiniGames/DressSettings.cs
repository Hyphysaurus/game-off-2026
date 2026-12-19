using UnityEngine;

namespace ShiftJam
{
    /// <summary>The dress-up game's numbers, words and sounds (D-0492). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Dress Alike Settings")]
    public sealed class DressSettings : ScriptableObject
    {
        public const string ResourceName = "DressSettings";
        [Tooltip("The off switch: they only stand there.")] public bool on = true;
        public bool online;
        public string star = "dress-alike";
        [Tooltip("How long the guest is seen, round by round (seconds). Its length is the number of rounds.")] public float[] seen = { 4f, 3f, 2.2f, 1.5f, 1f };
        [Min(1), Tooltip("Every wrong piece costs one.")] public int lives = 3;
        public float tells = 1.8f;
        public float fieldOfView = 40f;

        [Header("Words")]
        public string prompt = "Dress alike";
        public string title = "Guest {0} of {1}   Lives: {2}";
        public string look = "Remember what the guest wears.";
        public string keys = "<color=#8FE3FF>W/S</color> what  <color=#8FE3FF>A/D</color> change it  <color=#8FE3FF>E/Space</color> done  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: stick, A, B)</color>";
        public string againKeys = "<color=#8FE3FF>E/Space</color> again  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: A, B)</color>";
        public string right = "Exactly alike";
        public string wrong = "{0} wrong";
        public string won = "All {0} guests, with {1} lives left.";
        public string lost = "{0} of {1} guests. All of them win a star.";

        [Header("Sounds")]
        public CourseSounds.Cue change = new CourseSounds.Cue(null, 0.5f, 0.05f);
        public CourseSounds.Cue good = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue bad = new CourseSounds.Cue(null, 0.5f);
        public CourseSounds.Cue win = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue lose = new CourseSounds.Cue(null, 0.6f);

        private static DressSettings _loaded;
        public static DressSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<DressSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<DressSettings>();
            return _loaded;
        }
    }
}
