using UnityEngine;

namespace ShiftJam
{
    /// <summary>Push Your Luck's numbers, words and sounds (D-0485). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Push Your Luck Settings")]
    public sealed class PigSettings : ScriptableObject
    {
        public const string ResourceName = "PigSettings";
        [Tooltip("The off switch: it only lies there.")] public bool on = true;
        public bool online;
        public string star = "push-your-luck";
        [Min(10)] public int goal = 50;
        [Min(2), Tooltip("The computer takes its points from about this many on.")] public int holds = 17;
        public float rollSeconds = 0.75f, thinks = 0.7f;
        public float fieldOfView = 42f;

        [Header("Words")]
        public string prompt = "Push your luck";
        public string title = "You {0}   Computer {1}   <color=#FFD54A>+{2}</color>";
        public string keys = "<color=#8FE3FF>E/Space</color> roll  <color=#8FE3FF>Q</color> keep the points  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: A, Y, B)</color>";
        public string others = "The computer rolls.  <color=#8FE3FF>Esc</color> leave";
        public string againKeys = "<color=#8FE3FF>E/Space</color> again  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: A, B)</color>";
        public string how = "Roll as often as you dare. A one loses the turn's points. First to {0}.";
        public string one = "A one: the points are gone";
        public string won = "You win, {0} to {1}.";
        public string lost = "The computer wins, {1} to {0}.";

        [Header("Sounds")]
        public CourseSounds.Cue roll = new CourseSounds.Cue(null, 0.6f, 0.06f);
        public CourseSounds.Cue bad = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue keep = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue win = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue lose = new CourseSounds.Cue(null, 0.6f);

        private static PigSettings _loaded;
        public static PigSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<PigSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<PigSettings>();
            return _loaded;
        }
    }
}
