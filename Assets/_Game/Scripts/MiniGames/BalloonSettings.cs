using UnityEngine;

namespace ShiftJam
{
    /// <summary>The balloon landing's numbers, words and sounds (D-0489). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Balloon Landing Settings")]
    public sealed class BalloonSettings : ScriptableObject
    {
        public const string ResourceName = "BalloonSettings";
        [Tooltip("The off switch: it only stands there.")] public bool on = true;
        public bool online;
        public string star = "balloon-landing";
        [Min(1)] public int landings = 3;
        public float seconds = 90f;

        [Header("The balloon. World units, seconds.")]
        [Tooltip("Heat goes from 0 to 1; at a half it neither rises nor falls. A second of flame, of letting air out, and of nothing.")] public float flame = 0.55f, let = 0.6f, cools = 0.1f;
        public float lift = 8.5f, settles = 1.6f;
        [Tooltip("Coming down faster than this bounces it off again.")] public float soft = 2.6f;
        [Tooltip("This near to a pad's middle is on it.")] public float pad = 2.2f;
        [Tooltip("The wind's weakest and strongest; each layer of air blows the other way than the one below.")] public float weak = 1.6f, strong = 3.6f;
        public float fieldOfView = 40f;

        [Header("Words")]
        public string prompt = "Fly the balloon";
        public string title = "Landings: {0} of {1}";
        public string keys = "<color=#8FE3FF>W/Space</color> flame, up  <color=#8FE3FF>S</color> let air out, down  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: stick or A, B)</color>";
        public string againKeys = "<color=#8FE3FF>E/Space</color> again  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: A, B)</color>";
        public string how = "Only the wind moves it sideways. The arrows show where it blows at each height. Land on the gold pad.";
        public string hard = "Too fast";
        public string won = "All {0} landings, with {1} seconds left.";
        public string late = "{0} of {1} landings. All of them win a star.";

        [Header("Sounds")]
        public CourseSounds.Cue fire = new CourseSounds.Cue(null, 0.3f, 0.06f);
        public CourseSounds.Cue land = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue bump = new CourseSounds.Cue(null, 0.5f);
        public CourseSounds.Cue win = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue lose = new CourseSounds.Cue(null, 0.6f);

        private static BalloonSettings _loaded;
        public static BalloonSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<BalloonSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<BalloonSettings>();
            return _loaded;
        }
    }
}
