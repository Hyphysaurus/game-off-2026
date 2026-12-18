using UnityEngine;

namespace ShiftJam
{
    /// <summary>The block tower's numbers, words and sounds (D-0431). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Stack Settings")]
    public sealed class StackSettings : ScriptableObject
    {
        public const string ResourceName = "StackSettings";
        [Tooltip("The off switch: the blocks stand there.")] public bool on = true;
        public bool online;
        public string star = "block-stack";
        [Min(1), Tooltip("A tower this many blocks high wins the star.")] public int starBlocks = 20;

        [Header("World units, seconds")]
        public float width = 9f;
        public float height = 2.6f;
        [Tooltip("How far out the block swings.")] public float swing = 13f;
        public float speed = 13f;
        [Tooltip("Each block is this much quicker.")] public float quicker = 0.45f;
        public float topSpeed = 26f;
        [Tooltip("This near counts as exact: nothing is cut off.")] public float exact = 0.55f;
        [Tooltip("An exact drop gives back this much width.")] public float giveBack = 0.35f;
        public float fieldOfView = 48f;

        [Header("Words")]
        public string prompt = "Stack blocks";
        public string title = "Blocks: {0}";
        public string keys = "<color=#8FE3FF>E/Space/click</color> drop the block  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: A, B)</color>";
        public string over = "{0} blocks. Best: {1}";
        public string starHint = "{0} blocks. {1} win a star.";
        public string againKeys = "<color=#8FE3FF>E/Space</color> again  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: A, B)</color>";

        [Header("Sounds")]
        public CourseSounds.Cue drop = new CourseSounds.Cue(null, 0.6f, 0.03f);
        public CourseSounds.Cue exactDrop = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue fall = new CourseSounds.Cue(null, 0.6f);

        private static StackSettings _loaded;
        public static StackSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<StackSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<StackSettings>();
            return _loaded;
        }
    }
}
