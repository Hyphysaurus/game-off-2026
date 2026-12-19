using UnityEngine;

namespace ShiftJam
{
    /// <summary>The balloon bounce's numbers, words and sounds (D-0530). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Balloon Bounce Settings")]
    public sealed class LeapSettings : ScriptableObject
    {
        public const string ResourceName = "LeapSettings";
        [Tooltip("The off switch: it only stands there.")] public bool on = true;
        public bool online;
        public string star = "balloon-bounce";
        [Tooltip("So many balloons within so many seconds win the star.")] public int balloons = 22;
        public float seconds = 40f;
        [Tooltip("How high the first bounce goes, how much each one adds, and the highest, in the toy's units.")] public float first = 3.5f, more = 1.2f, highest = 9.5f;
        [Tooltip("Balloons hang between these heights over the mat.")] public Vector2 between = new Vector2(3f, 10f);
        [Tooltip("The spiky ball costs so many seconds and starts the bounces again.")] public float spikeCosts = 4f;

        [Header("Words")]
        public string prompt = "Bounce for balloons";
        public string title = "Balloons: {0} of {1}";
        public string keys = "Steer in the air. Each bounce goes higher. Mind the spiky ball.";
        public string won = "{0} balloons with {1} seconds left.";
        public string lost = "{0} of {1} balloons.";

        [Header("Sounds")]
        public CourseSounds.Cue bounce = new CourseSounds.Cue(null, 0.5f, 0.06f);
        public CourseSounds.Cue pop = new CourseSounds.Cue(null, 0.5f, 0.08f);
        public CourseSounds.Cue spike = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue win = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue lose = new CourseSounds.Cue(null, 0.6f);

        private static LeapSettings _loaded;
        public static LeapSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<LeapSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<LeapSettings>();
            return _loaded;
        }
    }
}
