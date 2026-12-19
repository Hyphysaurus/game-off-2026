using UnityEngine;

namespace ShiftJam
{
    /// <summary>The mine field's numbers, words and sounds (D-0502). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Mine Field Settings")]
    public sealed class MineSettings : ScriptableObject
    {
        public const string ResourceName = "MineSettings";
        [Tooltip("The off switch: it only stands there.")] public bool on = true;
        public bool online;
        public string star = "mine-field";
        [Range(4, 14)] public int mines = 9;
        public float fieldOfView = 40f;
        [Tooltip("Numbers one to eight.")] public Color[] colours = { new Color(0.1f, 0.3f, 0.85f), new Color(0.1f, 0.5f, 0.2f), new Color(0.8f, 0.15f, 0.15f), new Color(0.35f, 0.1f, 0.55f), new Color(0.55f, 0.25f, 0.05f), new Color(0.05f, 0.45f, 0.5f), new Color(0.1f, 0.1f, 0.1f), new Color(0.4f, 0.4f, 0.4f) };

        [Header("Words")]
        public string prompt = "Clear the mine field";
        public string title = "Mines: {0}   Flags: {1}";
        public string keys = "A number counts the mines round it.  <color=#8FE3FF>WASD</color> or mouse  <color=#8FE3FF>E/Space/click</color> open  <color=#8FE3FF>Q</color> flag  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: stick, A, Y, B)</color>";
        public string againKeys = "<color=#8FE3FF>E/Space</color> again  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: A, B)</color>";
        public string won = "The field is clear: {0} seconds.";
        public string lost = "That was a mine. {0} squares were left.";

        [Header("Sounds")]
        public CourseSounds.Cue open = new CourseSounds.Cue(null, 0.5f, 0.05f);
        public CourseSounds.Cue flag = new CourseSounds.Cue(null, 0.5f);
        public CourseSounds.Cue boom = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue win = new CourseSounds.Cue(null, 0.7f);

        private static MineSettings _loaded;
        public static MineSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<MineSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<MineSettings>();
            return _loaded;
        }
    }
}
