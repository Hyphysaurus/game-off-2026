using UnityEngine;

namespace ShiftJam
{
    /// <summary>The toy tank battle's numbers, words and sounds (D-0428). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Tank Settings")]
    public sealed class TankSettings : ScriptableObject
    {
        public const string ResourceName = "TankSettings";
        [Tooltip("The off switch: the tanks stand there.")] public bool on = true;
        public bool online;
        public string star = "tank-battle";

        [Header("Your tank")]
        [Min(1)] public int hits = 3;
        public float speed = 15f;
        public float turnSpeed = 240f;
        public float turretSpeed = 360f;
        public float reload = 0.45f;
        [Min(1), Tooltip("Shells in the air at once.")] public int shells = 3;
        public float safeSeconds = 1.5f;

        [Header("The others")]
        public float enemySpeed = 7.5f;
        public float enemyTurretSpeed = 95f;
        public Vector2 enemyReload = new Vector2(1.8f, 3f);
        [Tooltip("Degrees their aim may be off.")] public float enemyError = 9f;
        [Tooltip("Each wave: how many that stand still, how many that drive.")] public Vector2Int[] waves = { new Vector2Int(1, 1), new Vector2Int(1, 2), new Vector2Int(2, 2) };

        [Min(0f)] public float betweenWaves = 1f;

        [Header("Shells")]
        public float shellSpeed = 32f;
        [Min(0)] public int bounces = 1;

        public float fieldOfView = 42f;

        [Header("Words")]
        public string prompt = "Play tank battle";
        public string title = "Wave {0} of {1}   Armor: {2}";
        public string keys = "<color=#8FE3FF>WASD</color> drive  <color=#8FE3FF>mouse</color> aim  <color=#8FE3FF>click/Space</color> fire  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: stick, A, B)</color>";
        public string won = "Battle won";
        public string lost = "Battle lost";
        public string againKeys = "<color=#8FE3FF>E/Space</color> again  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: A, B)</color>";

        [Header("Sounds")]
        public CourseSounds.Cue fire = new CourseSounds.Cue(null, 0.5f, 0.06f);
        public CourseSounds.Cue bounce = new CourseSounds.Cue(null, 0.3f, 0.08f);
        public CourseSounds.Cue hit = new CourseSounds.Cue(null, 0.6f, 0.06f);
        public CourseSounds.Cue win = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue lose = new CourseSounds.Cue(null, 0.6f);

        private static TankSettings _loaded;
        public static TankSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<TankSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<TankSettings>();
            return _loaded;
        }
    }
}
