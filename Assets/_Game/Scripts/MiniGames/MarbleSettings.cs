using UnityEngine;

namespace ShiftJam
{
    /// <summary>The marble ring's numbers, words and sounds (D-0449). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Marble Ring Settings")]
    public sealed class MarbleSettings : ScriptableObject
    {
        public const string ResourceName = "MarbleSettings";
        [Tooltip("The off switch: the marbles only lie there.")] public bool on = true;
        public bool online;
        public string star = "marble-ring";

        [Header("Ring and marbles (world units, seconds, degrees)")]
        public float ring = 13f;
        [Tooltip("An odd number: whoever knocks out more than half wins.")] public int marbles = 9;
        public float small = 0.85f, shooter = 1.15f;
        public float gap = 0.35f;
        [Tooltip("The shot's speed: x at no strength, y at full.")] public Vector2 speed = new Vector2(8f, 33f);
        public float friction = 17f;
        [Range(0.5f, 1f)] public float bounce = 0.93f;
        public float walk = 70f, turn = 50f, widest = 60f;
        public float strengthSeconds = 1.1f;

        [Header("The computer")]
        [Tooltip("Shots it tries in its head each turn.")] public int tries = 12;
        [Tooltip("It misses its aim by up to this many degrees.")] public float shaky = 5f;
        public float thinkSeconds = 0.9f;
        public float fieldOfView = 46f;

        [Header("Words")]
        public string prompt = "Play marbles";
        public string title = "You: {0}   Computer: {1}   First to {2}";
        public string yours = "<color=#8FE3FF>A/D</color> aim  <color=#8FE3FF>W/S</color> go round  hold <color=#8FE3FF>E/Space</color> strength, let go to shoot  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: stick, A, B)</color>";
        public string theirs = "The computer's turn.  <color=#8FE3FF>Esc</color> leave";
        public string again = "Knocked out {0}: shoot again.";
        public string won = "You win. Marbles: {0} to {1}", lost = "The computer wins. Marbles: {0} to {1}";
        public string againKeys = "<color=#8FE3FF>E/Space</color> again  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: A, B)</color>";

        [Header("Sounds")]
        public CourseSounds.Cue shoot = new CourseSounds.Cue(null, 0.5f, 0.05f);
        public CourseSounds.Cue click = new CourseSounds.Cue(null, 0.6f, 0.1f);
        public CourseSounds.Cue outside = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue win = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue lose = new CourseSounds.Cue(null, 0.6f);

        private static MarbleSettings _loaded;
        public static MarbleSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<MarbleSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<MarbleSettings>();
            return _loaded;
        }
    }
}
