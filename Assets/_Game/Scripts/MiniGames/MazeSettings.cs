using UnityEngine;

namespace ShiftJam
{
    /// <summary>The marble maze's numbers, words and sounds (D-0433). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Maze Settings")]
    public sealed class MazeSettings : ScriptableObject
    {
        public const string ResourceName = "MazeSettings";
        [Tooltip("The off switch: the board only stands there.")] public bool on = true;
        public bool online;
        public string star = "marble-maze";
        [Min(1), Tooltip("Mazes in one go; the last one wins the star.")] public int mazes = 3;
        [Min(1), Tooltip("Marbles for the whole go.")] public int marbles = 5;

        [Header("The board (world units, degrees, seconds)")]
        [Min(1f)] public float cell = 2.6f;
        [Range(1f, 15f)] public float tilt = 8f;
        [Tooltip("How quickly the board follows the stick.")] public float tiltEase = 7f;
        [Tooltip("The marble's push at full tilt.")] public float push = 17f;
        [Tooltip("How quickly it slows down by itself, a second.")] public float drag = 0.55f;
        [Range(0f, 1f)] public float bounce = 0.35f;
        [Range(0.1f, 0.48f), Tooltip("The marble's radius, a share of a cell.")] public float marble = 0.3f;
        [Range(0.1f, 0.6f), Tooltip("It falls within this of a hole's middle, a share of a cell.")] public float hole = 0.36f;
        public float fieldOfView = 42f;

        [Header("Words")]
        public string prompt = "Play marble maze";
        public string title = "Maze {0} of {1}   Marbles: {2}";
        public string keys = "<color=#8FE3FF>W/A/S/D</color> tilt  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: stick, B)</color>";
        public string won = "All the mazes done";
        public string lost = "No marbles left";
        public string againKeys = "<color=#8FE3FF>E/Space</color> again  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: A, B)</color>";

        [Header("Sounds")]
        public CourseSounds.Cue knock = new CourseSounds.Cue(null, 0.4f, 0.06f);
        public CourseSounds.Cue fall = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue done = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue win = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue lose = new CourseSounds.Cue(null, 0.6f);

        private static MazeSettings _loaded;
        public static MazeSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<MazeSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<MazeSettings>();
            return _loaded;
        }
    }
}
