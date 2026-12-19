using UnityEngine;

namespace ShiftJam
{
    /// <summary>The gear table's rounds, words and sounds (D-0526). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Gear Table Settings")]
    public sealed class GearSettings : ScriptableObject
    {
        public const string ResourceName = "GearSettings";
        [Tooltip("The off switch: it only stands there.")] public bool on = true;
        public bool online;
        public string star = "gear-table";
        [Tooltip("How many gears each round has, and how many pegs are there that none of them needs.")] public int[] gears = { 2, 3, 3, 4, 5 }, spare = { 1, 2, 4, 4, 5 };
        [Tooltip("Degrees a second of the gear that turns by itself.")] public float turn = 70f;
        [Tooltip("So long the spinning top turns before the next round, seconds.")] public float show = 1.8f;
        public float fieldOfView = 42f;

        [Header("Words")]
        public string prompt = "Gear table";
        public string title = "Round {0} of {1}";
        public string keys = "Put the gears on the pegs so that the spinning top turns.  <color=#8FE3FF>WASD</color> or mouse  <color=#8FE3FF>E/Space/click</color> take, put  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: stick, A, B)</color>";
        public string againKeys = "<color=#8FE3FF>E/Space</color> again  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: A, B)</color>";
        public string won = "All {0} rounds.";

        [Header("Sounds")]
        public CourseSounds.Cue take = new CourseSounds.Cue(null, 0.45f, 0.05f);
        public CourseSounds.Cue put = new CourseSounds.Cue(null, 0.5f, 0.05f);
        public CourseSounds.Cue wrong = new CourseSounds.Cue(null, 0.5f);
        public CourseSounds.Cue round = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue win = new CourseSounds.Cue(null, 0.7f);

        private static GearSettings _loaded;
        public static GearSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<GearSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<GearSettings>();
            return _loaded;
        }
    }
}
