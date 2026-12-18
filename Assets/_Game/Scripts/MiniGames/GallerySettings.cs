using UnityEngine;

namespace ShiftJam
{
    /// <summary>The shooting gallery's numbers, words and sounds (D-0427). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Gallery Settings")]
    public sealed class GallerySettings : ScriptableObject
    {
        public const string ResourceName = "GallerySettings";
        [Tooltip("The off switch: the soldiers lie down.")] public bool on = true;
        public bool online;
        [Min(5f)] public float seconds = 40f;
        [Min(1), Tooltip("Hits in one round for the gold star.")] public int starHits = 14;
        public string star = "gallery";
        [Tooltip("Seconds between two soldiers standing up, at the start and at the end.")] public Vector2 gap = new Vector2(1.3f, 0.65f);
        [Tooltip("Seconds a soldier stays up, at the start and at the end.")] public Vector2 up = new Vector2(3.2f, 2f);
        [Min(10f), Tooltip("This far from the stand the round ends.")] public float leaveDistance = 90f;

        [Header("Words")]
        public string prompt = "Start the shooting gallery";
        public string noGun = "You need something to shoot with. The armory is by the wall.";
        public string title = "Hits: {0}";
        public string keys = "Shoot the soldiers that stand up";
        public string over = "{0} hits. Best: {1}";
        public string starHint = "{0} hits. {1} in one round wins a star.";

        [Header("Sounds")]
        public CourseSounds.Cue start = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue rise = new CourseSounds.Cue(null, 0.35f, 0.08f);
        public CourseSounds.Cue hit = new CourseSounds.Cue(null, 0.7f, 0.06f);
        public CourseSounds.Cue done = new CourseSounds.Cue(null, 0.6f);

        public float Gap(float share) => Mathf.Max(0.1f, Mathf.Lerp(gap.x, gap.y, share));
        public float Up(float share) => Mathf.Max(0.3f, Mathf.Lerp(up.x, up.y, share));

        private static GallerySettings _loaded;
        public static GallerySettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<GallerySettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<GallerySettings>();
            return _loaded;
        }
    }
}
