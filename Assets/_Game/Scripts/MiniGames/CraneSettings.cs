using UnityEngine;

namespace ShiftJam
{
    /// <summary>The toy crane's numbers, words and sounds (D-0537). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Crane Settings")]
    public sealed class CraneSettings : ScriptableObject
    {
        public const string ResourceName = "CraneSettings";
        [Tooltip("The off switch: it only stands there.")] public bool on = true;
        public bool online;
        public string star = "crane";
        [Tooltip("Seconds for all the crates.")] public float seconds = 120f;
        [Tooltip("How fast the trolley and the rope go, and how fast the trolley gets there.")] public float trolley = 7f, rope = 5f, pull = 14f;
        [Tooltip("The crate swings with this pull downwards, and calms down by this much a second.")] public float gravity = 14f, calms = 0.35f;
        [Tooltip("A crate may be so far beside the middle, and may be let go from so high.")] public float beside = 0.5f, drop = 1.6f;
        public float fieldOfView = 42f;

        [Header("Words")]
        public string prompt = "Toy crane";
        public string title = "Crates: {0} of {1}";
        public string fetch = "Drive the hook back to the left for the next crate.";
        public string keys = "<color=#8FE3FF>A/D</color> drive  <color=#8FE3FF>W/S</color> rope up, down  <color=#8FE3FF>E/Space</color> let go, low over a stand  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: stick, A, B)</color>";
        public string againKeys = "<color=#8FE3FF>E/Space</color> again  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: A, B)</color>";
        public string won = "All crates with {0} seconds left.";
        public string lost = "{0} of {1} crates.";

        [Header("Sounds")]
        public CourseSounds.Cue hook = new CourseSounds.Cue(null, 0.45f, 0.05f);
        public CourseSounds.Cue placed = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue broken = new CourseSounds.Cue(null, 0.5f, 0.05f);
        public CourseSounds.Cue win = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue lose = new CourseSounds.Cue(null, 0.6f);

        private static CraneSettings _loaded;
        public static CraneSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<CraneSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<CraneSettings>();
            return _loaded;
        }
    }
}
