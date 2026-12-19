using UnityEngine;

namespace ShiftJam
{
    /// <summary>The floor lights' numbers, words and sounds (D-0457). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Floor Lights Settings")]
    public sealed class LightsSettings : ScriptableObject
    {
        public const string ResourceName = "LightsSettings";
        [Tooltip("The off switch: the plates only lie there.")] public bool on = true;
        public bool online;
        public string star = "floor-lights";
        [Tooltip("One board after the other: the fewest presses each can be done in (1 to 7).")] public int[] boards = { 2, 4, 6 };
        [Min(0), Tooltip("Presses more than the fewest before a board starts over.")] public int spare = 6;
        [Tooltip("Pause before the next board.")] public float pause = 1.4f;

        [Header("Words")]
        public string prompt = "Put out the lights";
        public string press = "Press";
        public string title = "Board {0} of {1}   Lights: {2}   Presses: {3}";
        public string keys = "A press switches the plate you stand on and the ones next to it.  <color=#8FE3FF>Walk away</color> to stop";
        public string cleared = "Every light is out.";
        public string again = "No presses left. The same board again.";
        public string all = "All {0} boards done.";

        [Header("Sounds")]
        public CourseSounds.Cue click = new CourseSounds.Cue(null, 0.6f, 0.04f);
        public CourseSounds.Cue done = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue lost = new CourseSounds.Cue(null, 0.6f);

        private static LightsSettings _loaded;
        public static LightsSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<LightsSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<LightsSettings>();
            return _loaded;
        }
    }
}
