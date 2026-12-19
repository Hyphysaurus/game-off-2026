using UnityEngine;

namespace ShiftJam
{
    /// <summary>The mirror picture's rounds, words and sounds (D-0538). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Mirror Picture Settings")]
    public sealed class MirrorSettings : ScriptableObject
    {
        public const string ResourceName = "MirrorSettings";
        [Tooltip("The off switch: it only stands there.")] public bool on = true;
        public bool online;
        public string star = "mirror-picture";
        [Tooltip("Pegs of the shown half, for each round.")] public int[] pegs = { 5, 7, 8, 9, 10 };
        [Tooltip("From this round on the other half is turned upside down as well.")] public int turnedFrom = 3;
        [Tooltip("Seconds for all the rounds.")] public float seconds = 150f;
        [Tooltip("The finished picture is shown so long.")] public float show = 1.3f;
        public float fieldOfView = 42f;

        [Header("Words")]
        public string prompt = "Mirror picture";
        public string mirrored = "Picture {0} of {1}   The right half is the left half in a mirror.";
        public string turned = "Picture {0} of {1}   The right half is mirrored AND upside down.";
        public string keys = "<color=#8FE3FF>WASD</color> or mouse  <color=#8FE3FF>E/Space/click</color> next colour  <color=#8FE3FF>Q</color> take out  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: stick, A, Y, B)</color>";
        public string againKeys = "<color=#8FE3FF>E/Space</color> again  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: A, B)</color>";
        public string won = "All {0} pictures with {1} seconds left.";
        public string lost = "{0} of {1} pictures.";

        [Header("Sounds")]
        public CourseSounds.Cue put = new CourseSounds.Cue(null, 0.4f, 0.06f);
        public CourseSounds.Cue round = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue win = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue lose = new CourseSounds.Cue(null, 0.6f);

        private static MirrorSettings _loaded;
        public static MirrorSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<MirrorSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<MirrorSettings>();
            return _loaded;
        }
    }
}
