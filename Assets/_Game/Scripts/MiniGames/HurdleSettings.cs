using UnityEngine;

namespace ShiftJam
{
    /// <summary>The hurdle race's numbers, words and sounds (D-0514). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Hurdle Race Settings")]
    public sealed class HurdleSettings : ScriptableObject
    {
        public const string ResourceName = "HurdleSettings";
        [Tooltip("The off switch: it only stands there.")] public bool on = true;
        public bool online;
        public string star = "hurdle-race";
        [Tooltip("How fast the other three run, one number for each heat (the toy sprints at 12.2).")] public float[] paces = { 8.6f, 9.8f, 10.8f };
        public float paceSpread = 0.35f;
        [Tooltip("How often one of them trips over a hurdle.")] [Range(0f, 1f)] public float trips = 0.12f;
        public float countdown = 2.5f;
        [Tooltip("Feet lower than this knock the hurdle over.")] public float clear = 0.95f;
        [Tooltip("The shove back a hurdle gives, world units a second.")] public float shove = 20f;

        [Header("Words")]
        public string prompt = "Run the hurdles";
        public string title = "Heat {0} of {1}";
        public string wait = "Wait for it";
        public string keys = "Sprint and jump. Stay in the blue lane.";
        public string early = "Too early";
        public string heat = "Heat {0} won";
        public string won = "All {0} heats won.";
        public string lost = "Place {0} in heat {1}. Come first in all {2}.";

        [Header("Sounds")]
        public CourseSounds.Cue ready = new CourseSounds.Cue(null, 0.5f);
        public CourseSounds.Cue go = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue hit = new CourseSounds.Cue(null, 0.6f, 0.06f);
        public CourseSounds.Cue tooEarly = new CourseSounds.Cue(null, 0.5f);
        public CourseSounds.Cue first = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue win = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue lose = new CourseSounds.Cue(null, 0.6f);

        private static HurdleSettings _loaded;
        public static HurdleSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<HurdleSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<HurdleSettings>();
            return _loaded;
        }
    }
}
