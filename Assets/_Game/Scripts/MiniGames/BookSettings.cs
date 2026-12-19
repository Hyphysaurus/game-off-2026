using UnityEngine;

namespace ShiftJam
{
    /// <summary>Game Book's numbers, words and sounds (D-0484). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Game Book Settings")]
    public sealed class BookSettings : ScriptableObject
    {
        public const string ResourceName = "BookSettings";
        [Tooltip("The off switch: it only lies there.")] public bool on = true;
        public bool online;
        public float fieldOfView = 45f;
        [Tooltip("The mark goes out when the player who set it is this near: toy, life size.")] public float nearToy = 9f, nearLife = 45f;

        [Header("Words")]
        public string prompt = "Open the game book";
        [Tooltip("{0} the game, {1} its room, {2} its place in the room, {3} games in that room, {4} its star.")]
        public string title = "{0}   {1} {2}/{3}   {4}";
        public string star = "Star won", noStar = "Star still to win", without = "";
        public string keys = "<color=#8FE3FF>A/D</color> game  <color=#8FE3FF>W/S</color> room  <color=#8FE3FF>Q</color> next star to win  <color=#8FE3FF>E/Space</color> mark it  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: stick, Y, A, B)</color>";
        [Tooltip("{0} the game, {1} its room.")] public string marked = "{0} ({1}) has a beam of light over it.";

        [Header("Sounds")]
        public CourseSounds.Cue turn = new CourseSounds.Cue(null, 0.4f, 0.05f);
        public CourseSounds.Cue mark = new CourseSounds.Cue(null, 0.6f);

        private static BookSettings _loaded;
        public static BookSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<BookSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<BookSettings>();
            return _loaded;
        }
    }
}
