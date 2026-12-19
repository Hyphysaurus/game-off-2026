using UnityEngine;

namespace ShiftJam
{
    /// <summary>Musical chairs' numbers, words and sounds (D-0496). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Musical Chairs Settings")]
    public sealed class ChairsSettings : ScriptableObject
    {
        public const string ResourceName = "ChairsSettings";
        [Tooltip("The off switch: they only stand there.")] public bool on = true;
        public bool online;
        public string star = "musical-chairs";
        [Tooltip("How long the music plays, shortest and longest (seconds).")] public Vector2 plays = new Vector2(3.5f, 8.5f);
        [Tooltip("How soon the others notice that it stopped.")] public Vector2 notices = new Vector2(0.32f, 0.55f);
        [Tooltip("How fast they run, in the first round and in the last (world units a second).")] public Vector2 runs = new Vector2(8.5f, 11.5f);
        public float strolls = 4.5f;
        [Tooltip("This near to a free chair sits.")] public float reach = 1.2f;
        [Tooltip("A moment to see who is left standing.")] public float rests = 1.8f;
        [Range(0f, 1f), Tooltip("The house's own music meanwhile.")] public float houseMusic = 0f;

        [Header("Words")]
        public string prompt = "Musical chairs";
        public string title = "Round {0} of {1}";
        public string walk = "Stay behind the line until the music stops.";
        public string early = "Back behind the line!";
        public string run = "Run to a free chair!";
        public string seated = "You have a chair.";
        public string tooEarly = "Over the line when the music stopped";
        public string won = "The last chair is yours.";
        public string lost = "No chair left. {0} of {1} rounds.";

        [Header("Sounds")]
        public CourseSounds.Cue music = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue sit = new CourseSounds.Cue(null, 0.6f, 0.05f);
        public CourseSounds.Cue win = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue lose = new CourseSounds.Cue(null, 0.6f);

        private static ChairsSettings _loaded;
        public static ChairsSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<ChairsSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<ChairsSettings>();
            return _loaded;
        }
    }
}
