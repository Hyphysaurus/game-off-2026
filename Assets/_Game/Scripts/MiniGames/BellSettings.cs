using UnityEngine;

namespace ShiftJam
{
    /// <summary>The bell duel's rivals, words and sounds (D-0521). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Bell Duel Settings")]
    public sealed class BellSettings : ScriptableObject
    {
        public const string ResourceName = "BellSettings";
        [Tooltip("The off switch: it only stands there.")] public bool on = true;
        public bool online;
        public string star = "bell-duel";
        [Tooltip("How long each rival takes to hit the bell, in seconds; one after the other.")] public float[] rivals = { 0.6f, 0.5f, 0.43f, 0.38f, 0.34f };
        [Tooltip("So many lost bells end it.")] public int lives = 3;
        [Tooltip("The shortest and the longest wait for the green light.")] public Vector2 wait = new Vector2(1.3f, 4f);
        [Tooltip("From this rival on (the first is 0) the lamp may flash blue first, which does not count.")] public int tricksFrom = 2;
        public float fieldOfView = 40f;

        [Header("Words")]
        public string prompt = "Duel at the bell";
        public string title = "Rival {0} of {1}   Lives: {2}";
        public string keys = "Hit the bell when the lamp turns green, never before.  <color=#8FE3FF>E/Space/click</color> hit  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: A, B)</color>";
        public string againKeys = "<color=#8FE3FF>E/Space</color> again  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: A, B)</color>";
        public string first = "{0} ms against {1} ms";
        public string late = "Too late: {0} ms were needed";
        public string early = "Too early";
        public string won = "All {0} rivals beaten. Best: {1} ms";
        public string lost = "{0} of {1} rivals beaten.";

        [Header("Sounds")]
        public CourseSounds.Cue ready = new CourseSounds.Cue(null, 0.4f);
        public CourseSounds.Cue trick = new CourseSounds.Cue(null, 0.4f);
        public CourseSounds.Cue bell = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue beaten = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue win = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue lose = new CourseSounds.Cue(null, 0.6f);

        private static BellSettings _loaded;
        public static BellSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<BellSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<BellSettings>();
            return _loaded;
        }
    }
}
