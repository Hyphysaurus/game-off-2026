using UnityEngine;

namespace ShiftJam
{
    /// <summary>The tug of war's teams, words and sounds (D-0524). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Tug Of War Settings")]
    public sealed class TugSettings : ScriptableObject
    {
        public const string ResourceName = "TugSettings";
        [Tooltip("The off switch: it only stands there.")] public bool on = true;
        public bool online;
        public string star = "tug-of-war";
        [Tooltip("How hard each team pulls, rope units a second.")] public float[] teams = { 0.24f, 0.36f, 0.48f };
        [Tooltip("How far the rope goes each way before it is won.")] public float far = 3f;
        [Tooltip("Swings of the marker in a second, the first team and the last.")] public Vector2 swing = new Vector2(0.4f, 0.55f);
        [Tooltip("Half the width of the green part, of a bar from -1 to 1, the first team and the last.")] public Vector2 green = new Vector2(0.36f, 0.3f);
        [Tooltip("What a pull in the middle brings, what one at the edge of the green brings, and what a miss costs.")] public float best = 0.95f, edge = 0.5f, miss = 0.35f;
        public float fieldOfView = 42f;

        [Header("Words")]
        public string prompt = "Tug of war";
        public string title = "Team {0} of {1}";
        public string keys = "Pull when the marker is in the green.  <color=#8FE3FF>E/Space/click</color> pull  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: A, B)</color>";
        public string nextKeys = "<color=#8FE3FF>E/Space</color> next team  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: A, B)</color>";
        public string againKeys = "<color=#8FE3FF>E/Space</color> again  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: A, B)</color>";
        public string beaten = "Team {0} is over the line";
        public string won = "All {0} teams beaten.";
        public string lost = "Over the line against team {0} of {1}";

        [Header("Sounds")]
        public CourseSounds.Cue pull = new CourseSounds.Cue(null, 0.5f, 0.05f);
        public CourseSounds.Cue slip = new CourseSounds.Cue(null, 0.5f);
        public CourseSounds.Cue team = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue win = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue lose = new CourseSounds.Cue(null, 0.6f);

        private static TugSettings _loaded;
        public static TugSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<TugSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<TugSettings>();
            return _loaded;
        }
    }
}
