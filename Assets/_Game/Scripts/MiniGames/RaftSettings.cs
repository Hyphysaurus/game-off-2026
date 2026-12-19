using UnityEngine;

namespace ShiftJam
{
    /// <summary>The raft race's numbers, words and sounds (D-0545). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Raft Race Settings")]
    public sealed class RaftSettings : ScriptableObject
    {
        public const string ResourceName = "RaftSettings";
        [Tooltip("The off switch: it only stands there.")] public bool on = true;
        public bool online;
        public string star = "raft-race";
        [Tooltip("From the start to the buoys, world units.")] public float far = 60f;
        [Tooltip("The lane's half width; its edge slows the raft down.")] public float half = 4f;
        [Tooltip("Pace a clean stroke adds, how fast the water takes it away again (a share each second), and the most there is.")] public float stroke = 1.15f, drag = 0.75f, most = 5.2f;
        [Tooltip("Seconds between two strokes: sooner only splashes, and costs this share of the pace.")] public float rest = 0.3f, splash = 0.12f;
        [Tooltip("Degrees a stroke turns the raft to the other side, and how fast it straightens by itself, a share each second.")] public float turn = 7f, straighten = 0.55f;
        [Tooltip("Degrees a second the wind turns it at most.")] public float wind = 5f;
        [Tooltip("The other rafts' paces, world units a second.")] public float[] others = { 2.75f, 2.35f };
        public float countdown = 1.5f;
        public float fieldOfView = 50f;

        [Header("Words")]
        public string prompt = "Raft race";
        public string title = "{0:0} to go   Place: {1}";
        public string ready = "Ready";
        public string keys = "<color=#8FE3FF>A</color> and <color=#8FE3FF>D</color> in turn: paddle left and right. Twice on one side turns the raft.  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: stick, B)</color>";
        public string againKeys = "<color=#8FE3FF>E/Space</color> again  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: A, B)</color>";
        public string won = "First, in {0:0.0} s. A star.";
        public string lost = "Place {0}. The first one wins a star.";

        [Header("Sounds")]
        public CourseSounds.Cue go = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue paddle = new CourseSounds.Cue(null, 0.35f, 0.08f);
        public CourseSounds.Cue slap = new CourseSounds.Cue(null, 0.4f, 0.06f);
        public CourseSounds.Cue win = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue lose = new CourseSounds.Cue(null, 0.6f);

        private static RaftSettings _loaded;
        public static RaftSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<RaftSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<RaftSettings>();
            return _loaded;
        }
    }
}
