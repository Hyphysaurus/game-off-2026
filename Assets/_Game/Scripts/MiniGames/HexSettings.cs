using UnityEngine;

namespace ShiftJam
{
    /// <summary>The bridge game's words and sounds (D-0516). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Bridges Settings")]
    public sealed class HexSettings : ScriptableObject
    {
        public const string ResourceName = "HexSettings";
        [Tooltip("The off switch: it only stands there.")] public bool on = true;
        public bool online;
        public string star = "bridges";
        [Tooltip("How many steps of a way the other side misjudges at most: 0 plays as well as it can.")] public float mistakes = 0.6f;
        public float answerSeconds = 0.6f;
        public float fieldOfView = 40f;

        [Header("Words")]
        public string prompt = "Play bridges";
        public string how = "Red joins the left side to the right side. Blue joins the near side to the far side. One stone a turn.";
        public string yours = "Your turn, red";
        public string theirs = "Blue thinks";
        public string keys = "<color=#8FE3FF>WASD</color> or mouse  <color=#8FE3FF>E/Space/click</color> put a stone  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: stick, A, B)</color>";
        public string againKeys = "<color=#8FE3FF>E/Space</color> again  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: A, B)</color>";
        public string won = "Red is across";
        public string lost = "Blue is across";

        [Header("Sounds")]
        public CourseSounds.Cue put = new CourseSounds.Cue(null, 0.5f, 0.05f);
        public CourseSounds.Cue refused = new CourseSounds.Cue(null, 0.4f);
        public CourseSounds.Cue win = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue lose = new CourseSounds.Cue(null, 0.6f);

        private static HexSettings _loaded;
        public static HexSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<HexSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<HexSettings>();
            return _loaded;
        }
    }
}
