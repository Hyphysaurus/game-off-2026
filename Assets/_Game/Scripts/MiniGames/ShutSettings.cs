using UnityEngine;

namespace ShiftJam
{
    /// <summary>Shut the box's numbers, words and sounds (D-0497). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Shut The Box Settings")]
    public sealed class ShutSettings : ScriptableObject
    {
        public const string ResourceName = "ShutSettings";
        [Tooltip("The off switch: it only stands there.")] public bool on = true;
        public bool online;
        public string star = "shut-the-box";
        [Min(0), Tooltip("This much or less left standing wins the star.")] public int starLeft = 8;
        public float rollSeconds = 0.9f;
        public float fieldOfView = 42f;

        [Header("Words")]
        public string prompt = "Shut the box";
        public string roll = "{0} still standing";
        public string pick = "Rolled {0}: {1} to go";
        public string rollKeys = "<color=#8FE3FF>E/Space</color> roll  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: A, B)</color>";
        public string pickKeys = "Put down numbers that add up to the roll.  <color=#8FE3FF>A/D</color> choose  <color=#8FE3FF>E/Space</color> down or up  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: stick, A, B)</color>";
        public string againKeys = "{0} or less wins a star.  <color=#8FE3FF>E/Space</color> again  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: A, B)</color>";
        public string shut = "The box is shut!";
        public string over = "Rolled {0}, nothing fits: {1} left standing";

        [Header("Sounds")]
        public CourseSounds.Cue dice = new CourseSounds.Cue(null, 0.6f, 0.05f);
        public CourseSounds.Cue flip = new CourseSounds.Cue(null, 0.5f, 0.05f);
        public CourseSounds.Cue no = new CourseSounds.Cue(null, 0.4f);
        public CourseSounds.Cue win = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue lose = new CourseSounds.Cue(null, 0.6f);

        private static ShutSettings _loaded;
        public static ShutSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<ShutSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<ShutSettings>();
            return _loaded;
        }
    }
}
