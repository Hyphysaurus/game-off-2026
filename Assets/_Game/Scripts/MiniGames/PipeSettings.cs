using UnityEngine;

namespace ShiftJam
{
    /// <summary>Water the flowers: numbers, words and sounds (D-0505). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Water The Flowers Settings")]
    public sealed class PipeSettings : ScriptableObject
    {
        public const string ResourceName = "PipeSettings";
        [Tooltip("The off switch: it only stands there.")] public bool on = true;
        public bool online;
        public string star = "water-the-flowers";
        public float fieldOfView = 40f;
        [Tooltip("Degrees a second.")] public float turnSpeed = 720f;

        [Header("Words")]
        public string prompt = "Water the flowers";
        public string title = "Flowers: {0} of {1}   Turns: {2}";
        public string keys = "Turn the pipes until the water is everywhere.  <color=#8FE3FF>WASD</color> or mouse  <color=#8FE3FF>E/Space/click</color> turn  <color=#8FE3FF>Q</color> the other way  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: stick, A, Y, B)</color>";
        public string againKeys = "<color=#8FE3FF>E/Space</color> another one  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: A, B)</color>";
        public string won = "Every flower has water: {0} turns.";

        [Header("Sounds")]
        public CourseSounds.Cue turn = new CourseSounds.Cue(null, 0.5f, 0.05f);
        public CourseSounds.Cue flower = new CourseSounds.Cue(null, 0.5f);
        public CourseSounds.Cue win = new CourseSounds.Cue(null, 0.7f);

        private static PipeSettings _loaded;
        public static PipeSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<PipeSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<PipeSettings>();
            return _loaded;
        }
    }
}
