using UnityEngine;

namespace ShiftJam
{
    /// <summary>Nine men's morris: how well the computer plays, words and sounds (D-0540). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Nine Mens Morris Settings")]
    public sealed class MillSettings : ScriptableObject
    {
        public const string ResourceName = "MillSettings";
        [Tooltip("The off switch: it only stands there.")] public bool on = true;
        public bool online;
        public string star = "morris";
        [Tooltip("How many moves the computer looks ahead.")] public int ahead = 2;
        [Tooltip("How often it moves without thinking, 0 to 1.")] public float careless = 0.15f;
        [Tooltip("So many moves one after the other without a stone taken are a draw.")] public int drawAfter = 80;
        [Tooltip("Seconds it waits before it moves; how fast stones go.")] public float thinks = 0.7f, stoneSpeed = 16f;
        public float fieldOfView = 42f;

        [Header("Words")]
        public string prompt = "Nine men's morris";
        public string how = "Put three white stones in a row along a line: then you take a black one. Leave black with two stones, or no move, and you win.";
        public string title = "White (you): {0}   Black: {1}   ";
        public string place = "Put a stone down, {0} left.";
        public string take = "Three in a row: take a black stone.";
        public string from = "Choose a white stone to move.";
        public string to = "Move it along a line to a free point.";
        public string fly = "With three stones left you may move anywhere.";
        public string waits = "Black moves.";
        public string keys = "<color=#8FE3FF>WASD</color> or mouse  <color=#8FE3FF>E/Space/click</color> choose  <color=#8FE3FF>Esc</color> leave, the game waits  <color=#7F8C99>(pad: stick, A, B)</color>";
        public string againKeys = "<color=#8FE3FF>E/Space</color> again  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: A, B)</color>";
        public string won = "You win.";
        public string lost = "Black wins.";
        public string drawn = "A draw.";

        [Header("Sounds")]
        public CourseSounds.Cue put = new CourseSounds.Cue(null, 0.5f, 0.05f);
        public CourseSounds.Cue mill = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue taken = new CourseSounds.Cue(null, 0.5f, 0.05f);
        public CourseSounds.Cue refused = new CourseSounds.Cue(null, 0.4f);
        public CourseSounds.Cue win = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue lose = new CourseSounds.Cue(null, 0.6f);

        private static MillSettings _loaded;
        public static MillSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<MillSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<MillSettings>();
            return _loaded;
        }
    }
}
