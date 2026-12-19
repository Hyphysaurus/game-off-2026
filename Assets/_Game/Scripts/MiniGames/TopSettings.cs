using UnityEngine;

namespace ShiftJam
{
    /// <summary>The spinning tops' numbers, words and sounds (D-0443). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Top Settings")]
    public sealed class TopSettings : ScriptableObject
    {
        public const string ResourceName = "TopSettings";
        [Tooltip("The off switch: the tray only stands there.")] public bool on = true;
        public bool online;
        public string star = "spinning-tops";
        [Min(1), Tooltip("Rounds that win the game, and the star.")] public int rounds = 3;

        [Header("The tops (world units, seconds)")]
        public float tray = 14f;
        public float size = 2.2f;
        public float push = 52f;
        public float drag = 1.1f;
        [Tooltip("The tray is a shallow bowl: this pulls to the middle.")] public float bowl = 1.6f;
        [Tooltip("How hard they throw each other off, besides their own speed.")] public float kick = 16f;
        public float dash = 16f, dashWait = 1.1f;
        [Range(0f, 0.5f), Tooltip("The share of its spin a dash costs.")] public float dashCost = 0.03f;
        [Min(5f), Tooltip("A top left alone spins this long.")] public float spinSeconds = 45f;
        [Range(0f, 0.5f), Tooltip("The spin a hard ram takes from the one that is rammed.")] public float knockCost = 0.14f;
        [Range(0.1f, 1f), Tooltip("How much of the player's push the other top has.")] public float itsPush = 0.87f;
        [Range(0f, 1f), Tooltip("How often it dashes when it could.")] public float itsDash = 0.4f;

        [Header("Looks")]
        public float roundPause = 1.6f;
        public float fieldOfView = 44f;

        [Header("Words")]
        public string prompt = "Play spinning tops";
        public string title = "You {0} : {1} Computer";
        public string keys = "<color=#8FE3FF>W/A/S/D</color> steer  <color=#8FE3FF>E/Space</color> dash  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: stick, A, B)</color>  You are red. Push the other one off.";
        public string won = "You win {0} : {1}";
        public string lost = "The computer wins {1} : {0}";
        public string againKeys = "<color=#8FE3FF>E/Space</color> again  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: A, B)</color>";

        [Header("Sounds")]
        public CourseSounds.Cue knock = new CourseSounds.Cue(null, 0.7f, 0.08f);
        public CourseSounds.Cue dashed = new CourseSounds.Cue(null, 0.4f, 0.05f);
        public CourseSounds.Cue mine = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue its = new CourseSounds.Cue(null, 0.5f);
        public CourseSounds.Cue win = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue lose = new CourseSounds.Cue(null, 0.6f);

        private static TopSettings _loaded;
        public static TopSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<TopSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<TopSettings>();
            return _loaded;
        }
    }
}
