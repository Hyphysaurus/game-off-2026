using UnityEngine;

namespace ShiftJam
{
    /// <summary>The colour call's numbers, words and sounds (D-0520). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Colour Call Settings")]
    public sealed class CallSettings : ScriptableObject
    {
        public const string ResourceName = "CallSettings";
        [Tooltip("The off switch: it only stands there.")] public bool on = true;
        public bool online;
        public string star = "colour-call";
        public int rounds = 14;
        public int lives = 3;
        [Tooltip("Seconds to get there, the first round and the last.")] public Vector2 seconds = new Vector2(2.4f, 1.1f);
        [Tooltip("How many tiles have the called colour, the first round and the last.")] public Vector2Int right = new Vector2Int(6, 2);
        [Tooltip("How long the wrong tiles are gone.")] public float gone = 1.1f;

        [Header("Words")]
        public string prompt = "Play colour call";
        public string title = "Round {0} of {1}   Lives: {2}";
        [Tooltip("The called colour with the round and the lives.")] public string called = "{3}   Round {0} of {1}   Lives: {2}";
        [Tooltip("In the order of the floor's colours.")] public string[] names = { "RED", "YELLOW", "GREEN", "DARK BLUE", "LIGHT BLUE" };
        public string keys = "Stand on the called colour before the others drop";
        public string won = "All {0} rounds.";
        public string lost = "Round {0} of {1}.";

        [Header("Sounds")]
        public CourseSounds.Cue call = new CourseSounds.Cue(null, 0.5f);
        public CourseSounds.Cue drop = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue safe = new CourseSounds.Cue(null, 0.5f);
        public CourseSounds.Cue wrong = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue win = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue lose = new CourseSounds.Cue(null, 0.6f);

        private static CallSettings _loaded;
        public static CallSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<CallSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<CallSettings>();
            return _loaded;
        }
    }
}
