using UnityEngine;

namespace ShiftJam
{
    /// <summary>The waiter game's numbers, words and sounds (D-0517). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Waiter Settings")]
    public sealed class TraySettings : ScriptableObject
    {
        public const string ResourceName = "TraySettings";
        [Tooltip("The off switch: it only stands there.")] public bool on = true;
        public bool online;
        public string star = "waiter";
        [Tooltip("One number for each load: how far it leans for every world unit a second of change in the walk. 1 is the fall; a sprint from standing is a change of 12, a walk one of 8.")] public float[] sway = { 0.055f, 0.075f, 0.092f };
        [Tooltip("How quickly it swings, and how soon it calms down.")] public float swing = 4.5f, calm = 0.16f;
        public float seconds = 35f;

        [Header("Words")]
        public string prompt = "Carry the cups";
        public string title = "Load {0} of {1}";
        public string keys = "Through the lit gates to the other table. Changing speed or direction makes them sway.";
        public string fell = "Dropped. Take them again at the table.";
        public string won = "All {0} loads, with {1} seconds left.";
        public string lost = "{0} of {1} loads. All of them win a star.";

        [Header("Sounds")]
        public CourseSounds.Cue take = new CourseSounds.Cue(null, 0.5f);
        public CourseSounds.Cue gate = new CourseSounds.Cue(null, 0.5f, 0.05f);
        public CourseSounds.Cue drop = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue load = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue win = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue lose = new CourseSounds.Cue(null, 0.6f);

        private static TraySettings _loaded;
        public static TraySettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<TraySettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<TraySettings>();
            return _loaded;
        }
    }
}
