using UnityEngine;

namespace ShiftJam
{
    /// <summary>The fruit catch's numbers, words and sounds (D-0454). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Fruit Catch Settings")]
    public sealed class FruitSettings : ScriptableObject
    {
        public const string ResourceName = "FruitSettings";
        [Tooltip("The off switch: the cloth only lies there.")] public bool on = true;
        public bool online;
        public string star = "fruit-catch";
        public int starPoints = 28;
        public float seconds = 45f;

        [System.Serializable]
        public struct Kind
        {
            public string name;
            [Tooltip("Points; less than nothing: better left alone.")] public int points;
            [Tooltip("How often, against the others.")] public float often;
        }
        [Tooltip("In the order of the game's things.")]
        public Kind[] kinds = { new Kind { name = "Apple", points = 1, often = 5f }, new Kind { name = "Berries", points = 2, often = 3f }, new Kind { name = "Diamond", points = 5, often = 0.7f }, new Kind { name = "Bomb", points = -5, often = 2.6f } };

        [Header("World units, seconds")]
        public float half = 13f;
        public float from = 24f;
        [Tooltip("How long a thing falls: at the start, at the end.")] public Vector2 fall = new Vector2(2.4f, 1.5f);
        [Tooltip("From one to the next: at the start, at the end.")] public Vector2 every = new Vector2(0.95f, 0.45f);
        [Tooltip("Caught this near to the toy's middle.")] public float reach = 1.9f;
        [Tooltip("A bomb goes off this near.")] public float blast = 2.6f;

        [Header("Words")]
        public string prompt = "Catch the fruit";
        public string title = "Points: {0}";
        public string keys = "Run under what falls. Keep away from the bombs.  <color=#8FE3FF>Walk away</color> to stop";
        public string over = "Points: {0}. Best: {1}";
        public string starHint = "Points: {0}. {1} win a star.";

        [Header("Sounds")]
        public CourseSounds.Cue caught = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue bomb = new CourseSounds.Cue(null, 0.8f);
        public CourseSounds.Cue drop = new CourseSounds.Cue(null, 0.25f, 0.1f);
        public CourseSounds.Cue done = new CourseSounds.Cue(null, 0.7f);

        private static FruitSettings _loaded;
        public static FruitSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<FruitSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<FruitSettings>();
            return _loaded;
        }
    }
}
