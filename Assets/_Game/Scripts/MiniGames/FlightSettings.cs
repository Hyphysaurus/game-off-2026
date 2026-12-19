using UnityEngine;

namespace ShiftJam
{
    /// <summary>The toy helicopter's numbers, words and sounds (D-0437). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Flight Settings")]
    public sealed class FlightSettings : ScriptableObject
    {
        public const string ResourceName = "FlightSettings";
        [Tooltip("The off switch: the helicopter only stands there.")] public bool on = true;
        public bool online;
        public string star = "helicopter-rings";
        [Min(1f), Tooltip("All the rings within this many seconds win the star.")] public float starSeconds = 55f;

        [Header("Flying (world units, degrees, seconds)")]
        public float speed = 44f;
        public float back = 18f;
        public float quickness = 1.8f;
        public float turn = 115f;
        public float turnQuickness = 6f;
        public float climb = 27f, sink = 13f;
        public float climbQuickness = 3.5f;
        public float size = 3f;
        public float ringReach = 8.2f;

        [Header("The view")]
        public float behind = 23f, above = 9f;
        public float fieldOfView = 62f;

        [Header("Words")]
        public string prompt = "Fly the helicopter";
        public string title = "Rings: {0} of {1}";
        public string keys = "<color=#8FE3FF>W/S</color> fly  <color=#8FE3FF>A/D</color> turn  <color=#8FE3FF>hold Space</color> climb  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: stick, A, B)</color>";
        public string over = "All the rings in {0:0.0} seconds. Best: {1}";
        public string starHint = "All the rings in {0:0.0} seconds. {1:0} wins a star.";
        public string againKeys = "<color=#8FE3FF>E/Space</color> again  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: A, B)</color>";

        [Header("Sounds")]
        public CourseSounds.Cue ring = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue bump = new CourseSounds.Cue(null, 0.5f, 0.08f);
        public CourseSounds.Cue done = new CourseSounds.Cue(null, 0.7f);
        [Tooltip("Goes round while flying.")] public CourseSounds.Cue engine = new CourseSounds.Cue(null, 0.3f);

        private static FlightSettings _loaded;
        public static FlightSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<FlightSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<FlightSettings>();
            return _loaded;
        }
    }
}
