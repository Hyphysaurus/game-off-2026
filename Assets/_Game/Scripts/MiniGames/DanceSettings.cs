using UnityEngine;

namespace ShiftJam
{
    /// <summary>The dance mat's numbers, words and sounds (D-0459). Words are placeholders. Another track needs its own beats a
    /// minute and first beat.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Dance Mat Settings")]
    public sealed class DanceSettings : ScriptableObject
    {
        public const string ResourceName = "DanceSettings";
        [Tooltip("The off switch: the mat only lies there.")] public bool on = true;
        public bool online;
        public string star = "dance-mat";
        [Range(0f, 1f), Tooltip("This share of the steps on the beat wins the star.")] public float starShare = 0.8f;

        [Header("The track")]
        public CourseSounds.Cue music = new CourseSounds.Cue(null, 0.7f);
        [Tooltip("Measured on the track, with its first beat in seconds.")] public float beatsAMinute = 131.9f;
        public float firstBeat = 0.145f;
        [Tooltip("Seconds of the track that are danced, then it fades.")] public float length = 60f;
        [Range(0f, 1f), Tooltip("The house's own music meanwhile.")] public float houseMusic = 0f;

        [Header("The steps")]
        [Tooltip("Beats before the first step.")] public int leadIn = 8;
        [Tooltip("A step every so many beats: at first, and from Quicker From (seconds) on.")] public int slow = 4;
        public int quick = 2;
        public float quickerFrom = 26f;
        [Tooltip("The ring starts to grow this long before its beat.")] public float shows = 1.5f;
        [Tooltip("On the pad within this of the beat counts.")] public float window = 0.16f;

        [Header("Words")]
        public string prompt = "Dance";
        public string title = "On the beat: {0} of {1}";
        public string keys = "Be on the pad when its ring is full.  <color=#8FE3FF>Walk off</color> to stop";
        public string over = "On the beat: {0} of {1}. Best: {2}";
        public string starHint = "On the beat: {0} of {1}. {2} win a star.";

        [Header("Sounds")]
        public CourseSounds.Cue hit = new CourseSounds.Cue(null, 0.35f);
        public CourseSounds.Cue miss = new CourseSounds.Cue(null, 0.3f);
        public CourseSounds.Cue win = new CourseSounds.Cue(null, 0.7f);

        private static DanceSettings _loaded;
        public static DanceSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<DanceSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<DanceSettings>();
            return _loaded;
        }
    }
}
