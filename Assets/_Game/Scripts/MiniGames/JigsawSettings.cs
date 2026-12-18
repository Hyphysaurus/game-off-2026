using UnityEngine;

namespace ShiftJam
{
    /// <summary>The playroom jigsaw's numbers, words and sounds (D-0425). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Jigsaw Settings")]
    public sealed class JigsawSettings : ScriptableObject
    {
        public const string ResourceName = "JigsawSettings";
        [Tooltip("The off switch: the picture lies there finished.")] public bool on = true;
        public bool online;
        public string star = "jigsaw";
        [Min(0), Tooltip("Pieces already in place at the start.")] public int startInPlace = 5;
        [Min(0.1f), Tooltip("Let go this near its place (in pieces) it clicks in.")] public float snap = 0.45f;
        [Min(0.1f), Tooltip("Its place lights up when the held piece is this near (in pieces).")] public float hint = 1.6f;
        [Tooltip("How far ahead of the toy the piece is pulled (in pieces).")] public float dragAhead = 0.55f;
        [Tooltip("Life size, keys or pad: pieces a second.")] public float handSpeed = 4.5f;
        public float fieldOfView = 42f;

        [Header("Words")]
        public string sitPrompt = "Do the jigsaw";
        public string dragPrompt = "Pull the piece";
        public string dropPrompt = "Let go";
        public string placePrompt = "Put it in place";
        public string mixPrompt = "Mix up the jigsaw";
        public string title = "Jigsaw: {0} of {1}";
        public string keys = "<color=#8FE3FF>WASD/mouse</color> move  <color=#8FE3FF>E/click</color> pick up, let go  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: stick, A, B)</color>";
        public string doneKeys = "<color=#8FE3FF>Q</color> mix it up  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: Y, B)</color>";
        public string done = "The jigsaw is finished.";

        [Header("Sounds")]
        public CourseSounds.Cue pick = new CourseSounds.Cue(null, 0.5f, 0.06f);
        public CourseSounds.Cue drop = new CourseSounds.Cue(null, 0.4f, 0.06f);
        public CourseSounds.Cue place = new CourseSounds.Cue(null, 0.7f, 0.04f);
        public CourseSounds.Cue finished = new CourseSounds.Cue(null, 0.7f);

        private static JigsawSettings _loaded;
        public static JigsawSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<JigsawSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<JigsawSettings>();
            return _loaded;
        }
    }
}
