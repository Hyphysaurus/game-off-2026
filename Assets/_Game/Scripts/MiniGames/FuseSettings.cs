using UnityEngine;

namespace ShiftJam
{
    /// <summary>Hot potato's numbers, words and sounds (D-0522). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Hot Potato Settings")]
    public sealed class FuseSettings : ScriptableObject
    {
        public const string ResourceName = "FuseSettings";
        [Tooltip("The off switch: it only stands there.")] public bool on = true;
        public bool online;
        public string star = "hot-potato";
        [Tooltip("The shortest and the longest fuse, seconds.")] public Vector2 fuse = new Vector2(7f, 12f);
        [Tooltip("How fast the others run after someone with the bomb, and away from it: with four, three and two left (the toy sprints at 12.2).")] public float[] chase = { 10.5f, 11.4f, 12.4f }, flee = { 8.8f, 9.6f, 10.4f };
        [Tooltip("Whoever gets the bomb stands still for so long.")] public float startled = 0.55f;

        [Header("Words")]
        public string prompt = "Play hot potato";
        public string title = "Left in the game: {0}";
        public string yours = "YOU have the bomb. Touch someone";
        public string keys = "Touch someone to pass the bomb on. Off the floor it comes to you.";
        public string pop = "{0} is out";
        public string won = "Last one standing.";
        public string lost = "It went off in your hands. Place {0} of {1}.";

        [Header("Sounds")]
        public CourseSounds.Cue start = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue mine = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue passed = new CourseSounds.Cue(null, 0.5f, 0.05f);
        public CourseSounds.Cue tick = new CourseSounds.Cue(null, 0.35f);
        public CourseSounds.Cue bang = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue win = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue lose = new CourseSounds.Cue(null, 0.6f);

        private static FuseSettings _loaded;
        public static FuseSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<FuseSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<FuseSettings>();
            return _loaded;
        }
    }
}
