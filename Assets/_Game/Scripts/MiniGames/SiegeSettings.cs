using UnityEngine;

namespace ShiftJam
{
    /// <summary>The cannon and forts' numbers, words and sounds (D-0453). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Siege Settings")]
    public sealed class SiegeSettings : ScriptableObject
    {
        public const string ResourceName = "SiegeSettings";
        [Tooltip("The off switch: cannon and forts only stand there.")] public bool on = true;
        public bool online;
        public string star = "cannon-forts";
        [Min(1), Tooltip("Shots for each fort.")] public int balls = 5;

        [Header("The cannon (degrees, world units, seconds)")]
        public float widest = 26f;
        public Vector2 up = new Vector2(-4f, 48f);
        public float aimSpeed = 26f;
        public float speed = 46f, weight = 5f;
        [Tooltip("The dots show this much of the ball's way.")] public float dotSeconds = 0.45f;

        [Header("The forts")]
        [Tooltip("Tipped further than this, or this much lower than he stood: a soldier is down.")] public float tipped = 50f;
        public float lower = 1f;
        [Tooltip("The next shot waits until nothing moves, but not longer than this.")] public float wait = 4.5f;
        public float fieldOfView = 46f;

        [Header("Words")]
        public string prompt = "Fire the cannon";
        public string title = "Fort {0} of {1}   Soldiers: {2}   Shots: {3}";
        public string keys = "<color=#8FE3FF>W/A/S/D</color> aim  <color=#8FE3FF>E/Space</color> fire  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: stick, A, B)</color>";
        public string fell = "Fort {0} has fallen.";
        public string failed = "Soldiers still standing: {0}. All {1} forts win a star.";
        public string all = "Every fort has fallen.";
        public string againKeys = "<color=#8FE3FF>E/Space</color> again  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: A, B)</color>";

        [Header("Sounds")]
        public CourseSounds.Cue fire = new CourseSounds.Cue(null, 0.7f, 0.05f);
        public CourseSounds.Cue knock = new CourseSounds.Cue(null, 0.6f, 0.1f);
        public CourseSounds.Cue down = new CourseSounds.Cue(null, 0.5f, 0.06f);
        public CourseSounds.Cue win = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue lose = new CourseSounds.Cue(null, 0.6f);

        private static SiegeSettings _loaded;
        public static SiegeSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<SiegeSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<SiegeSettings>();
            return _loaded;
        }
    }
}
