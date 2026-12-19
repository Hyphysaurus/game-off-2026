using UnityEngine;

namespace ShiftJam
{
    /// <summary>Floor golf: numbers, words and sounds (D-0444). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Golf Settings")]
    public sealed class GolfSettings : ScriptableObject
    {
        public const string ResourceName = "GolfSettings";
        [Tooltip("The off switch: the ball only lies there.")] public bool on = true;
        public bool online;
        [Tooltip("For the whole course in par or better.")] public string star = "floor-golf";
        [Min(2), Tooltip("After this many strokes the ball is put in the hole.")] public int mostStrokes = 8;

        [Header("The ball (world units, seconds)")]
        public float size = 1f;
        public float topSpeed = 95f, leastSpeed = 9f;
        [Min(1f), Tooltip("How quickly the floor stops it.")] public float brake = 38f;
        [Range(0f, 1f)] public float bounce = 0.72f;
        public float holeReach = 1.9f;
        [Tooltip("Faster than this it runs over the hole.")] public float holeSpeed = 34f;

        [Header("Aiming")]
        public float turn = 70f;
        [Min(0.2f), Tooltip("Seconds from nothing to full strength.")] public float strengthSeconds = 1.3f;
        public float behind = 20f, above = 11f;
        public float fieldOfView = 56f;

        [Header("Words")]
        public string prompt = "Play floor golf";
        public string title = "Hole {0} of {1}   Par {2}   Strokes: {3}";
        public string keys = "<color=#8FE3FF>A/D</color> aim  <color=#8FE3FF>hold and let go E/Space</color> hit  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: stick, A, B)</color>";
        public string inHole = "In the hole with {0}, par {1}";
        public string gaveUp = "{0} strokes: on to the next hole";
        public string offFloor = "Off the floor: back, one stroke more";
        public string over = "The course in {0}, par {1}. Best: {2}";
        public string starHint = "The course in {0}. Par, {1}, wins a star.";
        public string againTitle = "The course in {0}, par {1}";
        public string againKeys = "<color=#8FE3FF>E/Space</color> again  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: A, B)</color>";

        [Header("Sounds")]
        public CourseSounds.Cue hit = new CourseSounds.Cue(null, 0.7f, 0.05f);
        public CourseSounds.Cue wall = new CourseSounds.Cue(null, 0.5f, 0.08f);
        public CourseSounds.Cue hole = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue lost = new CourseSounds.Cue(null, 0.5f);
        public CourseSounds.Cue done = new CourseSounds.Cue(null, 0.7f);

        private static GolfSettings _loaded;
        public static GolfSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<GolfSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<GolfSettings>();
            return _loaded;
        }
    }
}
