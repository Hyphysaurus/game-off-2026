using UnityEngine;

namespace ShiftJam
{
    /// <summary>The pop-up monsters' numbers, words and sounds (D-0439). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Pop Up Settings")]
    public sealed class PopUpSettings : ScriptableObject
    {
        public const string ResourceName = "PopUpSettings";
        [Tooltip("The off switch: the boxes only stand there.")] public bool on = true;
        public bool online;
        public string star = "pop-up-monsters";
        [Min(1), Tooltip("This many points win the star.")] public int starPoints = 35;

        [Header("The round (x at its start, y at its end; seconds)")]
        [Min(5f)] public float seconds = 45f;
        public Vector2 between = new Vector2(1f, 0.5f);
        public Vector2 stay = new Vector2(1.7f, 1f);
        [Range(1, 9)] public int mostUp = 3;
        [Range(0f, 1f)] public float goldChance = 0.1f, friendChance = 0.18f;
        [Range(0.2f, 1f), Tooltip("A gold one stays this share of the time.")] public float goldStay = 0.7f;
        public int monsterPoints = 1, goldPoints = 3, friendPoints = -3;
        [Min(0f), Tooltip("Until the next swing, after a hit and after a miss.")] public float afterHit = 0.14f, afterMiss = 0.45f;

        [Header("Looks")]
        [Min(0.01f)] public float rise = 0.12f;
        public float fieldOfView = 46f;

        [Header("Words")]
        public string prompt = "Play pop-up monsters";
        public string title = "Points: {0}";
        public string keys = "<color=#8FE3FF>mouse or W/A/S/D</color> aim  <color=#8FE3FF>click/E</color> hit  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: stick, A, B)</color>  Gold counts {0}. Leave the rabbit alone.";
        public string over = "Points: {0}. Best: {1}";
        public string starHint = "Points: {0}. {1} win a star.";
        public string againKeys = "<color=#8FE3FF>E/Space</color> again  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: A, B)</color>";

        [Header("Sounds")]
        public CourseSounds.Cue pop = new CourseSounds.Cue(null, 0.35f, 0.08f);
        public CourseSounds.Cue hit = new CourseSounds.Cue(null, 0.7f, 0.06f);
        public CourseSounds.Cue gold = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue friend = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue miss = new CourseSounds.Cue(null, 0.4f, 0.06f);
        public CourseSounds.Cue done = new CourseSounds.Cue(null, 0.7f);

        private static PopUpSettings _loaded;
        public static PopUpSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<PopUpSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<PopUpSettings>();
            return _loaded;
        }
    }
}
