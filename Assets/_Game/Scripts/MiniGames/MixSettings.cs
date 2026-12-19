using UnityEngine;

namespace ShiftJam
{
    /// <summary>The paint mixing's rounds, paints, words and sounds (D-0532). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Paint Mixing Settings")]
    public sealed class MixSettings : ScriptableObject
    {
        public const string ResourceName = "MixSettings";
        [Tooltip("The off switch: it only stands there.")] public bool on = true;
        public bool online;
        public string star = "paint-mixing";
        [Tooltip("How many drops each colour is made of, one number for each round.")] public int[] drops = { 2, 3, 3, 4, 5, 5 };
        public float seconds = 80f;
        [Tooltip("A mix this near counts as the same colour (0 to 1).")] public float near = 0.05f;
        [Tooltip("A wrong mix is shown so long.")] public float show = 1.1f;
        [Tooltip("The paints, in the order of the pots.")] public Color[] paints = { new Color(0.93f, 0.15f, 0.2f), new Color(0.99f, 0.86f, 0.12f), new Color(0.08f, 0.4f, 0.9f), new Color(1f, 1f, 1f), new Color(0.12f, 0.12f, 0.14f) };
        public float fieldOfView = 42f;

        [Header("Words")]
        public string prompt = "Mix the paint";
        public string title = "Colour {0} of {1}   Drops: {2} of {3}";
        public string keys = "Make the colour on the left.  <color=#8FE3FF>A/D</color> or mouse  <color=#8FE3FF>E/Space/click</color> one drop  <color=#8FE3FF>Q</color> empty  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: stick, A, Y, B)</color>";
        public string againKeys = "<color=#8FE3FF>E/Space</color> again  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: A, B)</color>";
        public string won = "All {0} colours with {1} seconds left.";
        public string lost = "{0} of {1} colours.";

        [Header("Sounds")]
        public CourseSounds.Cue drop = new CourseSounds.Cue(null, 0.45f, 0.08f);
        public CourseSounds.Cue empty = new CourseSounds.Cue(null, 0.5f);
        public CourseSounds.Cue wrong = new CourseSounds.Cue(null, 0.5f);
        public CourseSounds.Cue round = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue win = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue lose = new CourseSounds.Cue(null, 0.6f);

        private static MixSettings _loaded;
        public static MixSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<MixSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<MixSettings>();
            return _loaded;
        }
    }
}
