using UnityEngine;

namespace ShiftJam
{
    /// <summary>The toy yacht's numbers, words and sounds (D-0525). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Toy Yacht Settings")]
    public sealed class BoatSettings : ScriptableObject
    {
        public const string ResourceName = "BoatSettings";
        [Tooltip("The off switch: it only floats there.")] public bool on = true;
        public bool online;
        public string star = "toy-yacht";
        [Tooltip("One round within so many seconds wins the star.")] public float starSeconds = 38f;
        [Tooltip("World units a second, and how quickly it gets there.")] public float speed = 30f, push = 16f;
        [Tooltip("Degrees a second at full speed.")] public float turn = 110f;
        [Tooltip("How soon it stops sliding sideways: small slides long.")] public float grip = 2.2f;
        [Tooltip("This near to the middle of two buoys is between them.")] public float gate = 9f;
        public float fieldOfView = 58f, back = 15f, up = 7.5f;

        [Header("Words")]
        public string prompt = "Sail the yacht";
        public string title = "Buoys: {0} of {1}   Star: {2} s";
        public string keys = "<color=#8FE3FF>W/S</color> sail, brake  <color=#8FE3FF>A/D</color> steer  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: stick, B)</color>";
        public string againKeys = "<color=#8FE3FF>E/Space</color> again  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: A, B)</color>";
        public string won = "Round the pond in {0:F1} seconds";
        public string slow = "{0:F1} seconds. {1} win a star.";

        [Header("Sounds")]
        public CourseSounds.Cue start = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue buoy = new CourseSounds.Cue(null, 0.5f);
        public CourseSounds.Cue shore = new CourseSounds.Cue(null, 0.5f, 0.08f);
        public CourseSounds.Cue win = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue lose = new CourseSounds.Cue(null, 0.6f);

        private static BoatSettings _loaded;
        public static BoatSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<BoatSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<BoatSettings>();
            return _loaded;
        }
    }
}
