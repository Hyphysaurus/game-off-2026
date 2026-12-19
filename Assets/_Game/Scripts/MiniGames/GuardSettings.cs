using UnityEngine;

namespace ShiftJam
{
    /// <summary>The toy guard's posts, waves, words and sounds (D-0533). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Toy Guard Settings")]
    public sealed class GuardSettings : ScriptableObject
    {
        [System.Serializable]
        public struct Post
        {
            public string name;
            public int cost;
            [Tooltip("In cells of the board.")] public float range;
            public float damage;
            [Tooltip("Seconds between two shots.")] public float every;
            [Tooltip("Everything this near to what it hits is hit too, in cells.")] public float splash;
            [Tooltip("What is in range walks at this share of its pace (1 = does not slow).")] public float slow;
        }

        public const string ResourceName = "GuardSettings";
        [Tooltip("The off switch: it only stands there.")] public bool on = true;
        public bool online;
        public string star = "toy-guard";
        public Post[] posts = { new Post { name = "Soldier", cost = 40, range = 2.3f, damage = 1f, every = 0.5f, slow = 1f }, new Post { name = "Cannon", cost = 90, range = 2.7f, damage = 4f, every = 1.7f, splash = 0.9f, slow = 1f }, new Post { name = "Wire", cost = 50, range = 1.6f, slow = 0.55f } };
        [Tooltip("Enter on a post makes it stronger: the price as a share of its cost, and how much harder it hits.")] public float strongerCosts = 0.8f, stronger = 1.8f;
        [Tooltip("The highest a post goes.")] public int levels = 3;
        public int waves = 8, coins = 130, lives = 8;
        [Tooltip("Blocks in the first wave and more in each later one.")] public int blocks = 7, more = 2;
        [Tooltip("What a block takes in the first wave, and how many times that each later wave.")] public float tough = 3f, tougher = 1.47f;
        [Tooltip("Cells a second.")] public float pace = 1.15f;
        [Tooltip("Coins for a block, and at the end of a wave.")] public int perBlock = 6, perWave = 30;
        [Tooltip("Seconds before the first wave and between two.")] public float first = 14f, between = 7f;
        public float fieldOfView = 42f;

        [Header("Words")]
        public string prompt = "Guard the castle";
        public string title = "Wave {0} of {1}   Coins {2}   Castle {3}   {4}: {5}";
        public string keys = "<color=#8FE3FF>WASD</color> or mouse  <color=#8FE3FF>E/Space/click</color> build, or make stronger  <color=#8FE3FF>Q</color> other post  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: stick, A, Y, B)</color>";
        public string againKeys = "<color=#8FE3FF>E/Space</color> again  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: A, B)</color>";
        public string won = "All {0} waves held.";
        public string lost = "The castle fell in wave {0} of {1}";

        [Header("Sounds")]
        public CourseSounds.Cue build = new CourseSounds.Cue(null, 0.5f, 0.05f);
        public CourseSounds.Cue wrong = new CourseSounds.Cue(null, 0.5f);
        public CourseSounds.Cue shot = new CourseSounds.Cue(null, 0.18f, 0.1f);
        public CourseSounds.Cue boom = new CourseSounds.Cue(null, 0.4f, 0.08f);
        public CourseSounds.Cue gone = new CourseSounds.Cue(null, 0.35f, 0.08f);
        public CourseSounds.Cue hurt = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue wave = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue win = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue lose = new CourseSounds.Cue(null, 0.6f);

        private static GuardSettings _loaded;
        public static GuardSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<GuardSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<GuardSettings>();
            return _loaded;
        }
    }
}
