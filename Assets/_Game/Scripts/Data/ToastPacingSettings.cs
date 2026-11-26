using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// How fast toasts and the toy's lines come (D-0266, his 26 Nov: "we need to space out the toasts a bit more.. they
    /// arrive too fast"), on Resources/ToastPacing (defaults without it). New cards wait in a queue: one comes at a time,
    /// Gap seconds apart, no more than Most On Screen showing, the toy's lines first, and none while the SHINY! moment
    /// (StarGot) plays. OFF SWITCH: Paced off = every card at once, as before.
    /// </summary>
    [CreateAssetMenu(menuName = "Shift Jam/Toast Pacing", fileName = "ToastPacing")]
    public sealed class ToastPacingSettings : ScriptableObject
    {
        public const string ResourceName = "ToastPacing";

        [Tooltip("Cards wait their turn. Off = every card shows the moment it is asked for (before 26 Nov).")]
        public bool paced = true;
        [Min(0f), Tooltip("Seconds between one card coming and the next.")]
        public float gap = 1.2f;
        [Min(0f), Tooltip("Seconds between the toy's lines when several are waiting (its lines are read, so they need room).")]
        public float sayGap = 0.8f;
        [Range(1, 4), Tooltip("Cards showing at once (the toy's lines count). A waiting card comes once one has left.")]
        public int mostOnScreen = 2;
        [Tooltip("Nothing new shows while the SHINY! moment plays; the queue carries on after it.")]
        public bool holdForShiny = true;
        [Min(1f), Tooltip("A card waiting longer than this is dropped (old news), except the toy's lines.")]
        public float dropAfter = 12f;

        private static ToastPacingSettings _loaded;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Forget() => _loaded = null;

        /// <summary>Resources/ToastPacing, or these defaults.</summary>
        public static ToastPacingSettings Load()
        {
            if (_loaded != null) return _loaded;
            _loaded = Resources.Load<ToastPacingSettings>(ResourceName);
            if (_loaded == null)
            {
                _loaded = CreateInstance<ToastPacingSettings>();
                _loaded.name = ResourceName + " (defaults)";
                _loaded.hideFlags = HideFlags.DontSave;
            }
            return _loaded;
        }
    }
}
