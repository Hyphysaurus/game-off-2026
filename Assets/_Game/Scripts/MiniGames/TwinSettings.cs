using UnityEngine;

namespace ShiftJam
{
    /// <summary>The twin tiles' words and sounds (D-0531). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Twin Tiles Settings")]
    public sealed class TwinSettings : ScriptableObject
    {
        public const string ResourceName = "TwinSettings";
        [Tooltip("The off switch: it only stands there.")] public bool on = true;
        public bool online;
        public string star = "twin-tiles";
        [Tooltip("So often the rest is dealt again when nothing fits any more.")] public int deals = 1;
        public float fieldOfView = 42f;

        [Header("Words")]
        public string prompt = "Twin tiles";
        public string title = "Tiles left: {0}   New deals: {1}";
        public string keys = "Take two alike. A bright tile is free: nothing on it, its left or right side open.  <color=#8FE3FF>WASD</color> or mouse  <color=#8FE3FF>E/Space/click</color> choose  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: stick, A, B)</color>";
        public string againKeys = "<color=#8FE3FF>E/Space</color> again  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: A, B)</color>";
        public string won = "All tiles taken.";
        public string lost = "Nothing fits any more. Tiles left: {0}";

        [Header("Sounds")]
        public CourseSounds.Cue take = new CourseSounds.Cue(null, 0.45f, 0.05f);
        public CourseSounds.Cue pair = new CourseSounds.Cue(null, 0.5f, 0.05f);
        public CourseSounds.Cue wrong = new CourseSounds.Cue(null, 0.5f);
        public CourseSounds.Cue deal = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue win = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue lose = new CourseSounds.Cue(null, 0.6f);

        private static TwinSettings _loaded;
        public static TwinSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<TwinSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<TwinSettings>();
            return _loaded;
        }
    }
}
