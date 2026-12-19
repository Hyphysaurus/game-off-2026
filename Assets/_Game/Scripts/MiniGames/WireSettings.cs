using UnityEngine;

namespace ShiftJam
{
    /// <summary>The steady hand wire's shape, numbers, words and sounds (D-0509). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Steady Hand Settings")]
    public sealed class WireSettings : ScriptableObject
    {
        public const string ResourceName = "WireSettings";
        [Tooltip("The off switch: it only stands there.")] public bool on = true;
        public bool online;
        public string star = "steady-hand";
        [Tooltip("The wire runs smoothly through these, from left to right. Land again after a change.")]
        public Vector2[] bends = { new Vector2(0f, 1.6f), new Vector2(2f, 1.6f), new Vector2(3f, 4f), new Vector2(4.6f, 5f), new Vector2(6f, 3.6f), new Vector2(6f, 1.8f), new Vector2(7.5f, 1f), new Vector2(9f, 2.2f), new Vector2(9f, 4.6f), new Vector2(10.5f, 5.5f), new Vector2(12f, 4.2f), new Vector2(11.7f, 2.4f), new Vector2(13f, 1.4f), new Vector2(14.6f, 1.6f), new Vector2(16f, 1.6f) };
        [Tooltip("How far the ring may be off the wire before it touches.")] public float free = 0.42f;
        [Min(1)] public int touches = 3;
        [Tooltip("World units a second: with the stick, and at most after the mouse.")] public float stickSpeed = 3.2f, mouseSpeed = 7f;
        public float fieldOfView = 45f;

        [Header("Words")]
        public string prompt = "Try the wire";
        public string title = "Touches: {0} of {1}";
        public string keys = "Bring the ring to the other end without touching the wire.  <color=#8FE3FF>WASD</color>, or put the mouse on the ring and it follows  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: stick, B)</color>";
        public string againKeys = "<color=#8FE3FF>E/Space</color> again  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: A, B)</color>";
        public string won = "Through in {0} seconds, {1} touches.";
        public string lost = "{0} touches. The end is still {1} % away.";

        [Header("Sounds")]
        public CourseSounds.Cue start = new CourseSounds.Cue(null, 0.5f);
        public CourseSounds.Cue touch = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue win = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue lose = new CourseSounds.Cue(null, 0.6f);

        private static WireSettings _loaded;
        public static WireSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<WireSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<WireSettings>();
            return _loaded;
        }
    }
}
